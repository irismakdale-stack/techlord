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
/// Production-ready service for importing and managing external transaction data in offline mode.
/// Provides comprehensive transaction import, validation, synchronization, and backup capabilities.
/// </summary>
public class TransactionImportService : ITransactionImportService
{
    private readonly ITransactionService _transactionService;
    private readonly IBalanceService _balanceService;
    private readonly IFileService _fileService;
    private readonly ILogger<TransactionImportService> _logger;

    public TransactionImportService(
        ITransactionService transactionService,
        IBalanceService balanceService,
        IFileService fileService,
        ILogger<TransactionImportService> logger)
    {
        _transactionService = transactionService ?? throw new ArgumentNullException(nameof(transactionService));
        _balanceService = balanceService ?? throw new ArgumentNullException(nameof(balanceService));
        _fileService = fileService ?? throw new ArgumentNullException(nameof(fileService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public event EventHandler<TransactionsImportedEventArgs>? TransactionsImported;
    public event EventHandler<TransactionUpdatedEventArgs>? TransactionUpdated;

    public async Task ImportTransactionDataAsync(string transactionData)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(transactionData))
                throw new ArgumentException("Transaction data cannot be null or empty", nameof(transactionData));

            _logger.LogInformation("Importing transaction data");

            var transactions = await ProcessImportedTransactionDataAsync(transactionData);
            var importedTransactions = new List<string>();
            var walletAddresses = new HashSet<string>();

            foreach (var transaction in transactions)
            {
                if (await ValidateTransactionAsync(transaction))
                {
                    await _transactionService.SaveTransactionAsync(transaction);
                    if (!string.IsNullOrEmpty(transaction.TxId))
                        importedTransactions.Add(transaction.TxId);

                    // Track wallet addresses for balance updates
                    if (!string.IsNullOrEmpty(transaction.FromAddress))
                        walletAddresses.Add(transaction.FromAddress);
                    if (!string.IsNullOrEmpty(transaction.ToAddress))
                        walletAddresses.Add(transaction.ToAddress);

                    OnTransactionUpdated(new TransactionUpdatedEventArgs
                    {
                        TransactionId = transaction.TxId ?? "",
                        WalletAddress = transaction.FromAddress ?? "",
                        UpdateTimestamp = DateTime.UtcNow,
                        UpdateType = TransactionUpdateType.Added,
                        NewStatus = transaction.Status
                    });

                    _logger.LogDebug("Imported transaction: {TxId}", transaction.TxId);
                }
                else
                {
                    _logger.LogWarning("Skipped invalid transaction: {TxId}", transaction.TxId);
                }
            }

            // Update balances for affected wallets
            foreach (var walletAddress in walletAddresses)
            {
                try
                {
                    await _balanceService.UpdateBalanceFromTransactionAsync(walletAddress, transactions.First(t => 
                        t.FromAddress == walletAddress || t.ToAddress == walletAddress));
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to update balance for wallet {Address}", walletAddress);
                }
            }

            // Fire import completed event
            foreach (var walletAddress in walletAddresses)
            {
                OnTransactionsImported(new TransactionsImportedEventArgs
                {
                    WalletAddress = walletAddress,
                    TransactionCount = importedTransactions.Count,
                    ImportTimestamp = DateTime.UtcNow,
                    Source = "ImportData",
                    TransactionIds = importedTransactions
                });
            }

            _logger.LogInformation("Imported {Count} transactions affecting {WalletCount} wallets", 
                importedTransactions.Count, walletAddresses.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import transaction data");
            throw;
        }
    }

    public async Task ImportTransactionDataFromFileAsync(string filePath)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("File path cannot be null or empty", nameof(filePath));

            if (!await _fileService.FileExistsAsync(filePath))
                throw new FileNotFoundException($"Transaction data file not found: {filePath}");

            var transactionData = await _fileService.LoadTextFileAsync(filePath);
            await ImportTransactionDataAsync(transactionData);

            _logger.LogInformation("Imported transaction data from file: {FilePath}", filePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import transaction data from file: {FilePath}", filePath);
            throw;
        }
    }

