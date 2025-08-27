using System.Text.Json;
using Newtonsoft.Json;
using TronColdWallet.Core.Models;
using Microsoft.Extensions.Logging;

namespace TronColdWallet.Core.Services;

/// <summary>
/// Service for importing wallet data from sync application exports.
/// </summary>
public class WalletImportService
{
    private readonly ILogger<WalletImportService> _logger;

    public WalletImportService(ILogger<WalletImportService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Event raised when import progress changes.
    /// </summary>
    public event EventHandler<ImportProgressEventArgs>? ImportProgressChanged;

    /// <summary>
    /// Imports wallet data from a JSON file.
    /// </summary>
    /// <param name="filePath">Path to the JSON export file</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Import result with wallet data</returns>
    public async Task<ImportResult> ImportFromFileAsync(string filePath, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Starting import from file: {FilePath}", filePath);
            OnImportProgressChanged(new ImportProgressEventArgs("Reading file...", 0));

            if (!File.Exists(filePath))
            {
                return ImportResult.Failure("File not found.");
            }

            // Read file content
            var jsonContent = await File.ReadAllTextAsync(filePath, cancellationToken);
            if (string.IsNullOrWhiteSpace(jsonContent))
            {
                return ImportResult.Failure("File is empty or contains no data.");
            }

            OnImportProgressChanged(new ImportProgressEventArgs("Parsing JSON data...", 20));

            // Try to parse as single wallet export first
            var singleWalletResult = await TryParseSingleWalletAsync(jsonContent, cancellationToken);
            if (singleWalletResult.IsSuccess)
            {
                return singleWalletResult;
            }

            // Try to parse as multi-wallet export
            var multiWalletResult = await TryParseMultiWalletAsync(jsonContent, cancellationToken);
            if (multiWalletResult.IsSuccess)
            {
                return multiWalletResult;
            }

            return ImportResult.Failure("Unable to parse JSON data. Invalid format.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error importing from file: {FilePath}", filePath);
            return ImportResult.Failure($"Import failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Imports wallet data from JSON string.
    /// </summary>
    /// <param name="jsonContent">JSON content</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Import result with wallet data</returns>
    public async Task<ImportResult> ImportFromJsonAsync(string jsonContent, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Starting import from JSON content");
            OnImportProgressChanged(new ImportProgressEventArgs("Parsing JSON data...", 0));

            if (string.IsNullOrWhiteSpace(jsonContent))
            {
                return ImportResult.Failure("JSON content is empty.");
            }

            // Try to parse as single wallet export first
            var singleWalletResult = await TryParseSingleWalletAsync(jsonContent, cancellationToken);
            if (singleWalletResult.IsSuccess)
            {
                return singleWalletResult;
            }

            // Try to parse as multi-wallet export
            var multiWalletResult = await TryParseMultiWalletAsync(jsonContent, cancellationToken);
            if (multiWalletResult.IsSuccess)
            {
                return multiWalletResult;
            }

            return ImportResult.Failure("Unable to parse JSON data. Invalid format.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error importing from JSON content");
            return ImportResult.Failure($"Import failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Validates imported wallet data.
    /// </summary>
    /// <param name="walletData">Wallet data to validate</param>
    /// <returns>Validation result</returns>
    public ValidationResult ValidateImportedData(ImportedWalletData walletData)
    {
        var errors = new List<string>();

        // Validate wallet address
        if (string.IsNullOrWhiteSpace(walletData.WalletAddress))
        {
            errors.Add("Wallet address is required.");
        }
        else if (!IsValidTronAddress(walletData.WalletAddress))
        {
            errors.Add("Invalid TRON address format.");
        }

        // Validate version compatibility
        if (string.IsNullOrWhiteSpace(walletData.Version))
        {
            errors.Add("Export version is missing.");
        }
        else if (!IsCompatibleVersion(walletData.Version))
        {
            errors.Add($"Unsupported export version: {walletData.Version}");
        }

        // Validate transactions
        for (int i = 0; i < walletData.Transactions.Count; i++)
        {
            var transaction = walletData.Transactions[i];
            var txErrors = ValidateTransaction(transaction, i);
            errors.AddRange(txErrors);
        }

        // Validate balances
        if (walletData.Balances.TrxBalance < 0)
        {
            errors.Add("TRX balance cannot be negative.");
        }

        foreach (var tokenBalance in walletData.Balances.TokenBalances)
        {
            if (string.IsNullOrWhiteSpace(tokenBalance.ContractAddress))
            {
                errors.Add("Token contract address is required.");
            }
            if (string.IsNullOrWhiteSpace(tokenBalance.Symbol))
            {
                errors.Add("Token symbol is required.");
            }
            if (tokenBalance.Decimals < 0 || tokenBalance.Decimals > 18)
            {
                errors.Add($"Invalid token decimals: {tokenBalance.Decimals}");
            }
        }

        return new ValidationResult(errors.Count == 0, errors);
    }

    private async Task<ImportResult> TryParseSingleWalletAsync(string jsonContent, CancellationToken cancellationToken)
    {
        try
        {
            OnImportProgressChanged(new ImportProgressEventArgs("Parsing single wallet data...", 30));

            var walletData = JsonConvert.DeserializeObject<ImportedWalletData>(jsonContent);
            if (walletData == null)
            {
                return ImportResult.Failure("Failed to parse wallet data.");
            }

            OnImportProgressChanged(new ImportProgressEventArgs("Validating data...", 60));

            var validation = ValidateImportedData(walletData);
            if (!validation.IsValid)
            {
                return ImportResult.Failure($"Validation failed: {string.Join(", ", validation.Errors)}");
            }

            OnImportProgressChanged(new ImportProgressEventArgs("Import completed successfully", 100));

            return ImportResult.Success(new List<ImportedWalletData> { walletData });
        }
        catch (Newtonsoft.Json.JsonException ex)
        {
            _logger.LogDebug("Failed to parse as single wallet: {Error}", ex.Message);
            return ImportResult.Failure("Not a single wallet export format.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing single wallet data");
            return ImportResult.Failure($"Error parsing single wallet: {ex.Message}");
        }
    }

    private async Task<ImportResult> TryParseMultiWalletAsync(string jsonContent, CancellationToken cancellationToken)
    {
        try
        {
            OnImportProgressChanged(new ImportProgressEventArgs("Parsing multi-wallet data...", 30));

            var multiWalletData = JsonConvert.DeserializeObject<List<ImportedWalletData>>(jsonContent);
            if (multiWalletData == null || multiWalletData.Count == 0)
            {
                return ImportResult.Failure("No wallet data found in multi-wallet export.");
            }

            OnImportProgressChanged(new ImportProgressEventArgs("Validating wallets...", 50));

            var allErrors = new List<string>();
            for (int i = 0; i < multiWalletData.Count; i++)
            {
                var validation = ValidateImportedData(multiWalletData[i]);
                if (!validation.IsValid)
                {
                    allErrors.AddRange(validation.Errors.Select(e => $"Wallet {i + 1}: {e}"));
                }

                var progress = 50 + (i + 1) * 40 / multiWalletData.Count;
                OnImportProgressChanged(new ImportProgressEventArgs($"Validating wallet {i + 1} of {multiWalletData.Count}...", progress));
            }

            if (allErrors.Count > 0)
            {
                return ImportResult.Failure($"Validation failed: {string.Join(", ", allErrors)}");
            }

            OnImportProgressChanged(new ImportProgressEventArgs("Import completed successfully", 100));

            return ImportResult.Success(multiWalletData);
        }
        catch (Newtonsoft.Json.JsonException ex)
        {
            _logger.LogDebug("Failed to parse as multi-wallet: {Error}", ex.Message);
            return ImportResult.Failure("Not a multi-wallet export format.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing multi-wallet data");
            return ImportResult.Failure($"Error parsing multi-wallet: {ex.Message}");
        }
    }

    private List<string> ValidateTransaction(ImportedTransactionData transaction, int index)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(transaction.TxId))
        {
            errors.Add($"Transaction {index + 1}: Transaction ID is required.");
        }

        if (string.IsNullOrWhiteSpace(transaction.FromAddress))
        {
            errors.Add($"Transaction {index + 1}: From address is required.");
        }

        if (string.IsNullOrWhiteSpace(transaction.ToAddress))
        {
            errors.Add($"Transaction {index + 1}: To address is required.");
        }

        if (string.IsNullOrWhiteSpace(transaction.Amount))
        {
            errors.Add($"Transaction {index + 1}: Amount is required.");
        }

        if (transaction.Timestamp <= 0)
        {
            errors.Add($"Transaction {index + 1}: Invalid timestamp.");
        }

        return errors;
    }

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

    private bool IsCompatibleVersion(string version)
    {
        // Support version 1.0 and future compatible versions
        return version == "1.0";
    }

    private void OnImportProgressChanged(ImportProgressEventArgs args)
    {
        ImportProgressChanged?.Invoke(this, args);
    }
}

/// <summary>
/// Import result containing success status and data.
/// </summary>
public class ImportResult
{
    public bool IsSuccess { get; private set; }
    public string? ErrorMessage { get; private set; }
    public List<ImportedWalletData> WalletData { get; private set; } = new();

    private ImportResult(bool isSuccess, string? errorMessage, List<ImportedWalletData>? walletData = null)
    {
        IsSuccess = isSuccess;
        ErrorMessage = errorMessage;
        WalletData = walletData ?? new List<ImportedWalletData>();
    }

    public static ImportResult Success(List<ImportedWalletData> walletData)
    {
        return new ImportResult(true, null, walletData);
    }

    public static ImportResult Failure(string errorMessage)
    {
        return new ImportResult(false, errorMessage);
    }
}

/// <summary>
/// Validation result for imported data.
/// </summary>
public class ValidationResult
{
    public bool IsValid { get; }
    public List<string> Errors { get; }

    public ValidationResult(bool isValid, List<string> errors)
    {
        IsValid = isValid;
        Errors = errors;
    }
}

/// <summary>
/// Service for integrating imported data with existing wallet data.
/// </summary>
public class WalletDataIntegrationService
{
    private readonly ILogger<WalletDataIntegrationService> _logger;

    public WalletDataIntegrationService(ILogger<WalletDataIntegrationService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Integrates imported wallet data with existing wallet.
    /// </summary>
    /// <param name="wallet">Existing wallet</param>
    /// <param name="importedData">Imported data</param>
    /// <returns>Integration result</returns>
    public async Task<IntegrationResult> IntegrateDataAsync(Wallet wallet, ImportedWalletData importedData)
    {
        try
        {
            _logger.LogInformation("Integrating imported data for wallet: {Address}", wallet.Address);

            // Validate addresses match
            if (!string.Equals(wallet.Address, importedData.WalletAddress, StringComparison.OrdinalIgnoreCase))
            {
                return IntegrationResult.Failure($"Address mismatch: wallet {wallet.Address} vs imported {importedData.WalletAddress}");
            }

            var result = new IntegrationResult();

            // Convert and add transactions
            foreach (var importedTx in importedData.Transactions)
            {
                try
                {
                    var transaction = importedTx.ToTronTransaction();
                    result.ImportedTransactions.Add(transaction);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to convert transaction {TxId}", importedTx.TxId);
                    result.FailedTransactions.Add(importedTx.TxId);
                }
            }

            // Store balance information
            result.TrxBalance = importedData.Balances.TrxBalance;
            result.TokenBalances = importedData.Balances.TokenBalances.ToDictionary(
                tb => tb.ContractAddress,
                tb => new TokenBalanceInfo
                {
                    Symbol = tb.Symbol,
                    Name = tb.Name,
                    Decimals = tb.Decimals,
                    Balance = tb.Balance
                });

            // Store resource information
            result.Resources = new ResourceInfo
            {
                Energy = importedData.Resources.Energy,
                EnergyLimit = importedData.Resources.EnergyLimit,
                Bandwidth = importedData.Resources.Bandwidth,
                BandwidthLimit = importedData.Resources.BandwidthLimit,
                LastUpdated = importedData.Resources.LastUpdated
            };

            result.IsSuccess = true;
            result.ImportedAt = DateTime.UtcNow;

            _logger.LogInformation("Successfully integrated {TransactionCount} transactions for wallet {Address}",
                result.ImportedTransactions.Count, wallet.Address);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error integrating data for wallet: {Address}", wallet.Address);
            return IntegrationResult.Failure($"Integration failed: {ex.Message}");
        }
    }
}

/// <summary>
/// Result of data integration operation.
/// </summary>
public class IntegrationResult
{
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
    public List<TronTransaction> ImportedTransactions { get; set; } = new();
    public List<string> FailedTransactions { get; set; } = new();
    public long TrxBalance { get; set; }
    public Dictionary<string, TokenBalanceInfo> TokenBalances { get; set; } = new();
    public ResourceInfo? Resources { get; set; }
    public DateTime ImportedAt { get; set; }

    public static IntegrationResult Failure(string errorMessage)
    {
        return new IntegrationResult { IsSuccess = false, ErrorMessage = errorMessage };
    }
}

/// <summary>
/// Token balance information.
/// </summary>
public class TokenBalanceInfo
{
    public string Symbol { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Decimals { get; set; }
    public string Balance { get; set; } = "0";
}

/// <summary>
/// Resource information.
/// </summary>
public class ResourceInfo
{
    public long Energy { get; set; }
    public long EnergyLimit { get; set; }
    public long Bandwidth { get; set; }
    public long BandwidthLimit { get; set; }
    public DateTime LastUpdated { get; set; }
}

/// <summary>
/// Event arguments for import progress updates.
/// </summary>
public class ImportProgressEventArgs : EventArgs
{
    public string Message { get; }
    public int ProgressPercentage { get; }

    public ImportProgressEventArgs(string message, int progressPercentage)
    {
        Message = message;
        ProgressPercentage = Math.Max(0, Math.Min(100, progressPercentage));
    }
}
