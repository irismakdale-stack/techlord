using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using TronColdWallet.Core.Models;
using TronColdWallet.Core.Services;
using TronColdWallet.Services;

namespace TronColdWallet.Services;

/// <summary>
/// Implementation of secure data bridge service for air-gap data transfer.
/// Handles secure import/export of blockchain data while maintaining cold wallet security.
/// </summary>
public class SecureDataBridgeService : ISecureDataBridgeService
{
    private readonly ILogger<SecureDataBridgeService> _logger;
    private readonly IFileService _fileService;
    private readonly ISecurityService _securityService;
    private readonly ISecurityValidationService _securityValidationService;
    private readonly ITransactionImportService _transactionImportService;
    private readonly IBalanceService _balanceService;
    private readonly IWalletService _walletService;

    public event EventHandler<DataImportCompletedEventArgs>? DataImportCompleted;
    public event EventHandler<DataValidationFailedEventArgs>? DataValidationFailed;

    public SecureDataBridgeService(
        ILogger<SecureDataBridgeService> logger,
        IFileService fileService,
        ISecurityService securityService,
        ISecurityValidationService securityValidationService,
        ITransactionImportService transactionImportService,
        IBalanceService balanceService,
        IWalletService walletService)
    {
        _logger = logger;
        _fileService = fileService;
        _securityService = securityService;
        _securityValidationService = securityValidationService;
        _transactionImportService = transactionImportService;
        _balanceService = balanceService;
        _walletService = walletService;
    }

    public async Task<DataImportResult> ImportSecureDataPackageAsync(string packagePath, string? password = null)
    {
        try
        {
            _logger.LogInformation("Importing secure data package from {Path}", packagePath);

            // Verify file exists and is accessible
            if (!await _fileService.FileExistsAsync(packagePath))
            {
                return new DataImportResult
                {
                    Success = false,
                    Message = "Package file not found"
                };
            }

            // Load and parse the package
            var packageJson = password != null
                ? System.Text.Encoding.UTF8.GetString(await _fileService.LoadSecureFileAsync(packagePath, password))
                : await _fileService.LoadTextFileAsync(packagePath);

            var package = JsonSerializer.Deserialize<SecureDataPackage>(packageJson);
            if (package == null)
            {
                return new DataImportResult
                {
                    Success = false,
                    Message = "Failed to parse data package"
                };
            }

            // Validate package integrity and security
            var validationResult = await ValidateDataPackageAsync(package);
            if (!validationResult.IsValid)
            {
                DataValidationFailed?.Invoke(this, new DataValidationFailedEventArgs
                {
                    PackagePath = packagePath,
                    ValidationResult = validationResult
                });

                return new DataImportResult
                {
                    Success = false,
                    Message = "Package validation failed",
                    ValidationResult = validationResult,
                    Errors = validationResult.Errors
                };
            }

            // Perform security validation
            var securityValidation = await _securityValidationService.ValidateSecureDataPackageAsync(package);
            if (!securityValidation.IsSecure)
            {
                return new DataImportResult
                {
                    Success = false,
                    Message = "Security validation failed",
                    Errors = securityValidation.SecurityIssues.Select(i => i.Description).ToList(),
                    Warnings = securityValidation.Recommendations.Select(r => r.Description).ToList()
                };
            }

            // Process the package based on its type
            var importResult = await ProcessDataPackageAsync(package);

            if (importResult.Success)
            {
                _logger.LogInformation("Successfully imported data package. Transactions: {TxCount}, Accounts: {AccCount}",
                    importResult.ImportedTransactions, importResult.ImportedAccounts);

                DataImportCompleted?.Invoke(this, new DataImportCompletedEventArgs
                {
                    WalletAddress = package.SourceInfo.Addresses.FirstOrDefault() ?? string.Empty,
                    ImportResult = importResult
                });
            }

            return importResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import secure data package");
            return new DataImportResult
            {
                Success = false,
                Message = $"Import failed: {ex.Message}",
                Errors = new List<string> { ex.Message }
            };
        }
    }

