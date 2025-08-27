#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using TronColdWallet.Models;
using TronColdWallet.Core.Models;
using TronColdWallet.Extensions;

namespace TronColdWallet.Services;

/// <summary>
/// Production-ready service for managing wallet balance data in offline mode.
/// Provides comprehensive balance tracking, caching, validation, and synchronization capabilities.
/// </summary>
public class BalanceService : IBalanceService
{
    private readonly IFileService _fileService;
    private readonly ITransactionService _transactionService;
    private readonly ILogger<BalanceService> _logger;
    private readonly Dictionary<string, WalletBalance> _balanceCache = new();
    private readonly object _cacheLock = new();

    public BalanceService(
        IFileService fileService,
        ITransactionService transactionService,
        ILogger<BalanceService> logger)
    {
        _fileService = fileService ?? throw new ArgumentNullException(nameof(fileService));
        _transactionService = transactionService ?? throw new ArgumentNullException(nameof(transactionService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public event EventHandler<BalanceUpdatedEventArgs>? BalanceUpdated;

    public async Task<decimal> GetTrxBalanceAsync(string walletAddress)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(walletAddress))
                throw new ArgumentException("Wallet address cannot be null or empty", nameof(walletAddress));

            var balance = await GetWalletBalanceInternalAsync(walletAddress);
            return balance.TrxBalance;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get TRX balance for {Address}", walletAddress);
            return 0;
        }
    }

