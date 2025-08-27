#nullable enable
using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using TronColdWallet.Core.Models;

namespace TronColdWallet.Models;

/// <summary>
/// Represents wallet balance data for offline storage.
/// </summary>
public class WalletBalance
{
    /// <summary>
    /// Wallet address.
    /// </summary>
    [JsonPropertyName("walletAddress")]
    public string WalletAddress { get; set; } = "";

    /// <summary>
    /// TRX balance in TRX units.
    /// </summary>
    [JsonPropertyName("trxBalance")]
    public decimal TrxBalance { get; set; }

    /// <summary>
    /// USDT balance in USDT units.
    /// </summary>
    [JsonPropertyName("usdtBalance")]
    public decimal UsdtBalance { get; set; }

    /// <summary>
    /// Last time the balance was updated.
    /// </summary>
    [JsonPropertyName("lastUpdated")]
    public DateTime LastUpdated { get; set; }

    /// <summary>
    /// Optional notes about the balance.
    /// </summary>
    [JsonPropertyName("notes")]
    public string? Notes { get; set; }

    /// <summary>
    /// Version of the balance data format.
    /// </summary>
    [JsonPropertyName("version")]
    public string Version { get; set; } = "1.0";

    /// <summary>
    /// Indicates if this balance was manually set or calculated.
    /// </summary>
    [JsonPropertyName("isManual")]
    public bool IsManual { get; set; }

    /// <summary>
    /// Block number when balance was last verified.
    /// </summary>
    [JsonPropertyName("lastVerifiedBlock")]
    public long? LastVerifiedBlock { get; set; }
}

/// <summary>
/// Data structure for importing/exporting balance data.
/// </summary>
public class BalanceImportData
{
    /// <summary>
    /// Timestamp when the data was exported.
    /// </summary>
    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; set; }

    /// <summary>
    /// List of balance entries.
    /// </summary>
    [JsonPropertyName("balances")]
    public List<BalanceEntry> Balances { get; set; } = new();

    /// <summary>
    /// Version of the export format.
    /// </summary>
    [JsonPropertyName("version")]
    public string Version { get; set; } = "1.0";

    /// <summary>
    /// Source of the balance data (e.g., "TronScan", "Manual", "Calculated").
    /// </summary>
    [JsonPropertyName("source")]
    public string Source { get; set; } = "Unknown";

    /// <summary>
    /// Block number when data was exported.
    /// </summary>
    [JsonPropertyName("blockNumber")]
    public long? BlockNumber { get; set; }
}

/// <summary>
/// Individual balance entry for import/export.
/// </summary>
public class BalanceEntry
{
    /// <summary>
    /// Wallet address.
    /// </summary>
    [JsonPropertyName("address")]
    public string Address { get; set; } = "";

    /// <summary>
    /// TRX balance.
    /// </summary>
    [JsonPropertyName("trxBalance")]
    public decimal TrxBalance { get; set; }

    /// <summary>
    /// USDT balance.
    /// </summary>
    [JsonPropertyName("usdtBalance")]
    public decimal UsdtBalance { get; set; }

    /// <summary>
    /// Timestamp of this balance entry.
    /// </summary>
    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; set; }
}

/// <summary>
/// Data structure for exporting transaction data.
/// </summary>
public class TransactionExportData
{
    /// <summary>
    /// Wallet address these transactions belong to.
    /// </summary>
    [JsonPropertyName("walletAddress")]
    public string WalletAddress { get; set; } = "";

    /// <summary>
    /// Timestamp when the data was exported.
    /// </summary>
    [JsonPropertyName("exportTimestamp")]
    public DateTime ExportTimestamp { get; set; }

    /// <summary>
    /// List of transactions.
    /// </summary>
    [JsonPropertyName("transactions")]
    public List<TronTransaction> Transactions { get; set; } = new();

    /// <summary>
    /// Version of the export format.
    /// </summary>
    [JsonPropertyName("version")]
    public string Version { get; set; } = "1.0";

    /// <summary>
    /// Total number of transactions.
    /// </summary>
    [JsonPropertyName("totalCount")]
    public int TotalCount { get; set; }

    /// <summary>
    /// Date range of transactions.
    /// </summary>
    [JsonPropertyName("dateRange")]
    public DateRange? DateRange { get; set; }
}

/// <summary>
/// Date range for transaction exports.
/// </summary>
public class DateRange
{
    /// <summary>
    /// Start date.
    /// </summary>
    [JsonPropertyName("start")]
    public DateTime Start { get; set; }

    /// <summary>
    /// End date.
    /// </summary>
    [JsonPropertyName("end")]
    public DateTime End { get; set; }
}

/// <summary>
/// Generic blockchain API response format.
/// </summary>
public class BlockchainApiResponse
{
    /// <summary>
    /// Success status.
    /// </summary>
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    /// <summary>
    /// Response data.
    /// </summary>
    [JsonPropertyName("data")]
    public List<object>? Data { get; set; }

    /// <summary>
    /// Error message if any.
    /// </summary>
    [JsonPropertyName("error")]
    public string? Error { get; set; }

    /// <summary>
    /// Total count of items.
    /// </summary>
    [JsonPropertyName("total")]
    public int Total { get; set; }

    /// <summary>
    /// Current page number.
    /// </summary>
    [JsonPropertyName("page")]
    public int Page { get; set; }

    /// <summary>
    /// Items per page.
    /// </summary>
    [JsonPropertyName("pageSize")]
    public int PageSize { get; set; }
}