    public async Task<DataExportResult> ExportWalletAddressesAsync(
        IEnumerable<string> walletAddresses, 
        string exportPath, 
        bool includeExtendedPublicKeys = false)
    {
        try
        {
            _logger.LogInformation("Exporting wallet addresses to {Path}", exportPath);

            var walletInfoList = new List<WalletQueryInfo>();

            foreach (var address in walletAddresses)
            {
                var walletInfo = new WalletQueryInfo
                {
                    Address = address,
                    CreatedAt = DateTime.UtcNow
                };

                // Get wallet details if available
                var wallet = await _walletService.GetCurrentWalletAsync();
                if (wallet != null && wallet.Address == address)
                {
                    walletInfo.WalletName = wallet.Name;
                    
                    // HD wallet functionality not implemented yet
                    // if (includeExtendedPublicKeys && wallet.IsHdWallet)
                    // {
                    //     walletInfo.ExtendedPublicKey = wallet.GetExtendedPublicKey();
                    // }
                }

                walletInfoList.Add(walletInfo);
            }

            // Create export package
            var exportData = new
            {
                version = "1.0",
                created_at = DateTime.UtcNow,
                wallet_count = walletInfoList.Count,
                wallets = walletInfoList
            };

            var exportJson = JsonSerializer.Serialize(exportData, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            await _fileService.SaveTextFileAsync(exportPath, exportJson);

            _logger.LogInformation("Successfully exported {Count} wallet addresses", walletInfoList.Count);

            return new DataExportResult
            {
                Success = true,
                Message = "Wallet addresses exported successfully",
                ExportPath = exportPath,
                ExportedAddresses = walletInfoList.Count,
                PackageId = Guid.NewGuid().ToString()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export wallet addresses");
            return new DataExportResult
            {
                Success = false,
                Message = $"Export failed: {ex.Message}"
            };
        }
    }

    public async Task<DataValidationResult> ValidateDataPackageAsync(SecureDataPackage package)
    {
        var result = new DataValidationResult { IsValid = true };

        try
        {
            // Basic package validation
            if (!package.ValidateIntegrity())
            {
                result.IsValid = false;
                result.Errors.Add("Package integrity validation failed");
            }

            // Validate package version
            if (package.Version != "1.0")
            {
                result.Warnings.Add($"Unknown package version: {package.Version}");
            }

            // Validate source information
            if (package.SourceInfo.Addresses.Count == 0)
            {
                result.Errors.Add("No addresses specified in source information");
                result.IsValid = false;
            }

            // Validate payload based on data type
            if (!string.IsNullOrEmpty(package.Payload))
            {
                var payloadValidation = await ValidatePayloadAsync(package.DataType, package.Payload);
                if (!payloadValidation.IsValid)
                {
                    result.IsValid = false;
                    result.Errors.AddRange(payloadValidation.Errors);
                    result.Warnings.AddRange(payloadValidation.Warnings);
                }
            }

            // Security validation
            var securityCheck = await _securityService.CheckSecurityEnvironmentAsync();
            if (!securityCheck.IsSecure)
            {
                result.Warnings.Add("Security environment check failed - proceed with caution");
            }

            // Enhanced security validation
            var environmentSecurity = await _securityValidationService.ValidateSecurityEnvironmentAsync();
            if (!environmentSecurity.IsSecure)
            {
                result.Warnings.AddRange(environmentSecurity.Issues.Select(i => i.Description));
            }

            _logger.LogInformation("Package validation completed. Valid: {IsValid}, Errors: {ErrorCount}, Warnings: {WarningCount}",
                result.IsValid, result.Errors.Count, result.Warnings.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during package validation");
            result.IsValid = false;
            result.Errors.Add($"Validation error: {ex.Message}");
        }

        return result;
    }

    private async Task<DataValidationResult> ValidatePayloadAsync(DataPackageType dataType, string payload)
    {
        var result = new DataValidationResult { IsValid = true };

        try
        {
            switch (dataType)
            {
                case DataPackageType.TransactionHistory:
                    var transactions = JsonSerializer.Deserialize<List<BlockchainTransaction>>(payload);
                    if (transactions == null)
                    {
                        result.IsValid = false;
                        result.Errors.Add("Failed to parse transaction history payload");
                    }
                    break;

                case DataPackageType.AccountBalance:
                    var balances = JsonSerializer.Deserialize<List<BlockchainAccount>>(payload);
                    if (balances == null)
                    {
                        result.IsValid = false;
                        result.Errors.Add("Failed to parse account balance payload");
                    }
                    break;

                case DataPackageType.Mixed:
                    var collection = JsonSerializer.Deserialize<BlockchainDataCollection>(payload);
                    if (collection == null)
                    {
                        result.IsValid = false;
                        result.Errors.Add("Failed to parse mixed data collection payload");
                    }
                    else
                    {
                        var collectionValidation = collection.Validate();
                        if (!collectionValidation.IsValid)
                        {
                            result.IsValid = false;
                            result.Errors.AddRange(collectionValidation.Errors);
                            result.Warnings.AddRange(collectionValidation.Warnings);
                        }
                    }
                    break;
            }
        }
        catch (JsonException ex)
        {
            result.IsValid = false;
            result.Errors.Add($"JSON parsing error: {ex.Message}");
        }

        return result;
    }

    public async Task<DataProcessingResult> ProcessBlockchainDataAsync(BlockchainDataCollection blockchainData, string walletAddress)
    {
        try
        {
            _logger.LogInformation("Processing blockchain data for wallet {Address}", walletAddress);

            var result = new DataProcessingResult { Success = true };

            // Process transactions
            foreach (var blockchainTx in blockchainData.Transactions)
            {
                try
                {
                    var tronTx = blockchainTx.ToTronTransaction();
                    await _transactionImportService.AddManualTransactionAsync(tronTx);
                    result.ProcessedTransactions++;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to process transaction {TxId}", blockchainTx.TxId);
                    result.ProcessingNotes.Add($"Failed to process transaction {blockchainTx.TxId}: {ex.Message}");
                }
            }

            // Process account balances
            foreach (var account in blockchainData.Accounts)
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

                        result.UpdatedBalances++;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to update balance for {Address}", account.Address);
                        result.ProcessingNotes.Add($"Failed to update balance for {account.Address}: {ex.Message}");
                    }
                }
            }

            result.Message = $"Processed {result.ProcessedTransactions} transactions and updated {result.UpdatedBalances} balance records";
            _logger.LogInformation("Blockchain data processing completed: {Message}", result.Message);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process blockchain data");
            return new DataProcessingResult
            {
                Success = false,
                Message = $"Processing failed: {ex.Message}"
            };
        }
    }

