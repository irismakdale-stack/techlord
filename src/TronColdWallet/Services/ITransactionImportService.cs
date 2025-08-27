#nullable enable
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TronColdWallet.Models;
using TronColdWallet.Core.Models;

namespace TronColdWallet.Services;

/// <summary>
/// Service for importing and managing external transaction data in offline mode.
/// Provides comprehensive transaction import, validation, and synchronization capabilities.
/// </summary>
public interface ITransactionImportService
{
    /// <summary>
    /// Imports transaction data from external source (e.g., from online device).
    /// </summary>
    /// <param name="transactionData">Transaction data JSON</param>
    Task ImportTransactionDataAsync(string transactionData);

    /// <summary>
    /// Imports transaction data from a file.
    /// </summary>
    /// <param name="filePath">File path containing transaction data</param>
    Task ImportTransactionDataFromFileAsync(string filePath);

    /// <summary>
    /// Exports transaction history for external use.
    /// </summary>
    /// <param name="walletAddress">Wallet address to export transactions for</param>
    /// <param name="startDate">Optional start date filter</param>
    /// <param name="endDate">Optional end date filter</param>
    /// <returns>Transaction data JSON</returns>
    Task<string> ExportTransactionDataAsync(string walletAddress, DateTime? startDate = null, DateTime? endDate = null);

    /// <summary>
    /// Adds a manual transaction record (e.g., for incoming transactions detected externally).
    /// </summary>
    /// <param name="transaction">Transaction to add</param>
    Task AddManualTransactionAsync(TronTransaction transaction);

    /// <summary>
    /// Updates an existing transaction with new information.
    /// </summary>
    /// <param name="transactionId">Transaction ID</param>
    /// <param name="updatedTransaction">Updated transaction data</param>
    Task UpdateTransactionAsync(string transactionId, TronTransaction updatedTransaction);

    /// <summary>
    /// Marks a transaction as confirmed.
    /// </summary>
    /// <param name="transactionId">Transaction ID</param>
    /// <param name="blockNumber">Block number where transaction was confirmed</param>
    /// <param name="confirmationTime">Time when transaction was confirmed</param>
    Task MarkTransactionConfirmedAsync(string transactionId, long blockNumber, DateTime confirmationTime);

    /// <summary>
    /// Gets transactions for a specific wallet address.
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    /// <param name="includeIncoming">Include incoming transactions</param>
    /// <param name="includeOutgoing">Include outgoing transactions</param>
    /// <returns>List of transactions</returns>
    Task<IEnumerable<TronTransaction>> GetTransactionsForWalletAsync(string walletAddress, bool includeIncoming = true, bool includeOutgoing = true);

    /// <summary>
    /// Validates and processes imported transaction data.
    /// </summary>
    /// <param name="transactionData">Raw transaction data</param>
    /// <returns>Processed transactions</returns>
    Task<IEnumerable<TronTransaction>> ProcessImportedTransactionDataAsync(string transactionData);

    /// <summary>
    /// Validates transaction data integrity.
    /// </summary>
    /// <param name="transaction">Transaction to validate</param>
    /// <returns>True if transaction is valid</returns>
    Task<bool> ValidateTransactionAsync(TronTransaction transaction);

    /// <summary>
    /// Synchronizes transaction data with balance information.
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    Task SynchronizeTransactionsWithBalanceAsync(string walletAddress);

    /// <summary>
    /// Detects and imports missing transactions based on balance discrepancies.
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    /// <param name="expectedTrxBalance">Expected TRX balance</param>
    /// <param name="expectedUsdtBalance">Expected USDT balance</param>
    /// <returns>Number of missing transactions detected</returns>
    Task<int> DetectMissingTransactionsAsync(string walletAddress, decimal expectedTrxBalance, decimal expectedUsdtBalance);

    /// <summary>
    /// Backs up transaction data to a secure location.
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    /// <param name="backupPath">Optional backup path</param>
    /// <returns>Backup file path</returns>
    Task<string> BackupTransactionDataAsync(string walletAddress, string? backupPath = null);

    /// <summary>
    /// Restores transaction data from backup.
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    /// <param name="backupPath">Backup file path</param>
    Task RestoreTransactionDataAsync(string walletAddress, string backupPath);

    /// <summary>
    /// Merges transaction data from multiple sources.
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    /// <param name="transactionSources">List of transaction data sources</param>
    /// <returns>Number of transactions merged</returns>
    Task<int> MergeTransactionDataAsync(string walletAddress, IEnumerable<string> transactionSources);

    /// <summary>
    /// Imports blockchain data from a secure data package.
    /// </summary>
    /// <param name="securePackage">Secure data package containing blockchain data</param>
    /// <param name="walletAddress">Target wallet address</param>
    /// <returns>Import result with detailed information</returns>
    Task<BlockchainDataImportResult> ImportBlockchainDataAsync(SecureDataPackage securePackage, string walletAddress);

