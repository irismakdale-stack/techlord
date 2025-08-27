using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Diagnostics;
using TronColdWallet.Core.Models;

namespace TronColdWallet.OnlineDataRetriever.Services;

/// <summary>
/// Manages multiple blockchain API providers with fallback support and health monitoring.
/// </summary>
public class BlockchainApiManager : IBlockchainApiManager
{
    private readonly ILogger<BlockchainApiManager> _logger;
    private readonly Dictionary<string, IBlockchainApiClient> _apiClients;
    private readonly DataRetrievalConfig _config;
    private readonly Dictionary<string, ProviderStatus> _providerStatus;
    private string _activeProvider;

    public BlockchainApiManager(
        ILogger<BlockchainApiManager> logger,
        IEnumerable<IBlockchainApiClient> apiClients,
        IOptions<DataRetrievalConfig> config)
    {
        _logger = logger;
        _config = config.Value;
        _apiClients = apiClients.ToDictionary(client => client.ProviderName, client => client);
        _providerStatus = new Dictionary<string, ProviderStatus>();
        _activeProvider = _config.DefaultProvider;

        InitializeProviderStatus();
    }

    private void InitializeProviderStatus()
    {
        foreach (var client in _apiClients.Values)
        {
            _providerStatus[client.ProviderName] = new ProviderStatus
            {
                Name = client.ProviderName,
                IsActive = client.ProviderName == _activeProvider,
                LastChecked = DateTime.UtcNow
            };
        }
    }

    public async Task<BlockchainAccount?> GetAccountInfoAsync(string address)
    {
        return await ExecuteWithFallbackAsync(async client =>
        {
            var account = await client.GetAccountInfoAsync(address);
            return account;
        });
    }

    public async Task<List<BlockchainTransaction>> GetTransactionHistoryAsync(
        string address, 
        int limit = 200, 
        long? startTimestamp = null, 
        long? endTimestamp = null)
    {
        return await ExecuteWithFallbackAsync(async client =>
        {
            var transactions = await client.GetTransactionHistoryAsync(address, limit, startTimestamp, endTimestamp);
            return transactions;
        }) ?? new List<BlockchainTransaction>();
    }

    public async Task<BlockchainDataCollection> GetComprehensiveDataAsync(
        IEnumerable<string> addresses,
        bool includeTransactions = true,
        bool includeTokenBalances = true,
        int transactionLimit = 200)
    {
        var collection = new BlockchainDataCollection();
        var addressList = addresses.ToList();

        _logger.LogInformation("Getting comprehensive data for {Count} addresses", addressList.Count);

        var tasks = new List<Task>();

        foreach (var address in addressList)
        {
            tasks.Add(ProcessAddressAsync(address, collection, includeTransactions, includeTokenBalances, transactionLimit));
        }

        await Task.WhenAll(tasks);

        // Populate collection info
        collection.CollectionInfo = new DataCollectionInfo
        {
            AddressCount = addressList.Count,
            TransactionCount = collection.Transactions.Count,
            DataSources = new List<DataSourceInfo>
            {
                new DataSourceInfo
                {
                    Provider = GetActiveProvider(),
                    Network = "mainnet",
                    Addresses = addressList,
                    QueryTime = DateTime.UtcNow
                }
            }
        };

        if (collection.Transactions.Any())
        {
            var timestamps = collection.Transactions.Select(t => 
                DateTimeOffset.FromUnixTimeMilliseconds(t.BlockTimeStamp).DateTime).ToList();
            
            collection.CollectionInfo.DateRange = new DateRange
            {
                StartDate = timestamps.Min(),
                EndDate = timestamps.Max()
            };
        }

        _logger.LogInformation("Comprehensive data collection completed. Accounts: {AccCount}, Transactions: {TxCount}",
            collection.Accounts.Count, collection.Transactions.Count);

        return collection;
    }