    public async Task<DataExportResult> CreateWalletQueryPackageAsync(WalletQueryInfo walletInfo, string exportPath)
    {
        try
        {
            _logger.LogInformation("Creating wallet query package for {Address}", walletInfo.Address);

            var package = SecureDataPackage.Create(
                DataPackageType.AccountInfo,
                JsonSerializer.Serialize(walletInfo),
                new DataSourceInfo
                {
                    Provider = "TronColdWallet",
                    Network = "mainnet",
                    Addresses = new List<string> { walletInfo.Address }
                });

            var packageJson = JsonSerializer.Serialize(package, new JsonSerializerOptions { WriteIndented = true });
            await _fileService.SaveTextFileAsync(exportPath, packageJson);

            return new DataExportResult
            {
                Success = true,
                Message = "Wallet query package created successfully",
                ExportPath = exportPath,
                ExportedAddresses = 1,
                PackageId = package.PackageId
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create wallet query package");
            return new DataExportResult
            {
                Success = false,
                Message = $"Export failed: {ex.Message}"
            };
        }
    }

    public async Task<TransactionImportResult> ImportTransactionHistoryAsync(SecureDataPackage package, string walletAddress)
    {
        try
        {
            _logger.LogInformation("Importing transaction history for wallet {Address}", walletAddress);

            var transactions = JsonSerializer.Deserialize<List<BlockchainTransaction>>(package.Payload);
            if (transactions == null)
            {
                return new TransactionImportResult
                {
                    Success = false,
                    Message = "Failed to parse transaction data"
                };
            }

            var result = new TransactionImportResult { Success = true };
            var importedCount = 0;
            var skippedCount = 0;
            var duplicateCount = 0;

            foreach (var blockchainTx in transactions)
            {
                try
                {
                    var tronTx = blockchainTx.ToTronTransaction();

                    // Check if transaction already exists
                    var existingTxs = await _transactionImportService.GetTransactionHistoryAsync();
                    if (existingTxs.Any(t => t.TxId == tronTx.TxId))
                    {
                        duplicateCount++;
                        continue;
                    }

                    await _transactionImportService.AddManualTransactionAsync(tronTx);
                    importedCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to import transaction {TxId}", blockchainTx.TxId);
                    skippedCount++;
                }
            }

            result.ImportedTransactions = importedCount;
            result.SkippedTransactions = skippedCount;
            result.DuplicateTransactions = duplicateCount;
            result.Message = $"Imported {importedCount} transactions, skipped {skippedCount}, found {duplicateCount} duplicates";

            // Calculate date range
            if (transactions.Any())
            {
                var timestamps = transactions.Select(t => DateTimeOffset.FromUnixTimeMilliseconds(t.BlockTimeStamp).DateTime).ToList();
                result.TransactionDateRange = new DateRange
                {
                    StartDate = timestamps.Min(),
                    EndDate = timestamps.Max()
                };
            }

            _logger.LogInformation("Transaction import completed: {Message}", result.Message);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import transaction history");
            return new TransactionImportResult
            {
                Success = false,
                Message = $"Import failed: {ex.Message}"
            };
        }
    }

    public async Task<BalanceImportResult> ImportAccountBalanceAsync(SecureDataPackage package, string walletAddress)
    {
        try
        {
            _logger.LogInformation("Importing account balance for wallet {Address}", walletAddress);

            var accounts = JsonSerializer.Deserialize<List<BlockchainAccount>>(package.Payload);
            if (accounts == null)
            {
                return new BalanceImportResult
                {
                    Success = false,
                    Message = "Failed to parse account data"
                };
            }

            var account = accounts.FirstOrDefault(a =>
                string.Equals(a.Address, walletAddress, StringComparison.OrdinalIgnoreCase));

            if (account == null)
            {
                return new BalanceImportResult
                {
                    Success = false,
                    Message = "Account not found in imported data"
                };
            }

            var result = new BalanceImportResult
            {
                Success = true,
                TrxBalance = account.Balance,
                BalanceTimestamp = DateTime.UtcNow
            };

            // Update TRX balance
            await _balanceService.UpdateTrxBalanceAsync(walletAddress, account.Balance, isManual: true);

            // Update USDT balance if available
            if (account.Trc20Balances.TryGetValue("USDT", out var usdtBalance))
            {
                result.UsdtBalance = usdtBalance.GetDecimalBalance();
                await _balanceService.UpdateUsdtBalanceAsync(walletAddress, result.UsdtBalance, isManual: true);
            }

            // Update other token balances
            foreach (var tokenBalance in account.Trc20Balances.Values)
            {
                if (!tokenBalance.Symbol.Equals("USDT", StringComparison.OrdinalIgnoreCase))
                {
                    result.TokenBalances[tokenBalance.Symbol] = tokenBalance.GetDecimalBalance();
                }
            }

            result.Message = $"Updated balances: TRX={result.TrxBalance}, USDT={result.UsdtBalance}, Tokens={result.TokenBalances.Count}";
            _logger.LogInformation("Balance import completed: {Message}", result.Message);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import account balance");
            return new BalanceImportResult
            {
                Success = false,
                Message = $"Import failed: {ex.Message}"
            };
        }
    }

    public async Task<DataConsistencyResult> VerifyDataConsistencyAsync(string walletAddress)
    {
        try
        {
            _logger.LogInformation("Verifying data consistency for wallet {Address}", walletAddress);

            var result = new DataConsistencyResult { IsConsistent = true };

            // Get current balance and transaction history
            var currentBalance = await _balanceService.GetWalletBalanceAsync(walletAddress);
            var transactions = await _transactionImportService.GetTransactionHistoryAsync();
            var walletTransactions = transactions.Where(t =>
                string.Equals(t.FromAddress, walletAddress, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(t.ToAddress, walletAddress, StringComparison.OrdinalIgnoreCase))
                .ToList();

            // Calculate balance from transactions
            var (calculatedTrx, calculatedUsdt) = await _balanceService.CalculateBalanceFromTransactionsAsync(walletAddress);

            // Check for discrepancies
            var trxDiscrepancy = Math.Abs(currentBalance.TrxBalance - calculatedTrx);
            var usdtDiscrepancy = Math.Abs(currentBalance.UsdtBalance - calculatedUsdt);

            if (trxDiscrepancy > 0.001m) // Allow for small rounding differences
            {
                result.IsConsistent = false;
                result.Inconsistencies.Add($"TRX balance discrepancy: Current={currentBalance.TrxBalance}, Calculated={calculatedTrx}");
            }

            if (usdtDiscrepancy > 0.001m)
            {
                result.IsConsistent = false;
                result.Inconsistencies.Add($"USDT balance discrepancy: Current={currentBalance.UsdtBalance}, Calculated={calculatedUsdt}");
            }

            // Check for duplicate transactions
            var duplicates = walletTransactions.GroupBy(t => t.TxId)
                .Where(g => g.Count() > 1)
                .ToList();

            if (duplicates.Any())
            {
                result.Inconsistencies.Add($"Found {duplicates.Count} duplicate transactions");
                result.Recommendations.Add("Remove duplicate transactions to improve data consistency");
            }

            // Populate metrics
            result.Metrics = new ConsistencyMetrics
            {
                TotalTransactions = walletTransactions.Count,
                VerifiedTransactions = walletTransactions.Count(t => t.Status == TransactionStatus.Confirmed),
                BalanceDiscrepancy = Math.Max(trxDiscrepancy, usdtDiscrepancy),
                DuplicateTransactions = duplicates.Sum(g => g.Count() - 1)
            };

            if (result.IsConsistent)
            {
                result.Recommendations.Add("Data is consistent. No action required.");
            }
            else
            {
                result.Recommendations.Add("Consider re-importing transaction data to resolve inconsistencies");
            }

            _logger.LogInformation("Data consistency check completed. Consistent: {IsConsistent}, Issues: {IssueCount}",
                result.IsConsistent, result.Inconsistencies.Count);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to verify data consistency");
            return new DataConsistencyResult
            {
                IsConsistent = false,
                Inconsistencies = new List<string> { $"Verification failed: {ex.Message}" }
            };
        }
    }

    public async Task<ImportStatusInfo> GetLastImportStatusAsync(string walletAddress)
    {
        try
        {
            var status = new ImportStatusInfo();

            // Get transaction history to determine last import
            var transactions = await _transactionImportService.GetTransactionHistoryAsync();
            var walletTransactions = transactions.Where(t =>
                string.Equals(t.FromAddress, walletAddress, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(t.ToAddress, walletAddress, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(t => t.Timestamp)
                .ToList();

            if (walletTransactions.Any())
            {
                status.LastImportTime = DateTimeOffset.FromUnixTimeMilliseconds(walletTransactions.First().Timestamp).DateTime;
                status.TotalImportedTransactions = walletTransactions.Count;
            }

            // Check for recent import files (this would need to be tracked separately in a real implementation)
            var dataDirectory = await _fileService.EnsureDataDirectoryAsync();
            var importDirectory = Path.Combine(dataDirectory, "imports");

            if (Directory.Exists(importDirectory))
            {
                var recentFiles = Directory.GetFiles(importDirectory, "*.json")
                    .Where(f => File.GetCreationTime(f) > DateTime.Now.AddDays(-7))
                    .OrderByDescending(f => File.GetCreationTime(f))
                    .Take(5)
                    .Select(Path.GetFileName)
                    .ToList();

                status.RecentImportFiles = recentFiles!;
            }

            return status;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get import status");
            return new ImportStatusInfo();
        }
    }

    public async Task<DataClearResult> ClearImportedDataAsync(string walletAddress, string confirmationCode)
    {
        try
        {
            // Verify confirmation code (in a real implementation, this would be more sophisticated)
            if (confirmationCode != "CLEAR_ALL_DATA")
            {
                return new DataClearResult
                {
                    Success = false,
                    Message = "Invalid confirmation code"
                };
            }

            _logger.LogWarning("Clearing all imported data for wallet {Address}", walletAddress);

            var result = new DataClearResult { Success = true };

            // Clear transaction history
            var transactions = await _transactionImportService.GetTransactionHistoryAsync();
            var walletTransactions = transactions.Where(t =>
                string.Equals(t.FromAddress, walletAddress, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(t.ToAddress, walletAddress, StringComparison.OrdinalIgnoreCase))
                .ToList();

            foreach (var transaction in walletTransactions)
            {
                await _transactionImportService.DeleteTransactionAsync(transaction.TxId);
                result.ClearedTransactions++;
            }

            // Reset balances to zero (or remove balance records)
            await _balanceService.UpdateBalancesAsync(walletAddress, 0, 0, isManual: true);
            result.ClearedBalanceRecords = 1;

            result.Message = $"Cleared {result.ClearedTransactions} transactions and {result.ClearedBalanceRecords} balance records";
            _logger.LogWarning("Data clear completed: {Message}", result.Message);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to clear imported data");
            return new DataClearResult
            {
                Success = false,
                Message = $"Clear operation failed: {ex.Message}"
            };
        }
    }

    private async Task<DataImportResult> ProcessDataPackageAsync(SecureDataPackage package)
    {
        var result = new DataImportResult { Success = true };

        try
        {
            switch (package.DataType)
            {
                case DataPackageType.TransactionHistory:
                    var txResult = await ImportTransactionHistoryAsync(package, package.SourceInfo.Addresses.FirstOrDefault() ?? string.Empty);
                    result.ImportedTransactions = txResult.ImportedTransactions;
                    result.Success = txResult.Success;
                    result.Message = txResult.Message;
                    break;

                case DataPackageType.AccountBalance:
                    var balResult = await ImportAccountBalanceAsync(package, package.SourceInfo.Addresses.FirstOrDefault() ?? string.Empty);
                    result.Success = balResult.Success;
                    result.Message = balResult.Message;
                    result.ImportedAccounts = 1;
                    break;

                case DataPackageType.Mixed:
                    var collection = JsonSerializer.Deserialize<BlockchainDataCollection>(package.Payload);
                    if (collection != null)
                    {
                        var processResult = await ProcessBlockchainDataAsync(collection, package.SourceInfo.Addresses.FirstOrDefault() ?? string.Empty);
                        result.ImportedTransactions = processResult.ProcessedTransactions;
                        result.ImportedAccounts = processResult.UpdatedBalances;
                        result.Success = processResult.Success;
                        result.Message = processResult.Message;
                    }
                    break;

                default:
                    result.Success = false;
                    result.Message = $"Unsupported data type: {package.DataType}";
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing data package");
            result.Success = false;
            result.Message = $"Processing error: {ex.Message}";
            result.Errors.Add(ex.Message);
        }

        return result;
    }
}