    /// <summary>
    /// Imports a collection of blockchain data (accounts, transactions, balances).
    /// </summary>
    /// <param name="dataCollection">Blockchain data collection</param>
    /// <param name="walletAddress">Target wallet address</param>
    /// <returns>Import result with detailed information</returns>
    Task<BlockchainDataImportResult> ImportBlockchainDataCollectionAsync(BlockchainDataCollection dataCollection, string walletAddress);

    /// <summary>
    /// Validates imported blockchain data for consistency and integrity.
    /// </summary>
    /// <param name="walletAddress">Wallet address to validate</param>
    /// <returns>Validation result</returns>
    Task<DataValidationResult> ValidateImportedDataAsync(string walletAddress);

    /// <summary>
    /// Gets comprehensive transaction history including imported data.
    /// </summary>
    /// <returns>All transactions</returns>
    Task<IEnumerable<TronTransaction>> GetTransactionHistoryAsync();

    /// <summary>
    /// Deletes a transaction from the history.
    /// </summary>
    /// <param name="transactionId">Transaction ID to delete</param>
    Task DeleteTransactionAsync(string transactionId);

    /// <summary>
    /// Merges duplicate transactions and resolves conflicts.
    /// </summary>
    /// <param name="walletAddress">Wallet address to process</param>
    /// <returns>Merge result with statistics</returns>
    Task<TransactionMergeResult> MergeDuplicateTransactionsAsync(string walletAddress);

    /// <summary>
    /// Event fired when transactions are imported.
    /// </summary>
    event EventHandler<TransactionsImportedEventArgs>? TransactionsImported;

    /// <summary>
    /// Event fired when a transaction is updated.
    /// </summary>
    event EventHandler<TransactionUpdatedEventArgs>? TransactionUpdated;
}

/// <summary>
/// Result of blockchain data import operations.
/// </summary>
public class BlockchainDataImportResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int ImportedTransactions { get; set; }
    public int ImportedAccounts { get; set; }
    public int UpdatedBalances { get; set; }
    public int SkippedTransactions { get; set; }
    public int DuplicateTransactions { get; set; }
    public DateTime ImportTime { get; set; } = DateTime.UtcNow;
    public List<string> Warnings { get; set; } = new();
    public List<string> Errors { get; set; } = new();
    public DataValidationResult? ValidationResult { get; set; }
    public Dictionary<string, object> Metadata { get; set; } = new();
}

/// <summary>
/// Result of transaction merge operations.
/// </summary>
public class TransactionMergeResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int MergedTransactions { get; set; }
    public int RemovedDuplicates { get; set; }
    public int ResolvedConflicts { get; set; }
    public DateTime MergeTime { get; set; } = DateTime.UtcNow;
    public List<string> MergeNotes { get; set; } = new();
}

/// <summary>
/// Event arguments for transaction import events.
/// </summary>
public class TransactionsImportedEventArgs : EventArgs
{
    /// <summary>
    /// Wallet address.
    /// </summary>
    public string WalletAddress { get; set; } = "";

    /// <summary>
    /// Number of transactions imported.
    /// </summary>
    public int TransactionCount { get; set; }

    /// <summary>
    /// Import timestamp.
    /// </summary>
    public DateTime ImportTimestamp { get; set; }

    /// <summary>
    /// Source of the import.
    /// </summary>
    public string Source { get; set; } = "";

    /// <summary>
    /// List of imported transaction IDs.
    /// </summary>
    public List<string> TransactionIds { get; set; } = new();
}

/// <summary>
/// Event arguments for transaction update events.
/// </summary>
public class TransactionUpdatedEventArgs : EventArgs
{
    /// <summary>
    /// Transaction ID.
    /// </summary>
    public string TransactionId { get; set; } = "";

    /// <summary>
    /// Wallet address.
    /// </summary>
    public string WalletAddress { get; set; } = "";

    /// <summary>
    /// Update timestamp.
    /// </summary>
    public DateTime UpdateTimestamp { get; set; }

    /// <summary>
    /// Type of update performed.
    /// </summary>
    public TransactionUpdateType UpdateType { get; set; }

    /// <summary>
    /// Previous transaction status.
    /// </summary>
    public TransactionStatus? PreviousStatus { get; set; }

    /// <summary>
    /// New transaction status.
    /// </summary>
    public TransactionStatus NewStatus { get; set; }
}

/// <summary>
/// Types of transaction updates.
/// </summary>
public enum TransactionUpdateType
{
    /// <summary>
    /// Transaction was added.
    /// </summary>
    Added,

    /// <summary>
    /// Transaction was modified.
    /// </summary>
    Modified,

    /// <summary>
    /// Transaction was confirmed.
    /// </summary>
    Confirmed,

    /// <summary>
    /// Transaction was marked as failed.
    /// </summary>
    Failed,

    /// <summary>
    /// Transaction was deleted.
    /// </summary>
    Deleted
}
