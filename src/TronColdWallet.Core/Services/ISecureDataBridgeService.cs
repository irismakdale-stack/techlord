using TronColdWallet.Core.Models;

namespace TronColdWallet.Core.Services;

/// <summary>
/// Service interface for secure data bridge operations between online and offline systems.
/// Handles the secure import and export of blockchain data while maintaining air-gap security.
/// </summary>
public interface ISecureDataBridgeService
{
    /// <summary>
    /// Imports a secure data package and validates its integrity.
    /// </summary>
    /// <param name="packagePath">Path to the secure data package file</param>
    /// <param name="password">Optional password for encrypted packages</param>
    /// <returns>Import result with validation information</returns>
    Task<DataImportResult> ImportSecureDataPackageAsync(string packagePath, string? password = null);

    /// <summary>
    /// Exports wallet addresses and public keys for use by online data retrieval systems.
    /// </summary>
    /// <param name="walletAddresses">List of wallet addresses to export</param>
    /// <param name="exportPath">Path where to save the export file</param>
    /// <param name="includeExtendedPublicKeys">Whether to include extended public keys for HD wallets</param>
    /// <returns>Export result information</returns>
    Task<DataExportResult> ExportWalletAddressesAsync(
        IEnumerable<string> walletAddresses, 
        string exportPath, 
        bool includeExtendedPublicKeys = false);

    /// <summary>
    /// Validates the integrity and security of a data package before import.
    /// </summary>
    /// <param name="package">The secure data package to validate</param>
    /// <returns>Validation result</returns>
    Task<DataValidationResult> ValidateDataPackageAsync(SecureDataPackage package);

    /// <summary>
    /// Processes imported blockchain data and integrates it with the cold wallet.
    /// </summary>
    /// <param name="blockchainData">The blockchain data to process</param>
    /// <param name="walletAddress">Target wallet address</param>
    /// <returns>Processing result</returns>
    Task<DataProcessingResult> ProcessBlockchainDataAsync(BlockchainDataCollection blockchainData, string walletAddress);

    /// <summary>
    /// Creates a secure export package containing wallet public information for online queries.
    /// </summary>
    /// <param name="walletInfo">Wallet information to export</param>
    /// <param name="exportPath">Path where to save the package</param>
    /// <returns>Export result</returns>
    Task<DataExportResult> CreateWalletQueryPackageAsync(WalletQueryInfo walletInfo, string exportPath);

    /// <summary>
    /// Imports transaction history from a secure data package.
    /// </summary>
    /// <param name="package">Secure data package containing transaction history</param>
    /// <param name="walletAddress">Target wallet address</param>
    /// <returns>Import result with transaction count</returns>
    Task<TransactionImportResult> ImportTransactionHistoryAsync(SecureDataPackage package, string walletAddress);

    /// <summary>
    /// Imports account balance information from a secure data package.
    /// </summary>
    /// <param name="package">Secure data package containing balance information</param>
    /// <param name="walletAddress">Target wallet address</param>
    /// <returns>Import result with balance information</returns>
    Task<BalanceImportResult> ImportAccountBalanceAsync(SecureDataPackage package, string walletAddress);

    /// <summary>
    /// Verifies that imported data is consistent with existing wallet data.
    /// </summary>
    /// <param name="walletAddress">Wallet address to verify</param>
    /// <returns>Consistency check result</returns>
    Task<DataConsistencyResult> VerifyDataConsistencyAsync(string walletAddress);

    /// <summary>
    /// Gets the status of the last data import operation.
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    /// <returns>Import status information</returns>
    Task<ImportStatusInfo> GetLastImportStatusAsync(string walletAddress);

    /// <summary>
    /// Clears all imported blockchain data for a wallet (emergency operation).
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    /// <param name="confirmationCode">Security confirmation code</param>
    /// <returns>Clear operation result</returns>
    Task<DataClearResult> ClearImportedDataAsync(string walletAddress, string confirmationCode);

    /// <summary>
    /// Event fired when data import is completed.
    /// </summary>
    event EventHandler<DataImportCompletedEventArgs>? DataImportCompleted;