    private async Task ProcessAddressAsync(
        string address, 
        BlockchainDataCollection collection, 
        bool includeTransactions, 
        bool includeTokenBalances, 
        int transactionLimit)
    {
        try
        {
            // Get account info
            var account = await GetAccountInfoAsync(address);
            if (account != null)
            {
                lock (collection.Accounts)
                {
                    collection.Accounts.Add(account);
                }

                // Get token balances if requested
                if (includeTokenBalances)
                {
                    var tokenBalances = await ExecuteWithFallbackAsync(async client =>
                        await client.GetTokenBalancesAsync(address));

                    if (tokenBalances != null)
                    {
                        lock (collection.TokenBalances)
                        {
                            collection.TokenBalances[address] = tokenBalances.Values.ToList();
                        }
                    }
                }
            }

            // Get transaction history if requested
            if (includeTransactions)
            {
                var transactions = await GetTransactionHistoryAsync(address, transactionLimit);
                if (transactions.Any())
                {
                    lock (collection.Transactions)
                    {
                        collection.Transactions.AddRange(transactions);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process address {Address}", address);
        }
    }

    public async Task<Dictionary<string, ProviderStatus>> GetProviderStatusAsync()
    {
        var tasks = _apiClients.Values.Select(CheckProviderHealthAsync);
        await Task.WhenAll(tasks);

        return new Dictionary<string, ProviderStatus>(_providerStatus);
    }

    private async Task CheckProviderHealthAsync(IBlockchainApiClient client)
    {
        var stopwatch = Stopwatch.StartNew();
        var status = _providerStatus[client.ProviderName];

        try
        {
            var isHealthy = await client.IsHealthyAsync();
            
            status.IsHealthy = isHealthy;
            status.ResponseTime = stopwatch.Elapsed;
            status.LastChecked = DateTime.UtcNow;
            status.LastError = null;

            if (isHealthy)
            {
                status.RequestCount++;
            }
            else
            {
                status.ErrorCount++;
                status.LastError = "Health check failed";
            }
        }
        catch (Exception ex)
        {
            status.IsHealthy = false;
            status.ResponseTime = stopwatch.Elapsed;
            status.LastChecked = DateTime.UtcNow;
            status.LastError = ex.Message;
            status.ErrorCount++;

            _logger.LogWarning(ex, "Health check failed for provider {Provider}", client.ProviderName);
        }
    }

    public string GetActiveProvider()
    {
        return _activeProvider;
    }

    public async Task<bool> SwitchProviderAsync(string providerName)
    {
        if (!_apiClients.ContainsKey(providerName))
        {
            _logger.LogWarning("Provider {Provider} not found", providerName);
            return false;
        }

        try
        {
            var client = _apiClients[providerName];
            var isHealthy = await client.IsHealthyAsync();

            if (!isHealthy)
            {
                _logger.LogWarning("Provider {Provider} is not healthy, cannot switch", providerName);
                return false;
            }

            // Update active provider
            _providerStatus[_activeProvider].IsActive = false;
            _activeProvider = providerName;
            _providerStatus[_activeProvider].IsActive = true;

            _logger.LogInformation("Switched to provider {Provider}", providerName);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to switch to provider {Provider}", providerName);
            return false;
        }
    }

    private async Task<T?> ExecuteWithFallbackAsync<T>(Func<IBlockchainApiClient, Task<T>> operation) where T : class
    {
        var providers = new List<string> { _activeProvider };
        providers.AddRange(_config.FallbackProviders.Where(p => p != _activeProvider));

        foreach (var providerName in providers)
        {
            if (!_apiClients.TryGetValue(providerName, out var client))
                continue;

            try
            {
                _logger.LogDebug("Executing operation with provider {Provider}", providerName);
                
                var result = await operation(client);
                
                // Update success metrics
                _providerStatus[providerName].RequestCount++;
                
                // Switch to this provider if it's not the active one and it worked
                if (providerName != _activeProvider)
                {
                    _logger.LogInformation("Provider {Provider} succeeded, considering switch from {ActiveProvider}", 
                        providerName, _activeProvider);
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Operation failed with provider {Provider}, trying fallback", providerName);
                
                // Update error metrics
                _providerStatus[providerName].ErrorCount++;
                _providerStatus[providerName].LastError = ex.Message;
                _providerStatus[providerName].IsHealthy = false;

                // If this was the active provider and it failed, try to switch
                if (providerName == _activeProvider && providers.Count > 1)
                {
                    var nextProvider = providers.Skip(1).FirstOrDefault();
                    if (nextProvider != null)
                    {
                        _logger.LogInformation("Active provider {ActiveProvider} failed, attempting switch to {NextProvider}", 
                            _activeProvider, nextProvider);
                    }
                }

                // Continue to next provider
                continue;
            }
        }

        _logger.LogError("All providers failed for operation");
        return null;
    }
}

/// <summary>
/// Configuration for data retrieval operations.
/// </summary>
public class DataRetrievalConfig
{
    public string DefaultProvider { get; set; } = "TronGrid";
    public List<string> FallbackProviders { get; set; } = new();
    public int MaxTransactionsPerRequest { get; set; } = 200;
    public int MaxRetries { get; set; } = 3;
    public int RetryDelaySeconds { get; set; } = 5;
    public bool EnableDataValidation { get; set; } = true;
    public bool EnableRateLimiting { get; set; } = true;
}
