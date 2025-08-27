using TronColdWallet.Core.Models;

namespace TronColdWallet.OnlineDataRetriever.Services;

/// <summary>
/// Interface for blockchain API clients that retrieve transaction and account data.
/// </summary>
public interface IBlockchainApiClient
{
    /// <summary>
    /// Gets account information for the specified address.
    /// </summary>
    /// <param name="address">TRON address</param>
    /// <returns>Account information</returns>
    Task<BlockchainAccount?> GetAccountInfoAsync(string address);

    /// <summary>
    /// Gets transaction history for the specified address.
    /// </summary>
    /// <param name="address">TRON address</param>
    /// <param name="limit">Maximum number of transactions to retrieve</param>
    /// <param name="startTimestamp">Start timestamp for filtering (optional)</param>
    /// <param name="endTimestamp">End timestamp for filtering (optional)</param>
    /// <returns>List of transactions</returns>
    Task<List<BlockchainTransaction>> GetTransactionHistoryAsync(
        string address, 
        int limit = 200, 
        long? startTimestamp = null, 
        long? endTimestamp = null);

    /// <summary>
    /// Gets TRC20 token balances for the specified address.
    /// </summary>
    /// <param name="address">TRON address</param>
    /// <param name="contractAddress">Optional specific token contract address</param>
    /// <returns>Token balances</returns>
    Task<Dictionary<string, TokenBalance>> GetTokenBalancesAsync(string address, string? contractAddress = null);

    /// <summary>
    /// Gets the current block height and network status.
    /// </summary>
    /// <returns>Network status information</returns>
    Task<NetworkStatus> GetNetworkStatusAsync();

    /// <summary>
    /// Validates that an address is properly formatted and exists on the network.
    /// </summary>
    /// <param name="address">Address to validate</param>
    /// <returns>True if address is valid and exists</returns>
    Task<bool> ValidateAddressAsync(string address);

    /// <summary>
    /// Gets detailed information about a specific transaction.
    /// </summary>
    /// <param name="transactionId">Transaction ID</param>
    /// <returns>Transaction details</returns>
    Task<BlockchainTransaction?> GetTransactionDetailsAsync(string transactionId);

    /// <summary>
    /// Gets the API provider name.
    /// </summary>
    string ProviderName { get; }

    /// <summary>
    /// Gets the API endpoint URL.
    /// </summary>
    string ApiEndpoint { get; }

    /// <summary>
    /// Checks if the API client is healthy and responsive.
    /// </summary>
    /// <returns>True if API is healthy</returns>
    Task<bool> IsHealthyAsync();
}

/// <summary>
/// Represents network status information.
/// </summary>
public class NetworkStatus
{
    public long BlockHeight { get; set; }
    public long Timestamp { get; set; }
    public string Network { get; set; } = "mainnet";
    public bool IsHealthy { get; set; }
    public Dictionary<string, object> AdditionalInfo { get; set; } = new();
}

/// <summary>
/// Configuration for blockchain API providers.
/// </summary>
public class BlockchainApiConfig
{
    public string BaseUrl { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public int RateLimitPerSecond { get; set; } = 10;
    public int TimeoutSeconds { get; set; } = 30;
    public Dictionary<string, string> Headers { get; set; } = new();
}

/// <summary>
/// Interface for managing multiple blockchain API providers with fallback support.
/// </summary>
public interface IBlockchainApiManager
{
    /// <summary>
    /// Gets account information using the primary provider with fallback support.
    /// </summary>
    /// <param name="address">TRON address</param>
    /// <returns>Account information</returns>
    Task<BlockchainAccount?> GetAccountInfoAsync(string address);

    /// <summary>
    /// Gets transaction history using the primary provider with fallback support.
    /// </summary>
    /// <param name="address">TRON address</param>
    /// <param name="limit">Maximum number of transactions</param>
    /// <param name="startTimestamp">Start timestamp</param>
    /// <param name="endTimestamp">End timestamp</param>
    /// <returns>List of transactions</returns>
    Task<List<BlockchainTransaction>> GetTransactionHistoryAsync(
        string address, 
        int limit = 200, 
        long? startTimestamp = null, 
        long? endTimestamp = null);

