using Microsoft.Extensions.Logging;
using TronColdWalletSync.Core.Models;

namespace TronColdWalletSync.Services;

/// <summary>
/// Service for synchronizing wallet data with the TRON blockchain.
/// </summary>
public class WalletSyncService
{
    private readonly TronApiService _tronApiService;
    private readonly ILogger<WalletSyncService> _logger;

    public WalletSyncService(TronApiService tronApiService, ILogger<WalletSyncService> logger)
    {
        _tronApiService = tronApiService;
        _logger = logger;
    }

    /// <summary>
    /// Event fired when sync progress updates.
    /// </summary>
    public event EventHandler<SyncProgressEventArgs>? SyncProgressChanged;

    /// <summary>
    /// Event fired when sync completes.
    /// </summary>
    public event EventHandler<SyncCompletedEventArgs>? SyncCompleted;

    /// <summary>
    /// Synchronizes a single wallet with the blockchain.
    /// </summary>
    public async Task<WalletTransactionHistory> SyncWalletAsync(string address, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Starting sync for wallet {Address}", address);
            
            OnSyncProgressChanged(new SyncProgressEventArgs(address, "Starting synchronization...", 0));

            // Get account info and balances
            OnSyncProgressChanged(new SyncProgressEventArgs(address, "Retrieving account information...", 25));
            var walletInfo = await _tronApiService.GetAccountInfoAsync(address);
            
            if (cancellationToken.IsCancellationRequested)
                throw new OperationCanceledException();

            // Get transaction history
            OnSyncProgressChanged(new SyncProgressEventArgs(address, "Retrieving transaction history...", 50));
            var transactions = await _tronApiService.GetTransactionHistoryAsync(address, 200);
            
            if (cancellationToken.IsCancellationRequested)
                throw new OperationCanceledException();

            // Process and validate transactions
            OnSyncProgressChanged(new SyncProgressEventArgs(address, "Processing transactions...", 75));
            var processedTransactions = ProcessTransactions(transactions, address);

            // Create export data
            OnSyncProgressChanged(new SyncProgressEventArgs(address, "Preparing export data...", 90));
            var exportData = new WalletTransactionHistory
            {
                WalletAddress = address,
                ExportedAt = DateTime.UtcNow,
                Transactions = processedTransactions,
                Balances = walletInfo.Balances,
                Resources = walletInfo.Resources,
                DateRange = GetDateRange(processedTransactions),
                Version = "1.0"
            };

            OnSyncProgressChanged(new SyncProgressEventArgs(address, "Sync completed successfully", 100));
            OnSyncCompleted(new SyncCompletedEventArgs(address, true, exportData));

            _logger.LogInformation("Sync completed for wallet {Address}: {TransactionCount} transactions, TRX balance: {TrxBalance}", 
                address, exportData.TotalTransactions, exportData.Balances.TrxBalanceFormatted);

            return exportData;
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Sync cancelled for wallet {Address}", address);
            OnSyncCompleted(new SyncCompletedEventArgs(address, false, null, "Sync was cancelled"));
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Sync failed for wallet {Address}", address);
            OnSyncCompleted(new SyncCompletedEventArgs(address, false, null, ex.Message));
            throw;
        }
    }

    /// <summary>
    /// Synchronizes multiple wallets concurrently.
    /// </summary>
    public async Task<List<WalletTransactionHistory>> SyncMultipleWalletsAsync(
        IEnumerable<string> addresses, 
        int maxConcurrency = 3,
        CancellationToken cancellationToken = default)
    {
        var results = new List<WalletTransactionHistory>();
        var semaphore = new SemaphoreSlim(maxConcurrency, maxConcurrency);
        var tasks = new List<Task<WalletTransactionHistory>>();

        foreach (var address in addresses)
        {
            tasks.Add(SyncWalletWithSemaphoreAsync(address, semaphore, cancellationToken));
        }

        try
        {
            var completedTasks = await Task.WhenAll(tasks);
            results.AddRange(completedTasks);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during multi-wallet sync");
            throw;
        }

        return results;
    }

    /// <summary>
    /// Validates a TRON address format.
    /// </summary>
    public bool ValidateAddress(string address)
    {
        if (string.IsNullOrWhiteSpace(address))
            return false;

        // Basic TRON address validation
        if (!address.StartsWith('T') || address.Length != 34)
            return false;

        // Additional validation could be added here (Base58Check)
        return true;
    }

    /// <summary>
    /// Gets a quick balance check for an address.
    /// </summary>
    public async Task<WalletBalances> GetQuickBalanceAsync(string address)
    {
        try
        {
            var walletInfo = await _tronApiService.GetAccountInfoAsync(address);
            return walletInfo.Balances;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get quick balance for {Address}", address);
            throw;
        }
    }

    /// <summary>
    /// Processes and validates transaction data.
    /// </summary>
    private List<TransactionData> ProcessTransactions(List<TransactionData> transactions, string walletAddress)
    {
        var processed = new List<TransactionData>();

        foreach (var transaction in transactions)
        {
            try
            {
                // Validate transaction data
                if (string.IsNullOrEmpty(transaction.TxId))
                    continue;

                // Ensure direction is correctly set
                if (transaction.FromAddress.Equals(walletAddress, StringComparison.OrdinalIgnoreCase))
                {
                    transaction.Direction = transaction.ToAddress.Equals(walletAddress, StringComparison.OrdinalIgnoreCase) 
                        ? TransactionDirection.Self : TransactionDirection.Outgoing;
                }
                else
                {
                    transaction.Direction = TransactionDirection.Incoming;
                }

                // Calculate confirmations (simplified)
                transaction.Confirmations = transaction.Confirmed ? 20 : 0;

                processed.Add(transaction);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to process transaction {TxId}", transaction.TxId);
            }
        }

        return processed.OrderByDescending(t => t.Timestamp).ToList();
    }

    /// <summary>
    /// Gets the date range for a list of transactions.
    /// </summary>
    private DateRange? GetDateRange(List<TransactionData> transactions)
    {
        if (!transactions.Any())
            return null;

        var timestamps = transactions.Select(t => t.TimestampDateTime).ToList();
        return new DateRange
        {
            Start = timestamps.Min(),
            End = timestamps.Max()
        };
    }

    /// <summary>
    /// Syncs a wallet with semaphore for concurrency control.
    /// </summary>
    private async Task<WalletTransactionHistory> SyncWalletWithSemaphoreAsync(
        string address, 
        SemaphoreSlim semaphore, 
        CancellationToken cancellationToken)
    {
        await semaphore.WaitAsync(cancellationToken);
        try
        {
            return await SyncWalletAsync(address, cancellationToken);
        }
        finally
        {
            semaphore.Release();
        }
    }

    private void OnSyncProgressChanged(SyncProgressEventArgs e)
    {
        SyncProgressChanged?.Invoke(this, e);
    }

    private void OnSyncCompleted(SyncCompletedEventArgs e)
    {
        SyncCompleted?.Invoke(this, e);
    }
}

/// <summary>
/// Event args for sync progress updates.
/// </summary>
public class SyncProgressEventArgs : EventArgs
{
    public string Address { get; }
    public string Message { get; }
    public int ProgressPercentage { get; }

    public SyncProgressEventArgs(string address, string message, int progressPercentage)
    {
        Address = address;
        Message = message;
        ProgressPercentage = progressPercentage;
    }
}

/// <summary>
/// Event args for sync completion.
/// </summary>
public class SyncCompletedEventArgs : EventArgs
{
    public string Address { get; }
    public bool Success { get; }
    public WalletTransactionHistory? Data { get; }
    public string? ErrorMessage { get; }

    public SyncCompletedEventArgs(string address, bool success, WalletTransactionHistory? data, string? errorMessage = null)
    {
        Address = address;
        Success = success;
        Data = data;
        ErrorMessage = errorMessage;
    }
}
