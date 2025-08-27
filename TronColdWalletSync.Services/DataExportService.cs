using System.Text;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using TronColdWalletSync.Core.Models;

namespace TronColdWalletSync.Services;

/// <summary>
/// Service for exporting wallet data in cold wallet compatible format.
/// </summary>
public class DataExportService
{
    private readonly ILogger<DataExportService> _logger;

    public DataExportService(ILogger<DataExportService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Exports wallet transaction history to JSON format compatible with cold wallet.
    /// </summary>
    public Task<string> ExportToJsonAsync(WalletTransactionHistory data, bool prettyPrint = true)
    {
        try
        {
            _logger.LogInformation("Exporting data for wallet {Address} with {TransactionCount} transactions",
                data.WalletAddress, data.TotalTransactions);

            // Validate data before export
            ValidateExportData(data);

            var settings = new JsonSerializerSettings
            {
                Formatting = prettyPrint ? Formatting.Indented : Formatting.None,
                DateFormatHandling = DateFormatHandling.IsoDateFormat,
                DateTimeZoneHandling = DateTimeZoneHandling.Utc,
                NullValueHandling = NullValueHandling.Ignore
            };

            var json = JsonConvert.SerializeObject(data, settings);

            _logger.LogInformation("Successfully exported {DataSize} bytes for wallet {Address}",
                Encoding.UTF8.GetByteCount(json), data.WalletAddress);

            return Task.FromResult(json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export data for wallet {Address}", data.WalletAddress);
            throw;
        }
    }

    /// <summary>
    /// Exports wallet data to a file.
    /// </summary>
    public async Task ExportToFileAsync(WalletTransactionHistory data, string filePath, bool prettyPrint = true)
    {
        try
        {
            var json = await ExportToJsonAsync(data, prettyPrint);
            await File.WriteAllTextAsync(filePath, json, Encoding.UTF8);
            
            _logger.LogInformation("Exported wallet data to file: {FilePath}", filePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export data to file {FilePath}", filePath);
            throw;
        }
    }

    /// <summary>
    /// Exports multiple wallets to a combined JSON file.
    /// </summary>
    public async Task ExportMultipleWalletsAsync(
        List<WalletTransactionHistory> walletData, 
        string filePath, 
        bool prettyPrint = true)
    {
        try
        {
            _logger.LogInformation("Exporting {WalletCount} wallets to combined file", walletData.Count);

            var combinedData = new
            {
                ExportedAt = DateTime.UtcNow,
                Version = "1.0",
                WalletCount = walletData.Count,
                TotalTransactions = walletData.Sum(w => w.TotalTransactions),
                Wallets = walletData
            };

            var settings = new JsonSerializerSettings
            {
                Formatting = prettyPrint ? Formatting.Indented : Formatting.None,
                DateFormatHandling = DateFormatHandling.IsoDateFormat,
                DateTimeZoneHandling = DateTimeZoneHandling.Utc,
                NullValueHandling = NullValueHandling.Ignore
            };

            var json = JsonConvert.SerializeObject(combinedData, settings);
            await File.WriteAllTextAsync(filePath, json, Encoding.UTF8);
            
            _logger.LogInformation("Exported {WalletCount} wallets to file: {FilePath}", walletData.Count, filePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export multiple wallets to file {FilePath}", filePath);
            throw;
        }
    }

    /// <summary>
    /// Creates a summary report of wallet data.
    /// </summary>
    public string CreateSummaryReport(WalletTransactionHistory data)
    {
        var report = new StringBuilder();
        
        report.AppendLine("=== TRON Wallet Sync Report ===");
        report.AppendLine($"Wallet Address: {data.WalletAddress}");
        report.AppendLine($"Export Date: {data.ExportedAt:yyyy-MM-dd HH:mm:ss} UTC");
        report.AppendLine($"Data Version: {data.Version}");
        report.AppendLine();

        // Balance summary
        report.AppendLine("=== Current Balances ===");
        report.AppendLine($"TRX Balance: {data.Balances.TrxBalanceFormatted:N6} TRX");
        
        if (data.Balances.TokenBalances.Any())
        {
            report.AppendLine("Token Balances:");
            foreach (var token in data.Balances.TokenBalances.OrderByDescending(t => t.BalanceFormatted))
            {
                report.AppendLine($"  {token.Symbol}: {token.BalanceFormatted:N6}");
            }
        }
        report.AppendLine();

        // Resources summary
        report.AppendLine("=== Account Resources ===");
        report.AppendLine($"Energy: {data.Resources.Energy:N0} / {data.Resources.EnergyLimit:N0}");
        report.AppendLine($"Bandwidth: {data.Resources.Bandwidth:N0} / {data.Resources.BandwidthLimit:N0}");
        report.AppendLine();

        // Transaction summary
        report.AppendLine("=== Transaction Summary ===");
        report.AppendLine($"Total Transactions: {data.TotalTransactions:N0}");
        
        if (data.DateRange != null)
        {
            report.AppendLine($"Date Range: {data.DateRange.Start:yyyy-MM-dd} to {data.DateRange.End:yyyy-MM-dd}");
        }

        var trxTransactions = data.Transactions.Where(t => t.Type == TransactionType.TransferContract).ToList();
        var tokenTransactions = data.Transactions.Where(t => t.Type == TransactionType.TriggerSmartContract).ToList();
        
        report.AppendLine($"TRX Transactions: {trxTransactions.Count:N0}");
        report.AppendLine($"Token Transactions: {tokenTransactions.Count:N0}");
        
        var incoming = data.Transactions.Count(t => t.Direction == TransactionDirection.Incoming);
        var outgoing = data.Transactions.Count(t => t.Direction == TransactionDirection.Outgoing);
        var self = data.Transactions.Count(t => t.Direction == TransactionDirection.Self);
        
        report.AppendLine($"Incoming: {incoming:N0}, Outgoing: {outgoing:N0}, Self: {self:N0}");
        report.AppendLine();

        // Recent transactions
        if (data.Transactions.Any())
        {
            report.AppendLine("=== Recent Transactions (Last 5) ===");
            var recent = data.Transactions.Take(5);
            
            foreach (var tx in recent)
            {
                var direction = tx.Direction switch
                {
                    TransactionDirection.Incoming => "←",
                    TransactionDirection.Outgoing => "→",
                    TransactionDirection.Self => "↔",
                    _ => "?"
                };
                
                var amount = tx.Type == TransactionType.TriggerSmartContract 
                    ? $"{tx.AmountFormatted:N6} {tx.TokenSymbol ?? "TOKEN"}"
                    : $"{tx.AmountFormatted:N6} TRX";
                
                report.AppendLine($"{tx.TimestampDateTime:yyyy-MM-dd HH:mm} {direction} {amount} ({tx.TxId[..8]}...)");
            }
        }

        return report.ToString();
    }

    /// <summary>
    /// Validates export data integrity.
    /// </summary>
    private void ValidateExportData(WalletTransactionHistory data)
    {
        if (string.IsNullOrEmpty(data.WalletAddress))
            throw new InvalidOperationException("Wallet address is required");

        if (data.ExportedAt == default)
            throw new InvalidOperationException("Export timestamp is required");

        if (string.IsNullOrEmpty(data.Version))
            throw new InvalidOperationException("Version is required");

        // Validate transactions
        foreach (var transaction in data.Transactions)
        {
            if (string.IsNullOrEmpty(transaction.TxId))
                throw new InvalidOperationException($"Transaction ID is required");

            if (transaction.Timestamp <= 0)
                throw new InvalidOperationException($"Invalid timestamp for transaction {transaction.TxId}");

            if (string.IsNullOrEmpty(transaction.FromAddress) || string.IsNullOrEmpty(transaction.ToAddress))
                throw new InvalidOperationException($"From/To addresses are required for transaction {transaction.TxId}");
        }

        _logger.LogDebug("Export data validation passed for wallet {Address}", data.WalletAddress);
    }

    /// <summary>
    /// Gets suggested filename for export.
    /// </summary>
    public string GetSuggestedFileName(string walletAddress, DateTime? exportDate = null)
    {
        var date = exportDate ?? DateTime.UtcNow;
        var shortAddress = walletAddress.Length > 10 ? walletAddress[..10] : walletAddress;
        return $"tron_wallet_{shortAddress}_{date:yyyyMMdd_HHmmss}.json";
    }

    /// <summary>
    /// Imports wallet data from JSON (for validation/testing).
    /// </summary>
    public Task<WalletTransactionHistory> ImportFromJsonAsync(string json)
    {
        try
        {
            var data = JsonConvert.DeserializeObject<WalletTransactionHistory>(json);
            if (data == null)
                throw new InvalidOperationException("Failed to deserialize wallet data");

            ValidateExportData(data);

            _logger.LogInformation("Successfully imported data for wallet {Address} with {TransactionCount} transactions",
                data.WalletAddress, data.TotalTransactions);

            return Task.FromResult(data);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import wallet data from JSON");
            throw;
        }
    }

    /// <summary>
    /// Imports wallet data from file.
    /// </summary>
    public async Task<WalletTransactionHistory> ImportFromFileAsync(string filePath)
    {
        try
        {
            var json = await File.ReadAllTextAsync(filePath, Encoding.UTF8);
            return await ImportFromJsonAsync(json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import wallet data from file {FilePath}", filePath);
            throw;
        }
    }
}