    public async Task<decimal> GetUsdtBalanceAsync(string walletAddress)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(walletAddress))
                throw new ArgumentException("Wallet address cannot be null or empty", nameof(walletAddress));

            var balance = await GetWalletBalanceInternalAsync(walletAddress);
            return balance.UsdtBalance;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get USDT balance for {Address}", walletAddress);
            return 0;
        }
    }

    public async Task<WalletBalance> GetWalletBalanceAsync(string walletAddress)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(walletAddress))
                throw new ArgumentException("Wallet address cannot be null or empty", nameof(walletAddress));

            return await GetWalletBalanceInternalAsync(walletAddress);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get wallet balance for {Address}", walletAddress);
            return CreateDefaultBalance(walletAddress);
        }
    }

    public async Task UpdateTrxBalanceAsync(string walletAddress, decimal balance, bool isManual = false, long? blockNumber = null)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(walletAddress))
                throw new ArgumentException("Wallet address cannot be null or empty", nameof(walletAddress));

            if (balance < 0)
                throw new ArgumentException("Balance cannot be negative", nameof(balance));

            var walletBalance = await GetWalletBalanceInternalAsync(walletAddress);
            var previousBalance = walletBalance.TrxBalance;

            walletBalance.TrxBalance = balance;
            walletBalance.LastUpdated = DateTime.UtcNow;
            walletBalance.IsManual = isManual;
            if (blockNumber.HasValue)
                walletBalance.LastVerifiedBlock = blockNumber.Value;

            await SaveWalletBalanceAsync(walletAddress, walletBalance);

            // Fire balance updated event
            OnBalanceUpdated(new BalanceUpdatedEventArgs
            {
                WalletAddress = walletAddress,
                PreviousTrxBalance = previousBalance,
                NewTrxBalance = balance,
                PreviousUsdtBalance = walletBalance.UsdtBalance,
                NewUsdtBalance = walletBalance.UsdtBalance,
                UpdateTimestamp = DateTime.UtcNow,
                IsManualUpdate = isManual
            });

            _logger.LogInformation("Updated TRX balance for {Address}: {Balance} (Manual: {IsManual})", 
                walletAddress, balance, isManual);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update TRX balance for {Address}", walletAddress);
            throw;
        }
    }

    public async Task UpdateUsdtBalanceAsync(string walletAddress, decimal balance, bool isManual = false, long? blockNumber = null)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(walletAddress))
                throw new ArgumentException("Wallet address cannot be null or empty", nameof(walletAddress));

            if (balance < 0)
                throw new ArgumentException("Balance cannot be negative", nameof(balance));

            var walletBalance = await GetWalletBalanceInternalAsync(walletAddress);
            var previousBalance = walletBalance.UsdtBalance;

            walletBalance.UsdtBalance = balance;
            walletBalance.LastUpdated = DateTime.UtcNow;
            walletBalance.IsManual = isManual;
            if (blockNumber.HasValue)
                walletBalance.LastVerifiedBlock = blockNumber.Value;

            await SaveWalletBalanceAsync(walletAddress, walletBalance);

            // Fire balance updated event
            OnBalanceUpdated(new BalanceUpdatedEventArgs
            {
                WalletAddress = walletAddress,
                PreviousTrxBalance = walletBalance.TrxBalance,
                NewTrxBalance = walletBalance.TrxBalance,
                PreviousUsdtBalance = previousBalance,
                NewUsdtBalance = balance,
                UpdateTimestamp = DateTime.UtcNow,
                IsManualUpdate = isManual
            });

            _logger.LogInformation("Updated USDT balance for {Address}: {Balance} (Manual: {IsManual})", 
                walletAddress, balance, isManual);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update USDT balance for {Address}", walletAddress);
            throw;
        }
    }

    public async Task UpdateBalancesAsync(string walletAddress, decimal trxBalance, decimal usdtBalance, bool isManual = false, long? blockNumber = null)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(walletAddress))
                throw new ArgumentException("Wallet address cannot be null or empty", nameof(walletAddress));

            if (trxBalance < 0 || usdtBalance < 0)
                throw new ArgumentException("Balances cannot be negative");

            var walletBalance = await GetWalletBalanceInternalAsync(walletAddress);
            var previousTrxBalance = walletBalance.TrxBalance;
            var previousUsdtBalance = walletBalance.UsdtBalance;

            walletBalance.TrxBalance = trxBalance;
            walletBalance.UsdtBalance = usdtBalance;
            walletBalance.LastUpdated = DateTime.UtcNow;
            walletBalance.IsManual = isManual;
            if (blockNumber.HasValue)
                walletBalance.LastVerifiedBlock = blockNumber.Value;

            await SaveWalletBalanceAsync(walletAddress, walletBalance);

            // Fire balance updated event
            OnBalanceUpdated(new BalanceUpdatedEventArgs
            {
                WalletAddress = walletAddress,
                PreviousTrxBalance = previousTrxBalance,
                NewTrxBalance = trxBalance,
                PreviousUsdtBalance = previousUsdtBalance,
                NewUsdtBalance = usdtBalance,
                UpdateTimestamp = DateTime.UtcNow,
                IsManualUpdate = isManual
            });

            _logger.LogInformation("Updated balances for {Address}: TRX={TrxBalance}, USDT={UsdtBalance} (Manual: {IsManual})", 
                walletAddress, trxBalance, usdtBalance, isManual);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update balances for {Address}", walletAddress);
            throw;
        }
    }

    public async Task<DateTime?> GetLastBalanceUpdateAsync(string walletAddress)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(walletAddress))
                throw new ArgumentException("Wallet address cannot be null or empty", nameof(walletAddress));

            var balance = await GetWalletBalanceInternalAsync(walletAddress);
            return balance.LastUpdated;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get last balance update for {Address}", walletAddress);
            return null;
        }
    }

    private async Task<WalletBalance> GetWalletBalanceInternalAsync(string walletAddress)
    {
        lock (_cacheLock)
        {
            if (_balanceCache.TryGetValue(walletAddress, out var cachedBalance))
                return cachedBalance;
        }

        try
        {
            var balanceFilePath = await GetBalanceFilePathAsync(walletAddress);
            if (await _fileService.FileExistsAsync(balanceFilePath))
            {
                var balance = await _fileService.LoadJsonFileAsync<WalletBalance>(balanceFilePath);
                if (balance != null)
                {
                    lock (_cacheLock)
                    {
                        _balanceCache[walletAddress] = balance;
                    }
                    return balance;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load balance file for {Address}", walletAddress);
        }

        // Return default balance if file doesn't exist or failed to load
        var defaultBalance = CreateDefaultBalance(walletAddress);
        lock (_cacheLock)
        {
            _balanceCache[walletAddress] = defaultBalance;
        }
        return defaultBalance;
    }

    private WalletBalance CreateDefaultBalance(string walletAddress)
    {
        return new WalletBalance
        {
            WalletAddress = walletAddress,
            TrxBalance = 0,
            UsdtBalance = 0,
            LastUpdated = DateTime.UtcNow,
            IsManual = false,
            Version = "1.0"
        };
    }

    private async Task SaveWalletBalanceAsync(string walletAddress, WalletBalance balance)
    {
        try
        {
            var balanceFilePath = await GetBalanceFilePathAsync(walletAddress);
            await _fileService.SaveJsonFileAsync(balanceFilePath, balance);

            lock (_cacheLock)
            {
                _balanceCache[walletAddress] = balance;
            }

            _logger.LogDebug("Saved balance for {Address}", walletAddress);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save balance for {Address}", walletAddress);
            throw;
        }
    }

    private async Task<string> GetBalanceFilePathAsync(string walletAddress)
    {
        await _fileService.EnsureDataDirectoryAsync();
        var sanitizedAddress = SanitizeFileName(walletAddress);
        return Path.Combine(await _fileService.EnsureDataDirectoryAsync(), $"balance_{sanitizedAddress}.json");
    }

    private static string SanitizeFileName(string fileName)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        return string.Join("_", fileName.Split(invalidChars, StringSplitOptions.RemoveEmptyEntries));
    }

    private void OnBalanceUpdated(BalanceUpdatedEventArgs args)
    {
        try
        {
            BalanceUpdated?.Invoke(this, args);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error firing balance updated event");
        }
    }

    public async Task ImportBalanceDataAsync(string balanceData)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(balanceData))
                throw new ArgumentException("Balance data cannot be null or empty", nameof(balanceData));

            _logger.LogInformation("Importing balance data");

            var importData = JsonSerializer.Deserialize<BalanceImportData>(balanceData);
            if (importData == null)
                throw new ArgumentException("Invalid balance data format");

            var importedCount = 0;
            foreach (var balanceEntry in importData.Balances)
            {
                if (string.IsNullOrWhiteSpace(balanceEntry.Address))
                {
                    _logger.LogWarning("Skipping balance entry with empty address");
                    continue;
                }

                await UpdateBalancesAsync(
                    balanceEntry.Address,
                    balanceEntry.TrxBalance,
                    balanceEntry.UsdtBalance,
                    isManual: true,
                    blockNumber: importData.BlockNumber);

                importedCount++;
            }

            _logger.LogInformation("Imported balance data for {Count} wallets from source: {Source}",
                importedCount, importData.Source);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import balance data");
            throw;
        }
    }

    public async Task<string> ExportBalanceDataAsync(string walletAddress)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(walletAddress))
                throw new ArgumentException("Wallet address cannot be null or empty", nameof(walletAddress));

            var balance = await GetWalletBalanceInternalAsync(walletAddress);
            var exportData = new BalanceImportData
            {
                Timestamp = DateTime.UtcNow,
                Source = "TronColdWallet",
                BlockNumber = balance.LastVerifiedBlock,
                Balances = new List<BalanceEntry>
                {
                    new()
                    {
                        Address = walletAddress,
                        TrxBalance = balance.TrxBalance,
                        UsdtBalance = balance.UsdtBalance,
                        Timestamp = balance.LastUpdated
                    }
                }
            };

            var json = JsonSerializer.Serialize(exportData, new JsonSerializerOptions { WriteIndented = true });
            _logger.LogInformation("Exported balance data for {Address}", walletAddress);
            return json;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export balance data for {Address}", walletAddress);
            throw;
        }
    }

    public async Task<(decimal TrxBalance, decimal UsdtBalance)> CalculateBalanceFromTransactionsAsync(
        string walletAddress, decimal initialTrxBalance = 0, decimal initialUsdtBalance = 0)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(walletAddress))
                throw new ArgumentException("Wallet address cannot be null or empty", nameof(walletAddress));

            var transactions = await _transactionService.GetTransactionHistoryAsync();
            var walletTransactions = transactions.Where(t =>
                string.Equals(t.FromAddress, walletAddress, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(t.ToAddress, walletAddress, StringComparison.OrdinalIgnoreCase))
                .OrderBy(t => t.Timestamp)
                .ToList();

            var trxBalance = initialTrxBalance;
            var usdtBalance = initialUsdtBalance;

            foreach (var transaction in walletTransactions)
            {
                if (transaction.IsOutgoingFor(walletAddress))
                {
                    // Outgoing transaction
                    if (transaction.Type == Core.Models.TransactionType.TransferContract)
                    {
                        trxBalance -= transaction.GetAmountInDisplayUnits();
                        trxBalance -= transaction.GetFeeInTrx(); // Subtract fee
                    }
                    else if (transaction.Type == Core.Models.TransactionType.TriggerSmartContract)
                    {
                        usdtBalance -= transaction.GetAmountInDisplayUnits();
                        trxBalance -= transaction.GetFeeInTrx(); // Fee is always in TRX
                    }
                }
                else if (transaction.IsIncomingFor(walletAddress))
                {
                    // Incoming transaction
                    if (transaction.Type == Core.Models.TransactionType.TransferContract)
                    {
                        trxBalance += transaction.GetAmountInDisplayUnits();
                    }
                    else if (transaction.Type == Core.Models.TransactionType.TriggerSmartContract)
                    {
                        usdtBalance += transaction.GetAmountInDisplayUnits();
                    }
                }
            }

            _logger.LogDebug("Calculated balance for {Address}: TRX={TrxBalance}, USDT={UsdtBalance} from {Count} transactions",
                walletAddress, trxBalance, usdtBalance, walletTransactions.Count);

            return (Math.Max(0, trxBalance), Math.Max(0, usdtBalance));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to calculate balance from transactions for {Address}", walletAddress);
            return (initialTrxBalance, initialUsdtBalance);
        }
    }

    public async Task UpdateBalanceFromTransactionAsync(string walletAddress, TronTransaction transaction)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(walletAddress))
                throw new ArgumentException("Wallet address cannot be null or empty", nameof(walletAddress));

            if (transaction == null)
                throw new ArgumentNullException(nameof(transaction));

            var currentBalance = await GetWalletBalanceInternalAsync(walletAddress);

            if (transaction.IsOutgoingFor(walletAddress))
            {
                // Outgoing transaction
                if (transaction.Type == Core.Models.TransactionType.TransferContract)
                {
                    currentBalance.TrxBalance -= transaction.GetAmountInDisplayUnits();
                    currentBalance.TrxBalance -= transaction.GetFeeInTrx();
                }
                else if (transaction.Type == Core.Models.TransactionType.TriggerSmartContract)
                {
                    currentBalance.UsdtBalance -= transaction.GetAmountInDisplayUnits();
                    currentBalance.TrxBalance -= transaction.GetFeeInTrx();
                }
            }
            else if (transaction.IsIncomingFor(walletAddress))
            {
                // Incoming transaction
                if (transaction.Type == Core.Models.TransactionType.TransferContract)
                {
                    currentBalance.TrxBalance += transaction.GetAmountInDisplayUnits();
                }
                else if (transaction.Type == Core.Models.TransactionType.TriggerSmartContract)
                {
                    currentBalance.UsdtBalance += transaction.GetAmountInDisplayUnits();
                }
            }

            // Ensure balances don't go negative
            currentBalance.TrxBalance = Math.Max(0, currentBalance.TrxBalance);
            currentBalance.UsdtBalance = Math.Max(0, currentBalance.UsdtBalance);
            currentBalance.LastUpdated = DateTime.UtcNow;

            await SaveWalletBalanceAsync(walletAddress, currentBalance);

            _logger.LogInformation("Updated balance from transaction {TxId} for {Address}",
                transaction.TxId, walletAddress);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update balance from transaction for {Address}", walletAddress);
            throw;
        }
    }

    public async Task<bool> ValidateBalanceIntegrityAsync(string walletAddress)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(walletAddress))
                throw new ArgumentException("Wallet address cannot be null or empty", nameof(walletAddress));

            var storedBalance = await GetWalletBalanceInternalAsync(walletAddress);
            var (calculatedTrx, calculatedUsdt) = await CalculateBalanceFromTransactionsAsync(walletAddress);

            var trxDifference = Math.Abs(storedBalance.TrxBalance - calculatedTrx);
            var usdtDifference = Math.Abs(storedBalance.UsdtBalance - calculatedUsdt);

            // Allow small differences due to rounding
            const decimal tolerance = 0.000001m;
            var isValid = trxDifference <= tolerance && usdtDifference <= tolerance;

            if (!isValid)
            {
                _logger.LogWarning("Balance integrity check failed for {Address}. " +
                    "Stored: TRX={StoredTrx}, USDT={StoredUsdt}. " +
                    "Calculated: TRX={CalcTrx}, USDT={CalcUsdt}",
                    walletAddress, storedBalance.TrxBalance, storedBalance.UsdtBalance,
                    calculatedTrx, calculatedUsdt);
            }

            return isValid;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to validate balance integrity for {Address}", walletAddress);
            return false;
        }
    }

    public async Task ClearBalanceCacheAsync()
    {
        try
        {
            lock (_cacheLock)
            {
                _balanceCache.Clear();
            }

            _logger.LogInformation("Cleared balance cache");
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to clear balance cache");
            throw;
        }
    }

    public async Task<string> BackupBalanceDataAsync(string walletAddress, string? backupPath = null)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(walletAddress))
                throw new ArgumentException("Wallet address cannot be null or empty", nameof(walletAddress));

            var balanceFilePath = await GetBalanceFilePathAsync(walletAddress);
            if (!await _fileService.FileExistsAsync(balanceFilePath))
                throw new FileNotFoundException($"Balance file not found for {walletAddress}");

            var actualBackupPath = await _fileService.CreateBackupAsync(balanceFilePath, backupPath);

            _logger.LogInformation("Created balance backup for {Address}: {BackupPath}",
                walletAddress, actualBackupPath);

            return actualBackupPath;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to backup balance data for {Address}", walletAddress);
            throw;
        }
    }

    public async Task RestoreBalanceDataAsync(string walletAddress, string backupPath)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(walletAddress))
                throw new ArgumentException("Wallet address cannot be null or empty", nameof(walletAddress));

            if (string.IsNullOrWhiteSpace(backupPath))
                throw new ArgumentException("Backup path cannot be null or empty", nameof(backupPath));

            if (!await _fileService.FileExistsAsync(backupPath))
                throw new FileNotFoundException($"Backup file not found: {backupPath}");

            // Validate backup file
            var backupBalance = await _fileService.LoadJsonFileAsync<WalletBalance>(backupPath);
            if (backupBalance == null)
                throw new InvalidDataException("Invalid backup file format");

            if (!string.Equals(backupBalance.WalletAddress, walletAddress, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Backup file is for a different wallet address");

            // Restore the balance
            var balanceFilePath = await GetBalanceFilePathAsync(walletAddress);
            await _fileService.SaveJsonFileAsync(balanceFilePath, backupBalance);

            // Clear cache to force reload
            lock (_cacheLock)
            {
                _balanceCache.Remove(walletAddress);
            }

            _logger.LogInformation("Restored balance data for {Address} from {BackupPath}",
                walletAddress, backupPath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to restore balance data for {Address} from {BackupPath}",
                walletAddress, backupPath);
            throw;
        }
    }


}