    /// <summary>
    /// Event fired when data validation fails.
    /// </summary>
    event EventHandler<DataValidationFailedEventArgs>? DataValidationFailed;
}

/// <summary>
/// Information about wallet addresses and public keys for online queries.
/// </summary>
public class WalletQueryInfo
{
    public string Address { get; set; } = string.Empty;
    public string? ExtendedPublicKey { get; set; }
    public List<string> DerivedAddresses { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string WalletName { get; set; } = string.Empty;
    public Dictionary<string, string> Metadata { get; set; } = new();
}

/// <summary>
/// Result of data import operations.
/// </summary>
public class DataImportResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int ImportedTransactions { get; set; }
    public int ImportedAccounts { get; set; }
    public DateTime ImportTime { get; set; } = DateTime.UtcNow;
    public List<string> Warnings { get; set; } = new();
    public List<string> Errors { get; set; } = new();
    public DataValidationResult? ValidationResult { get; set; }
}

/// <summary>
/// Result of data export operations.
/// </summary>
public class DataExportResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string ExportPath { get; set; } = string.Empty;
    public int ExportedAddresses { get; set; }
    public DateTime ExportTime { get; set; } = DateTime.UtcNow;
    public string PackageId { get; set; } = string.Empty;
}

/// <summary>
/// Result of data processing operations.
/// </summary>
public class DataProcessingResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int ProcessedTransactions { get; set; }
    public int UpdatedBalances { get; set; }
    public DateTime ProcessingTime { get; set; } = DateTime.UtcNow;
    public List<string> ProcessingNotes { get; set; } = new();
}

/// <summary>
/// Result of transaction import operations.
/// </summary>
public class TransactionImportResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int ImportedTransactions { get; set; }
    public int SkippedTransactions { get; set; }
    public int DuplicateTransactions { get; set; }
    public DateTime ImportTime { get; set; } = DateTime.UtcNow;
    public DateRange? TransactionDateRange { get; set; }
}

/// <summary>
/// Result of balance import operations.
/// </summary>
public class BalanceImportResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public decimal TrxBalance { get; set; }
    public decimal UsdtBalance { get; set; }
    public Dictionary<string, decimal> TokenBalances { get; set; } = new();
    public DateTime BalanceTimestamp { get; set; }
    public long? BlockNumber { get; set; }
}

/// <summary>
/// Result of data consistency verification.
/// </summary>
public class DataConsistencyResult
{
    public bool IsConsistent { get; set; }
    public List<string> Inconsistencies { get; set; } = new();
    public List<string> Recommendations { get; set; } = new();
    public DateTime VerificationTime { get; set; } = DateTime.UtcNow;
    public ConsistencyMetrics? Metrics { get; set; }
}

/// <summary>
/// Metrics for data consistency verification.
/// </summary>
public class ConsistencyMetrics
{
    public int TotalTransactions { get; set; }
    public int VerifiedTransactions { get; set; }
    public decimal BalanceDiscrepancy { get; set; }
    public int MissingTransactions { get; set; }
    public int DuplicateTransactions { get; set; }
}

/// <summary>
/// Information about import status.
/// </summary>
public class ImportStatusInfo
{
    public DateTime? LastImportTime { get; set; }
    public string LastImportSource { get; set; } = string.Empty;
    public int TotalImportedTransactions { get; set; }
    public bool HasPendingImports { get; set; }
    public List<string> RecentImportFiles { get; set; } = new();
}

/// <summary>
/// Result of data clear operations.
/// </summary>
public class DataClearResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int ClearedTransactions { get; set; }
    public int ClearedBalanceRecords { get; set; }
    public DateTime ClearTime { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Event arguments for data import completion.
/// </summary>
public class DataImportCompletedEventArgs : EventArgs
{
    public string WalletAddress { get; set; } = string.Empty;
    public DataImportResult ImportResult { get; set; } = new();
}

/// <summary>
/// Event arguments for data validation failure.
/// </summary>
public class DataValidationFailedEventArgs : EventArgs
{
    public string PackagePath { get; set; } = string.Empty;
    public DataValidationResult ValidationResult { get; set; } = new();
}
