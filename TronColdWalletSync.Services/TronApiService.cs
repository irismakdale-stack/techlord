using System.Text;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using TronColdWalletSync.Core.Models;

namespace TronColdWalletSync.Services;

/// <summary>
/// Service for interacting with TRON blockchain APIs.
/// </summary>
public class TronApiService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<TronApiService> _logger;
    private readonly string _baseUrl;
    private readonly string? _apiKey;

    // Known TRC20 contracts
    private static readonly Dictionary<string, TokenInfo> KnownTokens = new()
    {
        ["TR7NHqjeKQxGTCi8q8ZY4pL8otSzgjLj6t"] = new("USDT", "Tether USD", 6),
        ["TLa2f6VPqDgRE67v1736s7bJ8Ray5wYjU7"] = new("WIN", "WINkLink", 6),
        ["TKn3xAVHJwjHPKPEqYWUX3x3HXWLEWKfdj"] = new("BTT", "BitTorrent", 18),
        ["TUpMhErZL2fhh4sVNULAbNKLokS4GjC1F4"] = new("TRX", "TRON", 6)
    };

    public TronApiService(HttpClient httpClient, ILogger<TronApiService> logger, string? apiKey = null)
    {
        _httpClient = httpClient;
        _logger = logger;
        _baseUrl = "https://api.trongrid.io";
        _apiKey = apiKey;

        // Set up HTTP client
        _httpClient.BaseAddress = new Uri(_baseUrl);
        _httpClient.DefaultRequestHeaders.Add("User-Agent", "TronColdWalletSync/1.0");
        
        if (!string.IsNullOrEmpty(_apiKey))
        {
            _httpClient.DefaultRequestHeaders.Add("TRON-PRO-API-KEY", _apiKey);
        }
    }

    /// <summary>
    /// Gets account information including balances and resources.
    /// </summary>
    public async Task<WalletInfo> GetAccountInfoAsync(string address)
    {
        try
        {
            _logger.LogInformation("Getting account info for {Address}", address);

            // Validate address format
            if (!IsValidTronAddress(address))
            {
                throw new ArgumentException($"Invalid TRON address format: {address}");
            }

            var walletInfo = new WalletInfo { Address = address };

            // Get basic account info
            var accountInfo = await GetAsync<dynamic>($"/v1/accounts/{address}");

            if (accountInfo?.data != null && accountInfo.data.Count > 0)
            {
                var account = accountInfo.data[0];

                // TRX balance
                if (account.balance != null)
                {
                    walletInfo.Balances.TrxBalance = (long)account.balance;
                }

                // Account resources - extract from account data if available
                if (account.account_resource != null)
                {
                    var resources = account.account_resource;
                    walletInfo.Resources.Energy = (long)(resources.energy_remaining ?? 0);
                    walletInfo.Resources.EnergyLimit = (long)(resources.energy_limit ?? 0);
                    walletInfo.Resources.Bandwidth = (long)(resources.net_remaining ?? 0);
                    walletInfo.Resources.BandwidthLimit = (long)(resources.net_limit ?? 0);
                }
            }

            // Get TRC20 token balances from recent transactions
            await GetTrc20BalancesFromTransactionsAsync(address, walletInfo.Balances);

            walletInfo.Balances.LastUpdated = DateTime.UtcNow;
            walletInfo.Resources.LastUpdated = DateTime.UtcNow;

            _logger.LogInformation("Retrieved account info for {Address}: TRX={TrxBalance}, Tokens={TokenCount}", 
                address, walletInfo.Balances.TrxBalanceFormatted, walletInfo.Balances.TokenBalances.Count);

            return walletInfo;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get account info for {Address}", address);
            throw;
        }
    }

    /// <summary>
    /// Gets transaction history for an address.
    /// </summary>
    public async Task<List<TransactionData>> GetTransactionHistoryAsync(string address, int limit = 200, string? fingerprint = null)
    {
        try
        {
            // Validate limit parameter (TronGrid requires 1-200)
            if (limit <= 0 || limit > 200)
            {
                limit = 200;
            }

            _logger.LogInformation("Getting transaction history for {Address}, limit={Limit}", address, limit);

            var transactions = new List<TransactionData>();

            // Get TRX transactions
            var trxTransactions = await GetTrxTransactionsAsync(address, limit, fingerprint);
            transactions.AddRange(trxTransactions);

            // Get TRC20 transactions
            var trc20Transactions = await GetTrc20TransactionsAsync(address, limit, fingerprint);
            transactions.AddRange(trc20Transactions);

            // Sort by timestamp descending
            transactions = transactions.OrderByDescending(t => t.Timestamp).ToList();

            _logger.LogInformation("Retrieved {Count} transactions for {Address}", transactions.Count, address);

            return transactions;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get transaction history for {Address}", address);
            throw;
        }
    }

    /// <summary>
    /// Gets TRX transactions for an address.
    /// </summary>
    private async Task<List<TransactionData>> GetTrxTransactionsAsync(string address, int limit, string? fingerprint)
    {
        var transactions = new List<TransactionData>();
        var url = $"/v1/accounts/{address}/transactions?limit={limit}&only_confirmed=true";
        
        if (!string.IsNullOrEmpty(fingerprint))
        {
            url += $"&fingerprint={fingerprint}";
        }

        var response = await GetAsync<dynamic>(url);
        
        if (response?.data != null)
        {
            foreach (var tx in response.data)
            {
                try
                {
                    var transaction = ParseTrxTransaction(tx, address);
                    if (transaction != null)
                    {
                        transactions.Add(transaction);
                    }
                }
                catch (Exception ex)
                {
                    var txId = tx.txID?.ToString() ?? "unknown";
                    Microsoft.Extensions.Logging.LoggerExtensions.LogWarning(_logger, ex, "Failed to parse TRX transaction {TxId}", txId);
                }
            }
        }

        return transactions;
    }

    /// <summary>
    /// Gets TRC20 transactions for an address.
    /// </summary>
    private async Task<List<TransactionData>> GetTrc20TransactionsAsync(string address, int limit, string? fingerprint)
    {
        var transactions = new List<TransactionData>();
        var url = $"/v1/accounts/{address}/transactions/trc20?limit={limit}&only_confirmed=true";
        
        if (!string.IsNullOrEmpty(fingerprint))
        {
            url += $"&fingerprint={fingerprint}";
        }

        var response = await GetAsync<dynamic>(url);
        
        if (response?.data != null)
        {
            foreach (var tx in response.data)
            {
                try
                {
                    var transaction = ParseTrc20Transaction(tx, address);
                    if (transaction != null)
                    {
                        transactions.Add(transaction);
                    }
                }
                catch (Exception ex)
                {
                    var txId = tx.transaction_id?.ToString() ?? "unknown";
                    Microsoft.Extensions.Logging.LoggerExtensions.LogWarning(_logger, ex, "Failed to parse TRC20 transaction {TxId}", txId);
                }
            }
        }

        return transactions;
    }

    /// <summary>
    /// Gets TRC20 token information from recent transactions.
    /// </summary>
    private async Task GetTrc20BalancesFromTransactionsAsync(string address, WalletBalances balances)
    {
        try
        {
            // Get recent TRC20 transactions to identify tokens
            var response = await GetAsync<dynamic>($"/v1/accounts/{address}/transactions/trc20?limit=50&only_confirmed=true");

            if (response?.data != null)
            {
                var tokenContracts = new HashSet<string>();

                // Collect unique token contracts from transactions
                foreach (var tx in response.data)
                {
                    var contractAddress = tx.token_info?.address?.ToString();
                    if (!string.IsNullOrEmpty(contractAddress))
                    {
                        tokenContracts.Add(contractAddress);
                    }
                }

                // For each token contract, add to balances (we can't get actual balance from TronGrid v1)
                foreach (var contractAddress in tokenContracts)
                {
                    var tokenBalance = new TokenBalance
                    {
                        ContractAddress = contractAddress,
                        Balance = "0" // TronGrid v1 doesn't provide current balances
                    };

                    // Get token info
                    if (KnownTokens.TryGetValue(contractAddress, out TokenInfo knownToken))
                    {
                        tokenBalance.Symbol = knownToken.Symbol;
                        tokenBalance.Name = knownToken.Name;
                        tokenBalance.Decimals = knownToken.Decimals;
                    }
                    else
                    {
                        // Try to get token info from recent transaction
                        var tokenTx = ((IEnumerable<dynamic>)response.data)
                            .FirstOrDefault(tx => tx.token_info?.address?.ToString() == contractAddress);

                        if (tokenTx?.token_info != null)
                        {
                            tokenBalance.Symbol = tokenTx.token_info.symbol?.ToString() ?? "UNKNOWN";
                            tokenBalance.Name = tokenTx.token_info.name?.ToString() ?? "Unknown Token";
                            tokenBalance.Decimals = (int)(tokenTx.token_info.decimals ?? 0);
                        }
                    }

                    balances.TokenBalances.Add(tokenBalance);
                }
            }
        }
        catch (Exception ex)
        {
            Microsoft.Extensions.Logging.LoggerExtensions.LogWarning(_logger, ex, "Failed to get TRC20 token info for {Address}", address);
        }
    }



    /// <summary>
    /// Makes a GET request to the TRON API.
    /// </summary>
    private async Task<T?> GetAsync<T>(string endpoint)
    {
        try
        {
            var fullUrl = $"{_baseUrl}{endpoint}";
            _logger.LogDebug("Making request to: {Url}", fullUrl);

            var response = await _httpClient.GetAsync(endpoint);
            var content = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("API request failed. Status: {StatusCode}, URL: {Url}, Response: {Response}",
                    response.StatusCode, fullUrl, content);
                throw new HttpRequestException($"API request failed with status {response.StatusCode}: {content}");
            }

            _logger.LogDebug("API response received. Status: {StatusCode}, Content length: {Length}",
                response.StatusCode, content.Length);

            return JsonConvert.DeserializeObject<T>(content);
        }
        catch (HttpRequestException)
        {
            throw;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to deserialize response for endpoint {Endpoint}", endpoint);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error for endpoint {Endpoint}", endpoint);
            throw;
        }
    }

    /// <summary>
    /// Parses a TRX transaction from API response.
    /// </summary>
    private TransactionData? ParseTrxTransaction(dynamic tx, string walletAddress)
    {
        try
        {
            var txId = tx.txID?.ToString();
            if (string.IsNullOrEmpty(txId)) return null;

            var transaction = new TransactionData
            {
                TxId = txId,
                BlockNumber = (long)(tx.blockNumber ?? 0),
                Timestamp = (long)(tx.block_timestamp ?? 0),
                Type = TransactionType.TransferContract,
                Confirmed = tx.confirmed ?? false,
                Result = (tx.contractRet?.ToString() == "SUCCESS") ? TransactionResult.Success : TransactionResult.Failed
            };

            // Parse contract data
            if (tx.raw_data?.contract != null && tx.raw_data.contract.Count > 0)
            {
                var contract = tx.raw_data.contract[0];
                var parameter = contract.parameter?.value;

                if (parameter != null)
                {
                    transaction.FromAddress = parameter.owner_address?.ToString() ?? "";
                    transaction.ToAddress = parameter.to_address?.ToString() ?? "";
                    transaction.Amount = parameter.amount?.ToString() ?? "0";
                }
            }

            // Determine direction
            if (transaction.FromAddress.Equals(walletAddress, StringComparison.OrdinalIgnoreCase))
            {
                transaction.Direction = transaction.ToAddress.Equals(walletAddress, StringComparison.OrdinalIgnoreCase)
                    ? TransactionDirection.Self : TransactionDirection.Outgoing;
            }
            else
            {
                transaction.Direction = TransactionDirection.Incoming;
            }

            // Parse fee and resource usage
            if (tx.ret != null && tx.ret.Count > 0)
            {
                var ret = tx.ret[0];
                transaction.Fee = (long)(ret.fee ?? 0);
                transaction.EnergyUsed = (long)(ret.energy_usage ?? 0);
                transaction.BandwidthUsed = (long)(ret.net_usage ?? 0);
            }

            return transaction;
        }
        catch (Exception ex)
        {
            Microsoft.Extensions.Logging.LoggerExtensions.LogWarning(_logger, ex, "Failed to parse TRX transaction");
            return null;
        }
    }

    /// <summary>
    /// Parses a TRC20 transaction from API response.
    /// </summary>
    private TransactionData? ParseTrc20Transaction(dynamic tx, string walletAddress)
    {
        try
        {
            var txId = tx.transaction_id?.ToString();
            if (string.IsNullOrEmpty(txId)) return null;

            var transaction = new TransactionData
            {
                TxId = txId,
                BlockNumber = (long)(tx.block_number ?? 0),
                Timestamp = (long)(tx.block_timestamp ?? 0),
                Type = TransactionType.TriggerSmartContract,
                FromAddress = tx.from?.ToString() ?? "",
                ToAddress = tx.to?.ToString() ?? "",
                Amount = tx.value?.ToString() ?? "0",
                TokenContract = tx.token_info?.address?.ToString(),
                TokenSymbol = tx.token_info?.symbol?.ToString(),
                TokenDecimals = (int)(tx.token_info?.decimals ?? 6),
                Confirmed = true, // TRC20 API only returns confirmed transactions
                Result = TransactionResult.Success
            };

            // Determine direction
            if (transaction.FromAddress.Equals(walletAddress, StringComparison.OrdinalIgnoreCase))
            {
                transaction.Direction = transaction.ToAddress.Equals(walletAddress, StringComparison.OrdinalIgnoreCase)
                    ? TransactionDirection.Self : TransactionDirection.Outgoing;
            }
            else
            {
                transaction.Direction = TransactionDirection.Incoming;
            }

            return transaction;
        }
        catch (Exception ex)
        {
            Microsoft.Extensions.Logging.LoggerExtensions.LogWarning(_logger, ex, "Failed to parse TRC20 transaction");
            return null;
        }
    }

    /// <summary>
    /// Validates TRON address format.
    /// </summary>
    private bool IsValidTronAddress(string address)
    {
        if (string.IsNullOrWhiteSpace(address))
            return false;

        // TRON addresses start with 'T' and are 34 characters long (base58)
        if (address.StartsWith('T') && address.Length == 34)
            return true;

        // Or hex format starting with '41' and 42 characters long
        if (address.StartsWith("41") && address.Length == 42)
            return true;

        return false;
    }

    private record TokenInfo(string Symbol, string Name, int Decimals);
}
