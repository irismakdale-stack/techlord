using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using TronColdWallet.Core.Models;

namespace TronColdWallet.Core.Services;

/// <summary>
/// Service for comprehensive validation of imported wallet data.
/// </summary>
public class ImportValidationService
{
    private readonly ILogger<ImportValidationService> _logger;
    private static readonly Regex TronAddressRegex = new(@"^T[A-Za-z0-9]{33}$", RegexOptions.Compiled);
    private static readonly Regex HexAddressRegex = new(@"^41[a-fA-F0-9]{40}$", RegexOptions.Compiled);
    private static readonly Regex TxIdRegex = new(@"^[a-fA-F0-9]{64}$", RegexOptions.Compiled);

    public ImportValidationService(ILogger<ImportValidationService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Performs comprehensive validation of imported wallet data.
    /// </summary>
    /// <param name="importedData">Data to validate</param>
    /// <returns>Detailed validation result</returns>
    public async Task<DetailedValidationResult> ValidateImportedDataAsync(ImportedWalletData importedData)
    {
        var result = new DetailedValidationResult();
        
        try
        {
            _logger.LogInformation("Starting comprehensive validation for wallet: {Address}", importedData.WalletAddress);

            // Basic structure validation
            await ValidateBasicStructure(importedData, result);

            // Address validation
            await ValidateAddresses(importedData, result);

            // Transaction validation
            await ValidateTransactions(importedData, result);

            // Balance validation
            await ValidateBalances(importedData, result);

            // Resource validation
            await ValidateResources(importedData, result);

            // Data consistency validation
            await ValidateDataConsistency(importedData, result);

            // Security validation
            await ValidateSecurityAspects(importedData, result);

            result.IsValid = result.Errors.Count == 0 && result.CriticalErrors.Count == 0;
            
            _logger.LogInformation("Validation completed for wallet: {Address}. Valid: {IsValid}, Errors: {ErrorCount}, Warnings: {WarningCount}",
                importedData.WalletAddress, result.IsValid, result.Errors.Count + result.CriticalErrors.Count, result.Warnings.Count);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during validation of imported data");
            result.CriticalErrors.Add($"Validation failed with exception: {ex.Message}");
            result.IsValid = false;
            return result;
        }
    }

    /// <summary>
    /// Validates JSON format and structure.
    /// </summary>
    /// <param name="jsonContent">JSON content to validate</param>
    /// <returns>JSON validation result</returns>
    public JsonValidationResult ValidateJsonFormat(string jsonContent)
    {
        var result = new JsonValidationResult();

        try
        {
            if (string.IsNullOrWhiteSpace(jsonContent))
            {
                result.Errors.Add("JSON content is empty or null");
                return result;
            }

            // Try to parse as JSON
            using var document = JsonDocument.Parse(jsonContent);
            var root = document.RootElement;

            // Check if it's a single wallet or multi-wallet format
            if (root.ValueKind == JsonValueKind.Array)
            {
                result.Format = JsonFormat.MultiWallet;
                result.WalletCount = root.GetArrayLength();
                
                // Validate each wallet in the array
                for (int i = 0; i < result.WalletCount; i++)
                {
                    var walletElement = root[i];
                    ValidateWalletJsonStructure(walletElement, result, $"Wallet {i + 1}");
                }
            }
            else if (root.ValueKind == JsonValueKind.Object)
            {
                // Check if it has wallet properties
                if (root.TryGetProperty("walletAddress", out _) || root.TryGetProperty("address", out _))
                {
                    result.Format = JsonFormat.SingleWallet;
                    result.WalletCount = 1;
                    ValidateWalletJsonStructure(root, result, "Wallet");
                }
                else
                {
                    result.Errors.Add("JSON object does not appear to be a valid wallet export format");
                }
            }
            else
            {
                result.Errors.Add("JSON root element must be an object or array");
            }

            result.IsValid = result.Errors.Count == 0;
        }
        catch (JsonException ex)
        {
            result.Errors.Add($"Invalid JSON format: {ex.Message}");
        }
        catch (Exception ex)
        {
            result.Errors.Add($"JSON validation error: {ex.Message}");
        }

        return result;
    }

    /// <summary>
    /// Validates file integrity and security.
    /// </summary>
    /// <param name="filePath">Path to file</param>
    /// <returns>File validation result</returns>
    public async Task<FileValidationResult> ValidateFileAsync(string filePath)
    {
        var result = new FileValidationResult();

        try
        {
            if (!File.Exists(filePath))
            {
                result.Errors.Add("File does not exist");
                return result;
            }

            var fileInfo = new FileInfo(filePath);
            result.FilePath = filePath;
            result.FileSize = fileInfo.Length;
            result.LastModified = fileInfo.LastWriteTime;

            // Check file size (reasonable limits)
            if (fileInfo.Length == 0)
            {
                result.Errors.Add("File is empty");
            }
            else if (fileInfo.Length > 100 * 1024 * 1024) // 100MB limit
            {
                result.Warnings.Add("File is very large (>100MB), import may take a long time");
            }

            // Check file extension
            if (!string.Equals(fileInfo.Extension, ".json", StringComparison.OrdinalIgnoreCase))
            {
                result.Warnings.Add("File does not have .json extension");
            }

            // Check if file is readable
            try
            {
                using var stream = File.OpenRead(filePath);
                var buffer = new byte[1024];
                await stream.ReadAsync(buffer, 0, buffer.Length);
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Cannot read file: {ex.Message}");
            }

            // Basic content validation
            try
            {
                var content = await File.ReadAllTextAsync(filePath);
                if (string.IsNullOrWhiteSpace(content))
                {
                    result.Errors.Add("File content is empty");
                }
                else
                {
                    // Quick JSON format check
                    var jsonResult = ValidateJsonFormat(content);
                    result.Errors.AddRange(jsonResult.Errors);
                    result.Warnings.AddRange(jsonResult.Warnings);
                    result.JsonFormat = jsonResult.Format;
                    result.WalletCount = jsonResult.WalletCount;
                }
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Error reading file content: {ex.Message}");
            }

            result.IsValid = result.Errors.Count == 0;
        }
        catch (Exception ex)
        {
            result.Errors.Add($"File validation error: {ex.Message}");
        }

        return result;
    }

    private async Task ValidateBasicStructure(ImportedWalletData data, DetailedValidationResult result)
    {
        if (string.IsNullOrWhiteSpace(data.WalletAddress))
        {
            result.CriticalErrors.Add("Wallet address is required");
        }

        if (string.IsNullOrWhiteSpace(data.Version))
        {
            result.Warnings.Add("Export version is missing");
        }
        else if (data.Version != "1.0")
        {
            result.Warnings.Add($"Unknown export version: {data.Version}");
        }

        if (data.ExportedAt == default)
        {
            result.Warnings.Add("Export timestamp is missing or invalid");
        }
        else if (data.ExportedAt > DateTime.UtcNow.AddDays(1))
        {
            result.Warnings.Add("Export timestamp is in the future");
        }
    }

    private async Task ValidateAddresses(ImportedWalletData data, DetailedValidationResult result)
    {
        // Validate main wallet address
        if (!IsValidTronAddress(data.WalletAddress))
        {
            result.CriticalErrors.Add($"Invalid wallet address format: {data.WalletAddress}");
        }

        // Validate transaction addresses
        foreach (var tx in data.Transactions)
        {
            if (!IsValidTronAddress(tx.FromAddress))
            {
                result.Errors.Add($"Invalid from address in transaction {tx.TxId}: {tx.FromAddress}");
            }

            if (!IsValidTronAddress(tx.ToAddress))
            {
                result.Errors.Add($"Invalid to address in transaction {tx.TxId}: {tx.ToAddress}");
            }

            if (!string.IsNullOrEmpty(tx.TokenContract) && !IsValidTronAddress(tx.TokenContract))
            {
                result.Errors.Add($"Invalid token contract address in transaction {tx.TxId}: {tx.TokenContract}");
            }
        }

        // Validate token contract addresses
        foreach (var token in data.Balances.TokenBalances)
        {
            if (!IsValidTronAddress(token.ContractAddress))
            {
                result.Errors.Add($"Invalid token contract address: {token.ContractAddress}");
            }
        }
    }

    private async Task ValidateTransactions(ImportedWalletData data, DetailedValidationResult result)
    {
        var txIds = new HashSet<string>();

        foreach (var tx in data.Transactions)
        {
            // Validate transaction ID
            if (string.IsNullOrWhiteSpace(tx.TxId))
            {
                result.Errors.Add("Transaction ID is required");
                continue;
            }

            if (!TxIdRegex.IsMatch(tx.TxId))
            {
                result.Errors.Add($"Invalid transaction ID format: {tx.TxId}");
            }

            // Check for duplicate transaction IDs
            if (!txIds.Add(tx.TxId))
            {
                result.Errors.Add($"Duplicate transaction ID: {tx.TxId}");
            }

            // Validate amounts
            if (string.IsNullOrWhiteSpace(tx.Amount) || !decimal.TryParse(tx.Amount, out var amount) || amount < 0)
            {
                result.Errors.Add($"Invalid amount in transaction {tx.TxId}: {tx.Amount}");
            }

            // Validate timestamps
            if (tx.Timestamp <= 0)
            {
                result.Errors.Add($"Invalid timestamp in transaction {tx.TxId}: {tx.Timestamp}");
            }

            // Validate transaction type specific fields
            if (tx.Type == ImportedTransactionType.TriggerSmartContract)
            {
                if (string.IsNullOrWhiteSpace(tx.TokenContract))
                {
                    result.Warnings.Add($"TRC20 transaction {tx.TxId} missing token contract address");
                }

                if (string.IsNullOrWhiteSpace(tx.TokenSymbol))
                {
                    result.Warnings.Add($"TRC20 transaction {tx.TxId} missing token symbol");
                }
            }
        }

        // Check transaction ordering
        var sortedTxs = data.Transactions.OrderBy(t => t.Timestamp).ToList();
        for (int i = 1; i < sortedTxs.Count; i++)
        {
            if (sortedTxs[i].Timestamp < sortedTxs[i - 1].Timestamp)
            {
                result.Warnings.Add("Transactions are not in chronological order");
                break;
            }
        }
    }

    private async Task ValidateBalances(ImportedWalletData data, DetailedValidationResult result)
    {
        // Validate TRX balance
        if (data.Balances.TrxBalance < 0)
        {
            result.Errors.Add($"TRX balance cannot be negative: {data.Balances.TrxBalance}");
        }

        // Validate token balances
        var contractAddresses = new HashSet<string>();
        foreach (var token in data.Balances.TokenBalances)
        {
            if (!contractAddresses.Add(token.ContractAddress))
            {
                result.Errors.Add($"Duplicate token contract address: {token.ContractAddress}");
            }

            if (string.IsNullOrWhiteSpace(token.Symbol))
            {
                result.Warnings.Add($"Token {token.ContractAddress} missing symbol");
            }

            if (token.Decimals < 0 || token.Decimals > 18)
            {
                result.Errors.Add($"Invalid token decimals for {token.Symbol}: {token.Decimals}");
            }

            if (!decimal.TryParse(token.Balance, out var balance) || balance < 0)
            {
                result.Errors.Add($"Invalid token balance for {token.Symbol}: {token.Balance}");
            }
        }
    }

    private async Task ValidateResources(ImportedWalletData data, DetailedValidationResult result)
    {
        if (data.Resources.Energy < 0)
        {
            result.Warnings.Add($"Energy cannot be negative: {data.Resources.Energy}");
        }

        if (data.Resources.EnergyLimit < 0)
        {
            result.Warnings.Add($"Energy limit cannot be negative: {data.Resources.EnergyLimit}");
        }

        if (data.Resources.Bandwidth < 0)
        {
            result.Warnings.Add($"Bandwidth cannot be negative: {data.Resources.Bandwidth}");
        }

        if (data.Resources.BandwidthLimit < 0)
        {
            result.Warnings.Add($"Bandwidth limit cannot be negative: {data.Resources.BandwidthLimit}");
        }

        if (data.Resources.Energy > data.Resources.EnergyLimit)
        {
            result.Warnings.Add("Available energy exceeds energy limit");
        }

        if (data.Resources.Bandwidth > data.Resources.BandwidthLimit)
        {
            result.Warnings.Add("Available bandwidth exceeds bandwidth limit");
        }
    }

    private async Task ValidateDataConsistency(ImportedWalletData data, DetailedValidationResult result)
    {
        // Check if wallet address appears in transactions
        var walletInTransactions = data.Transactions.Any(t => 
            string.Equals(t.FromAddress, data.WalletAddress, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(t.ToAddress, data.WalletAddress, StringComparison.OrdinalIgnoreCase));

        if (!walletInTransactions && data.Transactions.Count > 0)
        {
            result.Warnings.Add("Wallet address does not appear in any transactions");
        }

        // Check token balance consistency with transactions
        var tokensInTransactions = data.Transactions
            .Where(t => !string.IsNullOrEmpty(t.TokenContract))
            .Select(t => t.TokenContract!)
            .Distinct()
            .ToHashSet();

        var tokensInBalances = data.Balances.TokenBalances
            .Select(t => t.ContractAddress)
            .ToHashSet();

        foreach (var tokenInTx in tokensInTransactions)
        {
            if (!tokensInBalances.Contains(tokenInTx))
            {
                result.Warnings.Add($"Token {tokenInTx} appears in transactions but not in balances");
            }
        }
    }

    private async Task ValidateSecurityAspects(ImportedWalletData data, DetailedValidationResult result)
    {
        // Check for suspicious patterns
        var largeTransactions = data.Transactions
            .Where(t => decimal.TryParse(t.Amount, out var amount) && amount > 1_000_000_000_000) // Very large amounts
            .ToList();

        if (largeTransactions.Count > 0)
        {
            result.Warnings.Add($"Found {largeTransactions.Count} transactions with very large amounts");
        }

        // Check for recent transactions (potential ongoing activity)
        var recentTransactions = data.Transactions
            .Where(t => DateTimeOffset.FromUnixTimeMilliseconds(t.Timestamp) > DateTimeOffset.UtcNow.AddDays(-1))
            .ToList();

        if (recentTransactions.Count > 0)
        {
            result.Warnings.Add($"Found {recentTransactions.Count} transactions from the last 24 hours");
        }
    }

    private void ValidateWalletJsonStructure(JsonElement walletElement, JsonValidationResult result, string context)
    {
        var requiredProperties = new[] { "walletAddress", "transactions", "balances" };
        
        foreach (var prop in requiredProperties)
        {
            if (!walletElement.TryGetProperty(prop, out _))
            {
                result.Errors.Add($"{context}: Missing required property '{prop}'");
            }
        }

        if (walletElement.TryGetProperty("transactions", out var txElement) && txElement.ValueKind == JsonValueKind.Array)
        {
            result.TransactionCount += txElement.GetArrayLength();
        }
    }

    private bool IsValidTronAddress(string address)
    {
        if (string.IsNullOrWhiteSpace(address))
            return false;

        return TronAddressRegex.IsMatch(address) || HexAddressRegex.IsMatch(address);
    }
}

/// <summary>
/// Detailed validation result with categorized issues.
/// </summary>
public class DetailedValidationResult
{
    public bool IsValid { get; set; }
    public List<string> CriticalErrors { get; set; } = new();
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public DateTime ValidatedAt { get; set; } = DateTime.UtcNow;
    public TimeSpan ValidationDuration { get; set; }
}

/// <summary>
/// JSON format validation result.
/// </summary>
public class JsonValidationResult
{
    public bool IsValid { get; set; }
    public JsonFormat Format { get; set; }
    public int WalletCount { get; set; }
    public int TransactionCount { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
}

/// <summary>
/// File validation result.
/// </summary>
public class FileValidationResult
{
    public bool IsValid { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public DateTime LastModified { get; set; }
    public JsonFormat JsonFormat { get; set; }
    public int WalletCount { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
}

/// <summary>
/// JSON format types.
/// </summary>
public enum JsonFormat
{
    Unknown,
    SingleWallet,
    MultiWallet
}