    /// <summary>
    /// Gets comprehensive blockchain data for multiple addresses.
    /// </summary>
    /// <param name="addresses">List of addresses to query</param>
    /// <param name="includeTransactions">Whether to include transaction history</param>
    /// <param name="includeTokenBalances">Whether to include token balances</param>
    /// <param name="transactionLimit">Maximum transactions per address</param>
    /// <returns>Comprehensive blockchain data collection</returns>
    Task<BlockchainDataCollection> GetComprehensiveDataAsync(
        IEnumerable<string> addresses,
        bool includeTransactions = true,
        bool includeTokenBalances = true,
        int transactionLimit = 200);

    /// <summary>
    /// Gets the status of all configured API providers.
    /// </summary>
    /// <returns>Provider status information</returns>
    Task<Dictionary<string, ProviderStatus>> GetProviderStatusAsync();

    /// <summary>
    /// Gets the currently active provider.
    /// </summary>
    /// <returns>Active provider name</returns>
    string GetActiveProvider();

    /// <summary>
    /// Switches to a different provider.
    /// </summary>
    /// <param name="providerName">Provider name to switch to</param>
    /// <returns>True if switch was successful</returns>
    Task<bool> SwitchProviderAsync(string providerName);
}

/// <summary>
/// Status information for an API provider.
/// </summary>
public class ProviderStatus
{
    public string Name { get; set; } = string.Empty;
    public bool IsHealthy { get; set; }
    public bool IsActive { get; set; }
    public TimeSpan ResponseTime { get; set; }
    public DateTime LastChecked { get; set; }
    public string? LastError { get; set; }
    public long RequestCount { get; set; }
    public long ErrorCount { get; set; }
}

/// <summary>
/// Interface for data retrieval operations that combine multiple API calls.
/// </summary>
public interface IDataRetrievalService
{
    /// <summary>
    /// Retrieves comprehensive data for a wallet and exports it as a secure package.
    /// </summary>
    /// <param name="walletQueryInfo">Wallet information for data retrieval</param>
    /// <param name="outputPath">Path where to save the secure package</param>
    /// <param name="options">Retrieval options</param>
    /// <returns>Data retrieval result</returns>
    Task<DataRetrievalResult> RetrieveAndExportWalletDataAsync(
        WalletQueryInfo walletQueryInfo, 
        string outputPath, 
        DataRetrievalOptions? options = null);

    /// <summary>
    /// Retrieves data for multiple wallets and creates a combined secure package.
    /// </summary>
    /// <param name="walletInfoList">List of wallet information</param>
    /// <param name="outputPath">Path where to save the secure package</param>
    /// <param name="options">Retrieval options</param>
    /// <returns>Data retrieval result</returns>
    Task<DataRetrievalResult> RetrieveAndExportMultiWalletDataAsync(
        IEnumerable<WalletQueryInfo> walletInfoList,
        string outputPath,
        DataRetrievalOptions? options = null);

    /// <summary>
    /// Imports wallet query information from a file and retrieves data.
    /// </summary>
    /// <param name="queryFilePath">Path to wallet query file</param>
    /// <param name="outputPath">Path where to save the secure package</param>
    /// <param name="options">Retrieval options</param>
    /// <returns>Data retrieval result</returns>
    Task<DataRetrievalResult> ImportAndRetrieveDataAsync(
        string queryFilePath,
        string outputPath,
        DataRetrievalOptions? options = null);
}

/// <summary>
/// Options for data retrieval operations.
/// </summary>
public class DataRetrievalOptions
{
    public bool IncludeTransactionHistory { get; set; } = true;
    public bool IncludeTokenBalances { get; set; } = true;
    public bool IncludeAccountInfo { get; set; } = true;
    public int MaxTransactionsPerAddress { get; set; } = 200;
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool EnableEncryption { get; set; } = true;
    public string? EncryptionPassword { get; set; }
    public bool ValidateData { get; set; } = true;
    public List<string> SpecificTokenContracts { get; set; } = new();
}

/// <summary>
/// Result of data retrieval operations.
/// </summary>
public class DataRetrievalResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string OutputPath { get; set; } = string.Empty;
    public int ProcessedAddresses { get; set; }
    public int RetrievedTransactions { get; set; }
    public int RetrievedAccounts { get; set; }
    public TimeSpan ProcessingTime { get; set; }
    public List<string> Warnings { get; set; } = new();
    public List<string> Errors { get; set; } = new();
    public Dictionary<string, object> Metadata { get; set; } = new();
}
