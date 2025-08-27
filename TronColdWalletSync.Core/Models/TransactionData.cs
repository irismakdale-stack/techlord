using System.Text.Json.Serialization;
using Newtonsoft.Json;

namespace TronColdWalletSync.Core.Models;

/// <summary>
/// Represents a TRON transaction compatible with cold wallet import format.
/// </summary>
public class TransactionData
{
    /// <summary>
    /// Transaction hash.
    /// </summary>
    [JsonProperty("txId")]
    [JsonPropertyName("txId")]
    public string TxId { get; set; } = string.Empty;

    /// <summary>
    /// Block number containing this transaction.
    /// </summary>
    [JsonProperty("blockNumber")]
    [JsonPropertyName("blockNumber")]
    public long BlockNumber { get; set; }

    /// <summary>
    /// Transaction timestamp (Unix milliseconds).
    /// </summary>
    [JsonProperty("timestamp")]
    [JsonPropertyName("timestamp")]
    public long Timestamp { get; set; }

    /// <summary>
    /// Sender address.
    /// </summary>
    [JsonProperty("fromAddress")]
    [JsonPropertyName("fromAddress")]
    public string FromAddress { get; set; } = string.Empty;

    /// <summary>
    /// Recipient address.
    /// </summary>
    [JsonProperty("toAddress")]
    [JsonPropertyName("toAddress")]
    public string ToAddress { get; set; } = string.Empty;

    /// <summary>
    /// Transaction amount (in smallest unit).
    /// </summary>
    [JsonProperty("amount")]
    [JsonPropertyName("amount")]
    public string Amount { get; set; } = "0";

    /// <summary>
    /// Transaction type.
    /// </summary>
    [JsonProperty("type")]
    [JsonPropertyName("type")]
    public TransactionType Type { get; set; }

    /// <summary>
    /// Transaction fee (in SUN).
    /// </summary>
    [JsonProperty("fee")]
    [JsonPropertyName("fee")]
    public long Fee { get; set; }

    /// <summary>
    /// Energy used for this transaction.
    /// </summary>
    [JsonProperty("energyUsed")]
    [JsonPropertyName("energyUsed")]
    public long EnergyUsed { get; set; }

    /// <summary>
    /// Bandwidth used for this transaction.
    /// </summary>
    [JsonProperty("bandwidthUsed")]
    [JsonPropertyName("bandwidthUsed")]
    public long BandwidthUsed { get; set; }

    /// <summary>
    /// Transaction confirmation status.
    /// </summary>
    [JsonProperty("confirmed")]
    [JsonPropertyName("confirmed")]
    public bool Confirmed { get; set; }

    /// <summary>
    /// Number of confirmations.
    /// </summary>
    [JsonProperty("confirmations")]
    [JsonPropertyName("confirmations")]
    public int Confirmations { get; set; }

    /// <summary>
    /// Transaction result (success/failed).
    /// </summary>
    [JsonProperty("result")]
    [JsonPropertyName("result")]
    public TransactionResult Result { get; set; } = TransactionResult.Success;

    /// <summary>
    /// Token contract address (for TRC20 transactions).
    /// </summary>
    [JsonProperty("tokenContract")]
    [JsonPropertyName("tokenContract")]
    public string? TokenContract { get; set; }

    /// <summary>
    /// Token symbol (for TRC20 transactions).
    /// </summary>
    [JsonProperty("tokenSymbol")]
    [JsonPropertyName("tokenSymbol")]
    public string? TokenSymbol { get; set; }

    /// <summary>
    /// Token decimals (for TRC20 transactions).
    /// </summary>
    [JsonProperty("tokenDecimals")]
    [JsonPropertyName("tokenDecimals")]
    public int? TokenDecimals { get; set; }

    /// <summary>
    /// Transaction memo/note.
    /// </summary>
    [JsonProperty("memo")]
    [JsonPropertyName("memo")]
    public string? Memo { get; set; }

    /// <summary>
    /// Direction relative to the wallet (incoming/outgoing).
    /// </summary>
    [JsonProperty("direction")]
    [JsonPropertyName("direction")]
    public TransactionDirection Direction { get; set; }

    /// <summary>
    /// Formatted amount for display.
    /// </summary>
    [JsonProperty("amountFormatted")]
    [JsonPropertyName("amountFormatted")]
    public decimal AmountFormatted
    {
        get
        {
            if (decimal.TryParse(Amount, out var amount))
            {
                var decimals = Type == TransactionType.TriggerSmartContract ? (TokenDecimals ?? 6) : 6;
                return amount / (decimal)Math.Pow(10, decimals);
            }
            return 0;
        }
    }

    /// <summary>
    /// Transaction timestamp as DateTime.
    /// </summary>
    [JsonProperty("timestampDateTime")]
    [JsonPropertyName("timestampDateTime")]
    public DateTime TimestampDateTime => DateTimeOffset.FromUnixTimeMilliseconds(Timestamp).DateTime;
}

/// <summary>
/// Transaction types supported by the cold wallet.
/// </summary>
public enum TransactionType
{
    Unknown = -1,
    TransferContract = 1,
    TriggerSmartContract = 31,
    AccountCreateContract = 0,
    FreezeBalanceContract = 11,
    UnfreezeBalanceContract = 12
}

/// <summary>
/// Transaction result status.
/// </summary>
public enum TransactionResult
{
    Success,
    Failed,
    Pending
}

/// <summary>
/// Transaction direction relative to wallet.
/// </summary>
public enum TransactionDirection
{
    Incoming,
    Outgoing,
    Self
}

/// <summary>
/// Container for wallet transaction history export.
/// </summary>
public class WalletTransactionHistory
{
    /// <summary>
    /// Wallet address this history belongs to.
    /// </summary>
    [JsonProperty("walletAddress")]
    [JsonPropertyName("walletAddress")]
    public string WalletAddress { get; set; } = string.Empty;

    /// <summary>
    /// When this data was exported.
    /// </summary>
    [JsonProperty("exportedAt")]
    [JsonPropertyName("exportedAt")]
    public DateTime ExportedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// List of transactions.
    /// </summary>
    [JsonProperty("transactions")]
    [JsonPropertyName("transactions")]
    public List<TransactionData> Transactions { get; set; } = new();

    /// <summary>
    /// Current wallet balances.
    /// </summary>
    [JsonProperty("balances")]
    [JsonPropertyName("balances")]
    public WalletBalances Balances { get; set; } = new();

    /// <summary>
    /// Account resources.
    /// </summary>
    [JsonProperty("resources")]
    [JsonPropertyName("resources")]
    public AccountResources Resources { get; set; } = new();

    /// <summary>
    /// Total number of transactions.
    /// </summary>
    [JsonProperty("totalTransactions")]
    [JsonPropertyName("totalTransactions")]
    public int TotalTransactions => Transactions.Count;

    /// <summary>
    /// Date range of transactions.
    /// </summary>
    [JsonProperty("dateRange")]
    [JsonPropertyName("dateRange")]
    public DateRange? DateRange { get; set; }

    /// <summary>
    /// Export format version for compatibility.
    /// </summary>
    [JsonProperty("version")]
    [JsonPropertyName("version")]
    public string Version { get; set; } = "1.0";
}

/// <summary>
/// Represents a date range.
/// </summary>
public class DateRange
{
    [JsonProperty("start")]
    [JsonPropertyName("start")]
    public DateTime Start { get; set; }

    [JsonProperty("end")]
    [JsonPropertyName("end")]
    public DateTime End { get; set; }
}
