using System.Text.Json;
using Microsoft.Extensions.Logging;
using TronColdWallet.Core.Models;

namespace TronColdWallet.Core.Services;

/// <summary>
/// Service for managing wallet data storage and retrieval.
/// </summary>
public class WalletDataService
{
    private readonly ILogger<WalletDataService> _logger;
    private readonly string _dataDirectory;

    public WalletDataService(ILogger<WalletDataService> logger, string? dataDirectory = null)
    {
        _logger = logger;
        _dataDirectory = dataDirectory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TronColdWallet", "Data");
        
        // Ensure data directory exists
        Directory.CreateDirectory(_dataDirectory);
    }

    /// <summary>
    /// Saves imported wallet data to storage.
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    /// <param name="importedData">Imported data</param>
    /// <param name="integrationResult">Integration result</param>
    /// <returns>Success status</returns>
    public async Task<bool> SaveImportedDataAsync(string walletAddress, ImportedWalletData importedData, IntegrationResult integrationResult)
    {
        try
        {
            _logger.LogInformation("Saving imported data for wallet: {Address}", walletAddress);

            var walletDataPath = GetWalletDataPath(walletAddress);
            Directory.CreateDirectory(Path.GetDirectoryName(walletDataPath)!);

            // Create wallet data container
            var walletData = new StoredWalletData
            {
                WalletAddress = walletAddress,
                LastImportedAt = DateTime.UtcNow,
                ImportedData = importedData,
                IntegrationResult = integrationResult,
                Version = "1.0"
            };

            // Serialize and save
            var json = JsonSerializer.Serialize(walletData, new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            await File.WriteAllTextAsync(walletDataPath, json);

            // Save transaction history separately for better performance
            await SaveTransactionHistoryAsync(walletAddress, integrationResult.ImportedTransactions);

            _logger.LogInformation("Successfully saved imported data for wallet: {Address}", walletAddress);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving imported data for wallet: {Address}", walletAddress);
            return false;
        }
    }

    /// <summary>
    /// Loads imported wallet data from storage.
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    /// <returns>Stored wallet data or null if not found</returns>
    public async Task<StoredWalletData?> LoadImportedDataAsync(string walletAddress)
    {
        try
        {
            var walletDataPath = GetWalletDataPath(walletAddress);
            
            if (!File.Exists(walletDataPath))
            {
                return null;
            }

            var json = await File.ReadAllTextAsync(walletDataPath);
            var walletData = JsonSerializer.Deserialize<StoredWalletData>(json, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            if (walletData != null)
            {
                // Load transaction history
                walletData.IntegrationResult.ImportedTransactions = await LoadTransactionHistoryAsync(walletAddress);
            }

            return walletData;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading imported data for wallet: {Address}", walletAddress);
            return null;
        }
    }

    /// <summary>
    /// Gets all wallet addresses that have imported data.
    /// </summary>
    /// <returns>List of wallet addresses</returns>
    public async Task<List<string>> GetWalletsWithImportedDataAsync()
    {
        try
        {
            var wallets = new List<string>();
            var walletsDirectory = Path.Combine(_dataDirectory, "wallets");
            
            if (!Directory.Exists(walletsDirectory))
            {
                return wallets;
            }

            var walletDirectories = Directory.GetDirectories(walletsDirectory);
            
            foreach (var walletDir in walletDirectories)
            {
                var walletAddress = Path.GetFileName(walletDir);
                var dataFile = Path.Combine(walletDir, "data.json");
                
                if (File.Exists(dataFile))
                {
                    wallets.Add(walletAddress);
                }
            }

            return wallets;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting wallets with imported data");
            return new List<string>();
        }
    }

    /// <summary>
    /// Deletes imported data for a wallet.
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    /// <returns>Success status</returns>
    public async Task<bool> DeleteImportedDataAsync(string walletAddress)
    {
        try
        {
            var walletDirectory = GetWalletDirectory(walletAddress);
            
            if (Directory.Exists(walletDirectory))
            {
                Directory.Delete(walletDirectory, true);
                _logger.LogInformation("Deleted imported data for wallet: {Address}", walletAddress);
                return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting imported data for wallet: {Address}", walletAddress);
            return false;
        }
    }

    /// <summary>
    /// Gets the current balance information for a wallet.
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    /// <returns>Balance information or null if not found</returns>
    public async Task<WalletBalanceInfo?> GetWalletBalanceAsync(string walletAddress)
    {
        try
        {
            var walletData = await LoadImportedDataAsync(walletAddress);
            if (walletData?.IntegrationResult == null)
            {
                return null;
            }

            return new WalletBalanceInfo
            {
                WalletAddress = walletAddress,
                TrxBalance = walletData.IntegrationResult.TrxBalance,
                TokenBalances = walletData.IntegrationResult.TokenBalances,
                Resources = walletData.IntegrationResult.Resources,
                LastUpdated = walletData.LastImportedAt
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting wallet balance for: {Address}", walletAddress);
            return null;
        }
    }

    /// <summary>
    /// Gets transaction history for a wallet.
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    /// <param name="limit">Maximum number of transactions to return</param>
    /// <param name="offset">Number of transactions to skip</param>
    /// <returns>List of transactions</returns>
    public async Task<List<TronTransaction>> GetTransactionHistoryAsync(string walletAddress, int limit = 100, int offset = 0)
    {
        try
        {
            var transactions = await LoadTransactionHistoryAsync(walletAddress);
            
            return transactions
                .OrderByDescending(t => t.Timestamp)
                .Skip(offset)
                .Take(limit)
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting transaction history for wallet: {Address}", walletAddress);
            return new List<TronTransaction>();
        }
    }

    /// <summary>
    /// Updates wallet data with new imported information.
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    /// <param name="newData">New imported data</param>
    /// <param name="mergeTransactions">Whether to merge with existing transactions</param>
    /// <returns>Success status</returns>
    public async Task<bool> UpdateWalletDataAsync(string walletAddress, ImportedWalletData newData, bool mergeTransactions = true)
    {
        try
        {
            var existingData = await LoadImportedDataAsync(walletAddress);
            
            if (existingData != null && mergeTransactions)
            {
                // Merge transaction data
                var existingTxIds = new HashSet<string>(existingData.IntegrationResult.ImportedTransactions.Select(t => t.TxId ?? string.Empty));
                var newTransactions = newData.Transactions
                    .Where(t => !existingTxIds.Contains(t.TxId))
                    .Select(t => t.ToTronTransaction())
                    .ToList();

                existingData.IntegrationResult.ImportedTransactions.AddRange(newTransactions);
                existingData.LastImportedAt = DateTime.UtcNow;

                // Update balances and resources
                existingData.IntegrationResult.TrxBalance = newData.Balances.TrxBalance;
                existingData.IntegrationResult.TokenBalances = newData.Balances.TokenBalances.ToDictionary(
                    tb => tb.ContractAddress,
                    tb => new TokenBalanceInfo
                    {
                        Symbol = tb.Symbol,
                        Name = tb.Name,
                        Decimals = tb.Decimals,
                        Balance = tb.Balance
                    });

                return await SaveImportedDataAsync(walletAddress, existingData.ImportedData, existingData.IntegrationResult);
            }
            else
            {
                // Create new integration result
                var integrationLogger = Microsoft.Extensions.Logging.Abstractions.NullLogger<WalletDataIntegrationService>.Instance;
                var integrationService = new WalletDataIntegrationService(integrationLogger);
                var dummyWallet = Wallet.CreateNew("Temp"); // This would need to be the actual wallet
                var integrationResult = await integrationService.IntegrateDataAsync(dummyWallet, newData);

                if (integrationResult.IsSuccess)
                {
                    return await SaveImportedDataAsync(walletAddress, newData, integrationResult);
                }
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating wallet data for: {Address}", walletAddress);
            return false;
        }
    }

    private async Task SaveTransactionHistoryAsync(string walletAddress, List<TronTransaction> transactions)
    {
        try
        {
            var transactionsPath = GetTransactionHistoryPath(walletAddress);
            Directory.CreateDirectory(Path.GetDirectoryName(transactionsPath)!);

            var json = JsonSerializer.Serialize(transactions, new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            await File.WriteAllTextAsync(transactionsPath, json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving transaction history for wallet: {Address}", walletAddress);
        }
    }

    private async Task<List<TronTransaction>> LoadTransactionHistoryAsync(string walletAddress)
    {
        try
        {
            var transactionsPath = GetTransactionHistoryPath(walletAddress);
            
            if (!File.Exists(transactionsPath))
            {
                return new List<TronTransaction>();
            }

            var json = await File.ReadAllTextAsync(transactionsPath);
            var transactions = JsonSerializer.Deserialize<List<TronTransaction>>(json, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            return transactions ?? new List<TronTransaction>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading transaction history for wallet: {Address}", walletAddress);
            return new List<TronTransaction>();
        }
    }

    private string GetWalletDirectory(string walletAddress)
    {
        return Path.Combine(_dataDirectory, "wallets", walletAddress);
    }

    private string GetWalletDataPath(string walletAddress)
    {
        return Path.Combine(GetWalletDirectory(walletAddress), "data.json");
    }

    private string GetTransactionHistoryPath(string walletAddress)
    {
        return Path.Combine(GetWalletDirectory(walletAddress), "transactions.json");
    }
}

/// <summary>
/// Container for stored wallet data.
/// </summary>
public class StoredWalletData
{
    public string WalletAddress { get; set; } = string.Empty;
    public DateTime LastImportedAt { get; set; }
    public ImportedWalletData ImportedData { get; set; } = new();
    public IntegrationResult IntegrationResult { get; set; } = new();
    public string Version { get; set; } = "1.0";
}

/// <summary>
/// Wallet balance information.
/// </summary>
public class WalletBalanceInfo
{
    public string WalletAddress { get; set; } = string.Empty;
    public long TrxBalance { get; set; }
    public Dictionary<string, TokenBalanceInfo> TokenBalances { get; set; } = new();
    public ResourceInfo? Resources { get; set; }
    public DateTime LastUpdated { get; set; }
}