    public async Task<string> ExportTransactionDataAsync(string walletAddress, DateTime? startDate = null, DateTime? endDate = null)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(walletAddress))
                throw new ArgumentException("Wallet address cannot be null or empty", nameof(walletAddress));

            var transactions = await GetTransactionsForWalletAsync(walletAddress);
            
            // Apply date filters if provided
            if (startDate.HasValue)
                transactions = transactions.Where(t => t.GetTimestampAsDateTime() >= startDate.Value);
            if (endDate.HasValue)
                transactions = transactions.Where(t => t.GetTimestampAsDateTime() <= endDate.Value);

            var transactionList = transactions.ToList();
            var exportData = new TransactionExportData
            {
                WalletAddress = walletAddress,
                ExportTimestamp = DateTime.UtcNow,
                Transactions = transactionList,
                TotalCount = transactionList.Count,
                DateRange = transactionList.Any() ? new TronColdWallet.Models.DateRange
                {
                    Start = transactionList.Min(t => t.GetTimestampAsDateTime()),
                    End = transactionList.Max(t => t.GetTimestampAsDateTime())
                } : null
            };

            var json = JsonSerializer.Serialize(exportData, new JsonSerializerOptions 
            { 
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            _logger.LogInformation("Exported {Count} transactions for wallet {Address}", 
                transactionList.Count, walletAddress);

            return json;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export transaction data for wallet {Address}", walletAddress);
            throw;
        }
    }

    public async Task AddManualTransactionAsync(TronTransaction transaction)
    {
        try
        {
            if (transaction == null)
                throw new ArgumentNullException(nameof(transaction));

            // Validate transaction
            if (string.IsNullOrEmpty(transaction.TxId))
                throw new ArgumentException("Transaction ID is required");

            if (string.IsNullOrEmpty(transaction.FromAddress) || string.IsNullOrEmpty(transaction.ToAddress))
                throw new ArgumentException("From and To addresses are required");

            if (transaction.Amount < 0)
                throw new ArgumentException("Transaction amount cannot be negative");

            // Set status as confirmed for manual entries
            transaction.Status = TransactionStatus.Confirmed;
            if (transaction.Timestamp == 0)
                transaction.SetTimestampFromDateTime(DateTime.UtcNow);
            
            // Save transaction
            await _transactionService.SaveTransactionAsync(transaction);

            // Update balances
            await _balanceService.UpdateBalanceFromTransactionAsync(transaction.FromAddress, transaction);
            if (transaction.FromAddress != transaction.ToAddress)
                await _balanceService.UpdateBalanceFromTransactionAsync(transaction.ToAddress, transaction);

            OnTransactionUpdated(new TransactionUpdatedEventArgs
            {
                TransactionId = transaction.TxId,
                WalletAddress = transaction.FromAddress,
                UpdateTimestamp = DateTime.UtcNow,
                UpdateType = TransactionUpdateType.Added,
                NewStatus = transaction.Status
            });

            _logger.LogInformation("Added manual transaction: {TxId}", transaction.TxId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to add manual transaction");
            throw;
        }
    }

    public async Task UpdateTransactionAsync(string transactionId, TronTransaction updatedTransaction)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(transactionId))
                throw new ArgumentException("Transaction ID cannot be null or empty", nameof(transactionId));

            if (updatedTransaction == null)
                throw new ArgumentNullException(nameof(updatedTransaction));

            var existingTransactions = await _transactionService.GetTransactionHistoryAsync();
            var existingTransaction = existingTransactions.FirstOrDefault(t => t.TxId == transactionId);

            if (existingTransaction == null)
                throw new ArgumentException($"Transaction not found: {transactionId}");

            var previousStatus = existingTransaction.Status;

            // Update the transaction
            updatedTransaction.TxId = transactionId; // Ensure ID doesn't change
            await _transactionService.SaveTransactionAsync(updatedTransaction);

            OnTransactionUpdated(new TransactionUpdatedEventArgs
            {
                TransactionId = transactionId,
                WalletAddress = updatedTransaction.FromAddress,
                UpdateTimestamp = DateTime.UtcNow,
                UpdateType = TransactionUpdateType.Modified,
                PreviousStatus = previousStatus,
                NewStatus = updatedTransaction.Status
            });

            _logger.LogInformation("Updated transaction: {TxId}", transactionId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update transaction: {TxId}", transactionId);
            throw;
        }
    }

    public async Task MarkTransactionConfirmedAsync(string transactionId, long blockNumber, DateTime confirmationTime)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(transactionId))
                throw new ArgumentException("Transaction ID cannot be null or empty", nameof(transactionId));

            if (blockNumber <= 0)
                throw new ArgumentException("Block number must be positive", nameof(blockNumber));

            var existingTransactions = await _transactionService.GetTransactionHistoryAsync();
            var transaction = existingTransactions.FirstOrDefault(t => t.TxId == transactionId);

            if (transaction == null)
                throw new ArgumentException($"Transaction not found: {transactionId}");

            var previousStatus = transaction.Status;

            // Update transaction status
            transaction.Status = TransactionStatus.Confirmed;
            // Note: Core TronTransaction doesn't have BlockNumber property
            // We'll store this information in the memo field for now
            transaction.Memo = $"Block: {blockNumber}";
            transaction.SetTimestampFromDateTime(confirmationTime);

            await _transactionService.SaveTransactionAsync(transaction);

            OnTransactionUpdated(new TransactionUpdatedEventArgs
            {
                TransactionId = transactionId,
                WalletAddress = transaction.FromAddress,
                UpdateTimestamp = DateTime.UtcNow,
                UpdateType = TransactionUpdateType.Confirmed,
                PreviousStatus = previousStatus,
                NewStatus = TransactionStatus.Confirmed
            });

            _logger.LogInformation("Marked transaction as confirmed: {TxId} in block {BlockNumber}",
                transactionId, blockNumber);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to mark transaction as confirmed: {TxId}", transactionId);
            throw;
        }
    }

    public async Task<IEnumerable<TronTransaction>> GetTransactionsForWalletAsync(string walletAddress, bool includeIncoming = true, bool includeOutgoing = true)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(walletAddress))
                throw new ArgumentException("Wallet address cannot be null or empty", nameof(walletAddress));

            var allTransactions = await _transactionService.GetTransactionHistoryAsync();
            var walletTransactions = allTransactions.Where(t =>
            {
                var isIncoming = t.IsIncomingFor(walletAddress);
                var isOutgoing = t.IsOutgoingFor(walletAddress);

                return (includeIncoming && isIncoming) || (includeOutgoing && isOutgoing);
            }).OrderByDescending(t => t.GetTimestampAsDateTime());

            return walletTransactions;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get transactions for wallet: {Address}", walletAddress);
            throw;
        }
    }

    public Task<IEnumerable<TronTransaction>> ProcessImportedTransactionDataAsync(string transactionData)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(transactionData))
                throw new ArgumentException("Transaction data cannot be null or empty", nameof(transactionData));

            var transactions = new List<TronTransaction>();

            // Try to parse as single transaction first
            try
            {
                var singleTransaction = JsonSerializer.Deserialize<TronTransaction>(transactionData);
                if (singleTransaction != null && !string.IsNullOrEmpty(singleTransaction.TxId))
                {
                    transactions.Add(singleTransaction);
                    return Task.FromResult<IEnumerable<TronTransaction>>(transactions);
                }
            }
            catch
            {
                // Not a single transaction, try other formats
            }

            // Try to parse as transaction export data
            try
            {
                var exportData = JsonSerializer.Deserialize<TransactionExportData>(transactionData);
                if (exportData?.Transactions != null)
                {
                    transactions.AddRange(exportData.Transactions);
                    return Task.FromResult<IEnumerable<TronTransaction>>(transactions);
                }
            }
            catch
            {
                // Not export data format
            }

            // Try to parse as array of transactions
            try
            {
                var transactionArray = JsonSerializer.Deserialize<TronTransaction[]>(transactionData);
                if (transactionArray != null)
                {
                    transactions.AddRange(transactionArray);
                    return Task.FromResult<IEnumerable<TronTransaction>>(transactions);
                }
            }
            catch
            {
                // Not an array format
            }

            // Try to parse as blockchain API response format
            try
            {
                var apiResponse = JsonSerializer.Deserialize<BlockchainApiResponse>(transactionData);
                if (apiResponse?.Data != null && apiResponse.Success)
                {
                    foreach (var txData in apiResponse.Data)
                    {
                        var transaction = ConvertApiDataToTransaction(txData);
                        if (transaction != null)
                            transactions.Add(transaction);
                    }
                    return Task.FromResult<IEnumerable<TronTransaction>>(transactions);
                }
            }
            catch
            {
                // Not API response format
            }

            // Try to parse as new BlockchainTransaction format
            try
            {
                var blockchainTransactions = JsonSerializer.Deserialize<List<BlockchainTransaction>>(transactionData);
                if (blockchainTransactions != null)
                {
                    foreach (var blockchainTx in blockchainTransactions)
                    {
                        var tronTx = blockchainTx.ToTronTransaction();
                        transactions.Add(tronTx);
                    }
                    return Task.FromResult<IEnumerable<TronTransaction>>(transactions);
                }
            }
            catch
            {
                // Not BlockchainTransaction format
            }

            // Try to parse as SecureDataPackage
            try
            {
                var securePackage = JsonSerializer.Deserialize<SecureDataPackage>(transactionData);
                if (securePackage != null && securePackage.DataType == DataPackageType.TransactionHistory)
                {
                    var blockchainTransactions = JsonSerializer.Deserialize<List<BlockchainTransaction>>(securePackage.Payload);
                    if (blockchainTransactions != null)
                    {
                        foreach (var blockchainTx in blockchainTransactions)
                        {
                            var tronTx = blockchainTx.ToTronTransaction();
                            transactions.Add(tronTx);
                        }
                        return Task.FromResult<IEnumerable<TronTransaction>>(transactions);
                    }
                }
            }
            catch
            {
                // Not SecureDataPackage format
            }

            // Try to parse as BlockchainDataCollection
            try
            {
                var dataCollection = JsonSerializer.Deserialize<BlockchainDataCollection>(transactionData);
                if (dataCollection?.Transactions != null)
                {
                    foreach (var blockchainTx in dataCollection.Transactions)
                    {
                        var tronTx = blockchainTx.ToTronTransaction();
                        transactions.Add(tronTx);
                    }
                    return Task.FromResult<IEnumerable<TronTransaction>>(transactions);
                }
            }
            catch
            {
                // Not BlockchainDataCollection format
            }

            throw new ArgumentException("Unable to parse transaction data. Supported formats: single transaction, transaction array, export data, or blockchain API response.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process imported transaction data");
            throw;
        }
    }

    public async Task<bool> ValidateTransactionAsync(TronTransaction transaction)
    {
        try
        {
            if (transaction == null)
                return false;

            // Basic validation
            if (string.IsNullOrEmpty(transaction.TxId))
            {
                _logger.LogWarning("Transaction validation failed: Missing transaction ID");
                return false;
            }

            if (string.IsNullOrEmpty(transaction.FromAddress) || string.IsNullOrEmpty(transaction.ToAddress))
            {
                _logger.LogWarning("Transaction validation failed: Missing addresses for {TxId}", transaction.TxId);
                return false;
            }

            if (transaction.Amount <= 0)
            {
                _logger.LogWarning("Transaction validation failed: Invalid amount for {TxId}", transaction.TxId);
                return false;
            }

            if (transaction.FeeLimit < 0)
            {
                _logger.LogWarning("Transaction validation failed: Negative fee limit for {TxId}", transaction.TxId);
                return false;
            }

            // Check for duplicate transactions
            var existingTransactions = await _transactionService.GetTransactionHistoryAsync();
            if (existingTransactions.Any(t => t.TxId == transaction.TxId))
            {
                _logger.LogDebug("Transaction already exists: {TxId}", transaction.TxId);
                return false; // Not an error, just already exists
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating transaction: {TxId}", transaction?.TxId ?? "Unknown");
            return false;
        }
    }

    public async Task SynchronizeTransactionsWithBalanceAsync(string walletAddress)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(walletAddress))
                throw new ArgumentException("Wallet address cannot be null or empty", nameof(walletAddress));

            // Get current balance and calculate from transactions
            var currentBalance = await _balanceService.GetWalletBalanceAsync(walletAddress);
            var (calculatedTrx, calculatedUsdt) = await _balanceService.CalculateBalanceFromTransactionsAsync(walletAddress);

            // Check for discrepancies
            var trxDifference = Math.Abs(currentBalance.TrxBalance - calculatedTrx);
            var usdtDifference = Math.Abs(currentBalance.UsdtBalance - calculatedUsdt);

            const decimal tolerance = 0.000001m;
            if (trxDifference > tolerance || usdtDifference > tolerance)
            {
                _logger.LogWarning("Balance discrepancy detected for {Address}. " +
                    "Stored: TRX={StoredTrx}, USDT={StoredUsdt}. " +
                    "Calculated: TRX={CalcTrx}, USDT={CalcUsdt}",
                    walletAddress, currentBalance.TrxBalance, currentBalance.UsdtBalance,
                    calculatedTrx, calculatedUsdt);

                // Update balance to match calculated values
                await _balanceService.UpdateBalancesAsync(walletAddress, calculatedTrx, calculatedUsdt, isManual: false);
            }

            _logger.LogInformation("Synchronized transactions with balance for {Address}", walletAddress);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to synchronize transactions with balance for {Address}", walletAddress);
            throw;
        }
    }

    public async Task<int> DetectMissingTransactionsAsync(string walletAddress, decimal expectedTrxBalance, decimal expectedUsdtBalance)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(walletAddress))
                throw new ArgumentException("Wallet address cannot be null or empty", nameof(walletAddress));

            var (calculatedTrx, calculatedUsdt) = await _balanceService.CalculateBalanceFromTransactionsAsync(walletAddress);

            var trxDifference = expectedTrxBalance - calculatedTrx;
            var usdtDifference = expectedUsdtBalance - calculatedUsdt;

            var missingTransactionCount = 0;

            // If there's a positive difference, it suggests missing incoming transactions
            if (trxDifference > 0.000001m)
            {
                _logger.LogWarning("Potential missing TRX transactions for {Address}. Expected: {Expected}, Calculated: {Calculated}, Difference: {Difference}",
                    walletAddress, expectedTrxBalance, calculatedTrx, trxDifference);
                missingTransactionCount++;
            }

            if (usdtDifference > 0.000001m)
            {
                _logger.LogWarning("Potential missing USDT transactions for {Address}. Expected: {Expected}, Calculated: {Calculated}, Difference: {Difference}",
                    walletAddress, expectedUsdtBalance, calculatedUsdt, usdtDifference);
                missingTransactionCount++;
            }

            return missingTransactionCount;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to detect missing transactions for {Address}", walletAddress);
            return 0;
        }
    }

    public async Task<string> BackupTransactionDataAsync(string walletAddress, string? backupPath = null)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(walletAddress))
                throw new ArgumentException("Wallet address cannot be null or empty", nameof(walletAddress));

            var transactionData = await ExportTransactionDataAsync(walletAddress);

            if (string.IsNullOrEmpty(backupPath))
            {
                var dataDirectory = await _fileService.EnsureDataDirectoryAsync();
                var sanitizedAddress = SanitizeFileName(walletAddress);
                backupPath = Path.Combine(dataDirectory, $"transactions_backup_{sanitizedAddress}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.json");
            }

            await _fileService.SaveTextFileAsync(backupPath, transactionData);

            _logger.LogInformation("Created transaction backup for {Address}: {BackupPath}",
                walletAddress, backupPath);

            return backupPath;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to backup transaction data for {Address}", walletAddress);
            throw;
        }
    }

    public async Task RestoreTransactionDataAsync(string walletAddress, string backupPath)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(walletAddress))
                throw new ArgumentException("Wallet address cannot be null or empty", nameof(walletAddress));

            if (string.IsNullOrWhiteSpace(backupPath))
                throw new ArgumentException("Backup path cannot be null or empty", nameof(backupPath));

            if (!await _fileService.FileExistsAsync(backupPath))
                throw new FileNotFoundException($"Backup file not found: {backupPath}");

            var backupData = await _fileService.LoadTextFileAsync(backupPath);
            await ImportTransactionDataAsync(backupData);

            _logger.LogInformation("Restored transaction data for {Address} from {BackupPath}",
                walletAddress, backupPath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to restore transaction data for {Address} from {BackupPath}",
                walletAddress, backupPath);
            throw;
        }
    }

    public async Task<int> MergeTransactionDataAsync(string walletAddress, IEnumerable<string> transactionSources)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(walletAddress))
                throw new ArgumentException("Wallet address cannot be null or empty", nameof(walletAddress));

            if (transactionSources == null)
                throw new ArgumentNullException(nameof(transactionSources));

            var mergedCount = 0;
            var allTransactionIds = new HashSet<string>();

            foreach (var source in transactionSources)
            {
                try
                {
                    var transactions = await ProcessImportedTransactionDataAsync(source);
                    foreach (var transaction in transactions)
                    {
                        if (!string.IsNullOrEmpty(transaction.TxId) &&
                            !allTransactionIds.Contains(transaction.TxId) &&
                            await ValidateTransactionAsync(transaction))
                        {
                            await _transactionService.SaveTransactionAsync(transaction);
                            allTransactionIds.Add(transaction.TxId);
                            mergedCount++;
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to merge transaction source for {Address}", walletAddress);
                }
            }

            _logger.LogInformation("Merged {Count} transactions for {Address} from {SourceCount} sources",
                mergedCount, walletAddress, transactionSources.Count());

            return mergedCount;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to merge transaction data for {Address}", walletAddress);
            throw;
        }
    }

    private TronTransaction? ConvertApiDataToTransaction(object txData)
    {
        try
        {
            // Convert dynamic object to JsonElement for safe property access
            var jsonElement = JsonSerializer.SerializeToElement(txData);

            if (!jsonElement.TryGetProperty("txID", out var txIdElement) &&
                !jsonElement.TryGetProperty("hash", out txIdElement))
                return null;

            var amount = GetDecimalProperty(jsonElement, "amount", "value");
            var fee = GetDecimalProperty(jsonElement, "fee", "energy_fee");
            var timestamp = GetDateTimeProperty(jsonElement, "timestamp", "block_timestamp") ?? DateTime.UtcNow;
            var transactionType = DetermineTransactionType(jsonElement);
            var blockNumber = GetLongProperty(jsonElement, "blockNumber", "block");

            var transaction = TronTransactionExtensions.CreateForBalanceTracking(
                txIdElement.GetString() ?? "",
                GetStringProperty(jsonElement, "from", "owner_address") ?? "",
                GetStringProperty(jsonElement, "to", "to_address") ?? "",
                amount,
                fee,
                transactionType,
                timestamp);

            transaction.Status = TransactionStatus.Confirmed;
            if (blockNumber > 0)
                transaction.Memo = $"Block: {blockNumber}";

            return string.IsNullOrEmpty(transaction.TxId) ? null : transaction;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to convert API transaction data");
            return null;
        }
    }

    private static string? GetStringProperty(JsonElement element, params string[] propertyNames)
    {
        foreach (var propertyName in propertyNames)
        {
            if (element.TryGetProperty(propertyName, out var property) && property.ValueKind == JsonValueKind.String)
                return property.GetString();
        }
        return null;
    }

    private static decimal GetDecimalProperty(JsonElement element, params string[] propertyNames)
    {
        foreach (var propertyName in propertyNames)
        {
            if (element.TryGetProperty(propertyName, out var property))
            {
                if (property.ValueKind == JsonValueKind.Number && property.TryGetDecimal(out var decimalValue))
                    return decimalValue;
                if (property.ValueKind == JsonValueKind.String && decimal.TryParse(property.GetString(), out var parsedValue))
                    return parsedValue;
            }
        }
        return 0;
    }

    private static long GetLongProperty(JsonElement element, params string[] propertyNames)
    {
        foreach (var propertyName in propertyNames)
        {
            if (element.TryGetProperty(propertyName, out var property))
            {
                if (property.ValueKind == JsonValueKind.Number && property.TryGetInt64(out var longValue))
                    return longValue;
                if (property.ValueKind == JsonValueKind.String && long.TryParse(property.GetString(), out var parsedValue))
                    return parsedValue;
            }
        }
        return 0;
    }

    private static DateTime? GetDateTimeProperty(JsonElement element, params string[] propertyNames)
    {
        foreach (var propertyName in propertyNames)
        {
            if (element.TryGetProperty(propertyName, out var property))
            {
                if (property.ValueKind == JsonValueKind.String && DateTime.TryParse(property.GetString(), out var dateValue))
                    return dateValue;
                if (property.ValueKind == JsonValueKind.Number && property.TryGetInt64(out var timestamp))
                {
                    // Handle Unix timestamp (milliseconds)
                    if (timestamp > 1000000000000) // Milliseconds
                        return DateTimeOffset.FromUnixTimeMilliseconds(timestamp).DateTime;
                    else // Seconds
                        return DateTimeOffset.FromUnixTimeSeconds(timestamp).DateTime;
                }
            }
        }
        return null;
    }

    private static Core.Models.TransactionType DetermineTransactionType(JsonElement element)
    {
        var contractType = GetStringProperty(element, "contractType", "type", "contract_type");

        return contractType?.ToLowerInvariant() switch
        {
            "transfercontract" => Core.Models.TransactionType.TransferContract,
            "triggersmartcontract" => Core.Models.TransactionType.TriggerSmartContract,
            "transfer" => Core.Models.TransactionType.TransferContract,
            "trc20" => Core.Models.TransactionType.TriggerSmartContract,
            _ => Core.Models.TransactionType.TransferContract
        };
    }

    private static string SanitizeFileName(string fileName)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        return string.Join("_", fileName.Split(invalidChars, StringSplitOptions.RemoveEmptyEntries));
    }

    private void OnTransactionsImported(TransactionsImportedEventArgs args)
    {
        try
        {
            TransactionsImported?.Invoke(this, args);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error firing transactions imported event");
        }
    }

    private void OnTransactionUpdated(TransactionUpdatedEventArgs args)
    {
        try
        {
            TransactionUpdated?.Invoke(this, args);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error firing transaction updated event");
        }
    }

    public async Task<BlockchainDataImportResult> ImportBlockchainDataAsync(SecureDataPackage securePackage, string walletAddress)
    {
        try
        {
            _logger.LogInformation("Importing blockchain data from secure package for wallet {Address}", walletAddress);

            var result = new BlockchainDataImportResult { Success = true };

            // Validate package integrity
            if (!securePackage.ValidateIntegrity())
            {
                return new BlockchainDataImportResult
                {
                    Success = false,
                    Message = "Package integrity validation failed",
                    Errors = new List<string> { "Package checksum validation failed" }
                };
            }

            // Process based on package type
            switch (securePackage.DataType)
            {
                case DataPackageType.TransactionHistory:
                    var transactions = JsonSerializer.Deserialize<List<BlockchainTransaction>>(securePackage.Payload);
                    if (transactions != null)
                    {
                        result = await ImportBlockchainTransactionsAsync(transactions, walletAddress);
                    }
                    break;

                case DataPackageType.Mixed:
                    var dataCollection = JsonSerializer.Deserialize<BlockchainDataCollection>(securePackage.Payload);
                    if (dataCollection != null)
                    {
                        result = await ImportBlockchainDataCollectionAsync(dataCollection, walletAddress);
                    }
                    break;

                case DataPackageType.AccountBalance:
                    var accounts = JsonSerializer.Deserialize<List<BlockchainAccount>>(securePackage.Payload);
                    if (accounts != null)
                    {
                        result = await ImportAccountBalancesAsync(accounts, walletAddress);
                    }
                    break;

                default:
                    return new BlockchainDataImportResult
                    {
                        Success = false,
                        Message = $"Unsupported package type: {securePackage.DataType}"
                    };
            }

            // Add metadata
            result.Metadata["package_id"] = securePackage.PackageId;
            result.Metadata["source_provider"] = securePackage.SourceInfo.Provider;
            result.Metadata["package_timestamp"] = securePackage.Timestamp;

            _logger.LogInformation("Blockchain data import completed. Success: {Success}, Transactions: {TxCount}",
                result.Success, result.ImportedTransactions);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import blockchain data from secure package");
            return new BlockchainDataImportResult
            {
                Success = false,
                Message = $"Import failed: {ex.Message}",
                Errors = new List<string> { ex.Message }
            };
        }
    }

    public async Task<BlockchainDataImportResult> ImportBlockchainDataCollectionAsync(BlockchainDataCollection dataCollection, string walletAddress)
    {
        try
        {
            _logger.LogInformation("Importing blockchain data collection for wallet {Address}", walletAddress);

            var result = new BlockchainDataImportResult { Success = true };

            // Validate data collection
            var validation = dataCollection.Validate();
            result.ValidationResult = validation;

            if (!validation.IsValid)
            {
                result.Warnings.AddRange(validation.Warnings);
                result.Errors.AddRange(validation.Errors);

                if (validation.Errors.Any())
                {
                    result.Success = false;
                    result.Message = "Data collection validation failed";
                    return result;
                }
            }

            // Import transactions
            if (dataCollection.Transactions.Any())
            {
                var txResult = await ImportBlockchainTransactionsAsync(dataCollection.Transactions, walletAddress);
                result.ImportedTransactions = txResult.ImportedTransactions;
                result.SkippedTransactions = txResult.SkippedTransactions;
                result.DuplicateTransactions = txResult.DuplicateTransactions;
                result.Warnings.AddRange(txResult.Warnings);
                result.Errors.AddRange(txResult.Errors);
            }

            // Import account balances
            if (dataCollection.Accounts.Any())
            {
                var balResult = await ImportAccountBalancesAsync(dataCollection.Accounts, walletAddress);
                result.ImportedAccounts = balResult.ImportedAccounts;
                result.UpdatedBalances = balResult.UpdatedBalances;
                result.Warnings.AddRange(balResult.Warnings);
                result.Errors.AddRange(balResult.Errors);
            }

            // Import token balances
            if (dataCollection.TokenBalances.ContainsKey(walletAddress))
            {
                await ImportTokenBalancesAsync(dataCollection.TokenBalances[walletAddress], walletAddress);
            }

            result.Message = $"Imported {result.ImportedTransactions} transactions and {result.ImportedAccounts} accounts";

            _logger.LogInformation("Blockchain data collection import completed: {Message}", result.Message);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import blockchain data collection");
            return new BlockchainDataImportResult
            {
                Success = false,
                Message = $"Import failed: {ex.Message}",
                Errors = new List<string> { ex.Message }
            };
        }
    }

    private async Task<BlockchainDataImportResult> ImportBlockchainTransactionsAsync(List<BlockchainTransaction> blockchainTransactions, string walletAddress)
    {
        var result = new BlockchainDataImportResult { Success = true };
        var importedCount = 0;
        var skippedCount = 0;
        var duplicateCount = 0;

        // Get existing transactions to check for duplicates
        var existingTransactions = await GetTransactionHistoryAsync();
        var existingTxIds = existingTransactions.Select(t => t.TxId).ToHashSet();

        foreach (var blockchainTx in blockchainTransactions)
        {
            try
            {
                // Check if transaction already exists
                if (existingTxIds.Contains(blockchainTx.TxId))
                {
                    duplicateCount++;
                    continue;
                }

                // Convert to TronTransaction
                var tronTx = blockchainTx.ToTronTransaction();

                // Validate transaction is relevant to the wallet
                if (!IsTransactionRelevantToWallet(tronTx, walletAddress))
                {
                    skippedCount++;
                    continue;
                }

                // Add the transaction
                await AddManualTransactionAsync(tronTx);
                importedCount++;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to import transaction {TxId}", blockchainTx.TxId);
                result.Warnings.Add($"Failed to import transaction {blockchainTx.TxId}: {ex.Message}");
                skippedCount++;
            }
        }

        result.ImportedTransactions = importedCount;
        result.SkippedTransactions = skippedCount;
        result.DuplicateTransactions = duplicateCount;
        result.Message = $"Imported {importedCount} transactions, skipped {skippedCount}, found {duplicateCount} duplicates";

        return result;
    }

    private async Task<BlockchainDataImportResult> ImportAccountBalancesAsync(List<BlockchainAccount> accounts, string walletAddress)
    {
        var result = new BlockchainDataImportResult { Success = true };
        var updatedCount = 0;

        foreach (var account in accounts)
        {
            if (string.Equals(account.Address, walletAddress, StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    // Update TRX balance
                    await _balanceService.UpdateTrxBalanceAsync(walletAddress, account.Balance, isManual: true);

                    // Update TRC20 token balances
                    foreach (var tokenBalance in account.Trc20Balances.Values)
                    {
                        if (tokenBalance.Symbol.Equals("USDT", StringComparison.OrdinalIgnoreCase))
                        {
                            await _balanceService.UpdateUsdtBalanceAsync(walletAddress, tokenBalance.GetDecimalBalance(), isManual: true);
                        }
                    }

                    updatedCount++;
                    result.ImportedAccounts++;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to import balance for account {Address}", account.Address);
                    result.Warnings.Add($"Failed to import balance for {account.Address}: {ex.Message}");
                }
            }
        }

        result.UpdatedBalances = updatedCount;
        return result;
    }

    private async Task ImportTokenBalancesAsync(List<TokenBalance> tokenBalances, string walletAddress)
    {
        foreach (var tokenBalance in tokenBalances)
        {
            try
            {
                if (tokenBalance.Symbol.Equals("USDT", StringComparison.OrdinalIgnoreCase))
                {
                    await _balanceService.UpdateUsdtBalanceAsync(walletAddress, tokenBalance.GetDecimalBalance(), isManual: true);
                }
                // Add support for other tokens as needed
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to import token balance for {Symbol}", tokenBalance.Symbol);
            }
        }
    }

    private bool IsTransactionRelevantToWallet(TronTransaction transaction, string walletAddress)
    {
        return string.Equals(transaction.FromAddress, walletAddress, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(transaction.ToAddress, walletAddress, StringComparison.OrdinalIgnoreCase);
    }

    public async Task<DataValidationResult> ValidateImportedDataAsync(string walletAddress)
    {
        try
        {
            _logger.LogInformation("Validating imported data for wallet {Address}", walletAddress);

            var result = new DataValidationResult { IsValid = true };

            // Get current balance and transaction history
            var currentBalance = await _balanceService.GetWalletBalanceAsync(walletAddress);
            var transactions = await GetTransactionHistoryAsync();
            var walletTransactions = transactions.Where(t =>
                string.Equals(t.FromAddress, walletAddress, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(t.ToAddress, walletAddress, StringComparison.OrdinalIgnoreCase))
                .ToList();

            // Calculate balance from transactions
            var (calculatedTrx, calculatedUsdt) = await _balanceService.CalculateBalanceFromTransactionsAsync(walletAddress);

            // Check for discrepancies
            var trxDiscrepancy = Math.Abs(currentBalance.TrxBalance - calculatedTrx);
            var usdtDiscrepancy = Math.Abs(currentBalance.UsdtBalance - calculatedUsdt);

            if (trxDiscrepancy > 0.001m)
            {
                result.IsValid = false;
                result.Errors.Add($"TRX balance discrepancy: Current={currentBalance.TrxBalance}, Calculated={calculatedTrx}");
            }

            if (usdtDiscrepancy > 0.001m)
            {
                result.IsValid = false;
                result.Errors.Add($"USDT balance discrepancy: Current={currentBalance.UsdtBalance}, Calculated={calculatedUsdt}");
            }

            // Check for duplicate transactions
            var duplicates = walletTransactions.GroupBy(t => t.TxId)
                .Where(g => g.Count() > 1)
                .ToList();

            if (duplicates.Any())
            {
                result.Warnings.Add($"Found {duplicates.Count} duplicate transactions");
            }

            // Check transaction timestamps
            var invalidTimestamps = walletTransactions.Where(t => t.Timestamp <= 0).ToList();
            if (invalidTimestamps.Any())
            {
                result.Warnings.Add($"Found {invalidTimestamps.Count} transactions with invalid timestamps");
            }

            _logger.LogInformation("Data validation completed. Valid: {IsValid}, Errors: {ErrorCount}, Warnings: {WarningCount}",
                result.IsValid, result.Errors.Count, result.Warnings.Count);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to validate imported data");
            return new DataValidationResult
            {
                IsValid = false,
                Errors = new List<string> { $"Validation failed: {ex.Message}" }
            };
        }
    }

    public async Task<IEnumerable<TronTransaction>> GetTransactionHistoryAsync()
    {
        try
        {
            return await _transactionService.GetTransactionHistoryAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get transaction history");
            return Enumerable.Empty<TronTransaction>();
        }
    }

    public async Task DeleteTransactionAsync(string transactionId)
    {
        try
        {
            await _transactionService.DeleteTransactionAsync(transactionId);
            _logger.LogInformation("Deleted transaction {TxId}", transactionId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete transaction {TxId}", transactionId);
            throw;
        }
    }

    public async Task<TransactionMergeResult> MergeDuplicateTransactionsAsync(string walletAddress)
    {
        try
        {
            _logger.LogInformation("Merging duplicate transactions for wallet {Address}", walletAddress);

            var result = new TransactionMergeResult { Success = true };
            var transactions = await GetTransactionHistoryAsync();
            var walletTransactions = transactions.Where(t =>
                string.Equals(t.FromAddress, walletAddress, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(t.ToAddress, walletAddress, StringComparison.OrdinalIgnoreCase))
                .ToList();

            // Group by transaction ID to find duplicates
            var duplicateGroups = walletTransactions.GroupBy(t => t.TxId)
                .Where(g => g.Count() > 1)
                .ToList();

            foreach (var group in duplicateGroups)
            {
                var duplicates = group.ToList();
                var bestTransaction = SelectBestTransaction(duplicates);

                // Remove all duplicates except the best one
                foreach (var duplicate in duplicates.Where(t => t != bestTransaction))
                {
                    await DeleteTransactionAsync(duplicate.TxId);
                    result.RemovedDuplicates++;
                }

                result.MergedTransactions++;
                result.MergeNotes.Add($"Merged {duplicates.Count} duplicates for transaction {group.Key}");
            }

            result.Message = $"Merged {result.MergedTransactions} transaction groups, removed {result.RemovedDuplicates} duplicates";

            _logger.LogInformation("Transaction merge completed: {Message}", result.Message);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to merge duplicate transactions");
            return new TransactionMergeResult
            {
                Success = false,
                Message = $"Merge failed: {ex.Message}"
            };
        }
    }

    private TronTransaction SelectBestTransaction(List<TronTransaction> duplicates)
    {
        // Select the transaction with the most complete information
        return duplicates
            .OrderByDescending(t => t.Status == TransactionStatus.Confirmed ? 1 : 0)
            .ThenByDescending(t => !string.IsNullOrEmpty(t.Memo) ? 1 : 0)
            .ThenByDescending(t => t.Timestamp)
            .First();
    }
}
