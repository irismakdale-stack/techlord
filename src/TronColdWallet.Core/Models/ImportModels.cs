using System.Text.Json.Serialization;
using Newtonsoft.Json;
using System.Numerics;

namespace TronColdWallet.Core.Models;

/// <summary>
/// Represents imported wallet data from the sync application.
/// </summary>
public class ImportedWalletData
{
    /// <summary>
    /// Wallet address this data belongs to.
    /// </summary>
    [JsonProperty("walletAddress")]
    [JsonPropertyName("walletAddress")]
    public string WalletAddress { get; set; } = string.Empty;

    /// <summary>
    /// When this data was exported from sync application.
    /// </summary>
    [JsonProperty("exportedAt")]
    [JsonPropertyName("exportedAt")]
    public DateTime ExportedAt { get; set; }

    /// <summary>
    /// List of transactions.
    /// </summary>
    [JsonProperty("transactions")]
    [JsonPropertyName("transactions")]
    public List<ImportedTransactionData> Transactions { get; set; } = new();

    /// <summary>
    /// Current wallet balances.
    /// </summary>
    [JsonProperty("balances")]
    [JsonPropertyName("balances")]
    public ImportedWalletBalances Balances { get; set; } = new();

    /// <summary>
    /// Account resources.
    /// </summary>
    [JsonProperty("resources")]
    [JsonPropertyName("resources")]
    public ImportedAccountResources Resources { get; set; } = new();

    /// <summary>
    /// Total number of transactions.
    /// </summary>
    [JsonProperty("totalTransactions")]
    [JsonPropertyName("totalTransactions")]
    public int TotalTransactions => Transactions.Count;

    /// <summary>
    /// Export format version for compatibility.
    /// </summary>
    [JsonProperty("version")]
    [JsonPropertyName("version")]
    public string Version { get; set; } = "1.0";

    /// <summary>
    /// Date range of transactions.
    /// </summary>
    [JsonProperty("dateRange")]
    [JsonPropertyName("dateRange")]
    public ImportedDateRange? DateRange { get; set; }
}

/// <summary>
/// Represents an imported transaction from the sync application.
/// </summary>
public class ImportedTransactionData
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
    public ImportedTransactionType Type { get; set; }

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
    public ImportedTransactionResult Result { get; set; } = ImportedTransactionResult.Success;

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
    public ImportedTransactionDirection Direction { get; set; }

    /// <summary>
    /// Transaction timestamp as DateTime.
    /// </summary>
    [JsonProperty("timestampDateTime")]
    [JsonPropertyName("timestampDateTime")]
    public DateTime TimestampDateTime => DateTimeOffset.FromUnixTimeMilliseconds(Timestamp).DateTime;

    /// <summary>
    /// Converts imported transaction to cold wallet transaction format.
    /// </summary>
    /// <returns>TronTransaction instance</returns>
    public TronTransaction ToTronTransaction()
    {
        var transaction = new TronTransaction
        {
            TxId = TxId,
            FromAddress = FromAddress,
            ToAddress = ToAddress,
            TokenContract = TokenContract,
            Memo = Memo,
            Timestamp = Timestamp,
            Status = Confirmed ? TransactionStatus.Confirmed : TransactionStatus.Pending
        };

        // Convert amount
        if (BigInteger.TryParse(Amount, out var amount))
        {
            transaction.Amount = amount;
        }

        // Convert transaction type
        transaction.Type = Type switch
        {
            ImportedTransactionType.TransferContract => TransactionType.TransferContract,
            ImportedTransactionType.TriggerSmartContract => TransactionType.TriggerSmartContract,
            ImportedTransactionType.AccountCreateContract => TransactionType.AccountCreateContract,
            ImportedTransactionType.FreezeBalanceContract => TransactionType.FreezeBalanceContract,
            ImportedTransactionType.UnfreezeBalanceContract => TransactionType.UnfreezeBalanceContract,
            _ => TransactionType.Unknown
        };

        return transaction;
    }
}

/// <summary>
/// Represents imported wallet balances.
/// </summary>
public class ImportedWalletBalances
{
    /// <summary>
    /// TRX balance in SUN (1 TRX = 1,000,000 SUN).
    /// </summary>
    [JsonProperty("trxBalance")]
    [JsonPropertyName("trxBalance")]
    public long TrxBalance { get; set; }

    /// <summary>
    /// TRC20 token balances.
    /// </summary>
    [JsonProperty("tokenBalances")]
    [JsonPropertyName("tokenBalances")]
    public List<ImportedTokenBalance> TokenBalances { get; set; } = new();

    /// <summary>
    /// Last time balances were updated.
    /// </summary>
    [JsonProperty("lastUpdated")]
    [JsonPropertyName("lastUpdated")]
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Represents an imported TRC20 token balance.
/// </summary>
public class ImportedTokenBalance
{
    /// <summary>
    /// Token contract address.
    /// </summary>
    [JsonProperty("contractAddress")]
    [JsonPropertyName("contractAddress")]
    public string ContractAddress { get; set; } = string.Empty;

    /// <summary>
    /// Token symbol (e.g., "USDT").
    /// </summary>
    [JsonProperty("symbol")]
    [JsonPropertyName("symbol")]
    public string Symbol { get; set; } = string.Empty;

    /// <summary>
    /// Token name (e.g., "Tether USD").
    /// </summary>
    [JsonProperty("name")]
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Token decimals.
    /// </summary>
    [JsonProperty("decimals")]
    [JsonPropertyName("decimals")]
    public int Decimals { get; set; }

    /// <summary>
    /// Raw balance (in smallest unit).
    /// </summary>
    [JsonProperty("balance")]
    [JsonPropertyName("balance")]
    public string Balance { get; set; } = "0";
}

/// <summary>
/// Represents imported account resources.
/// </summary>
public class ImportedAccountResources
{
    /// <summary>
    /// Available energy.
    /// </summary>
    [JsonProperty("energy")]
    [JsonPropertyName("energy")]
    public long Energy { get; set; }

    /// <summary>
    /// Total energy limit.
    /// </summary>
    [JsonProperty("energyLimit")]
    [JsonPropertyName("energyLimit")]
    public long EnergyLimit { get; set; }

    /// <summary>
    /// Available bandwidth.
    /// </summary>
    [JsonProperty("bandwidth")]
    [JsonPropertyName("bandwidth")]
    public long Bandwidth { get; set; }

    /// <summary>
    /// Total bandwidth limit.
    /// </summary>
    [JsonProperty("bandwidthLimit")]
    [JsonPropertyName("bandwidthLimit")]
    public long BandwidthLimit { get; set; }

    /// <summary>
    /// Last time resources were updated.
    /// </summary>
    [JsonProperty("lastUpdated")]
    [JsonPropertyName("lastUpdated")]
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Represents an imported date range.
/// </summary>
public class ImportedDateRange
{
    [JsonProperty("start")]
    [JsonPropertyName("start")]
    public DateTime Start { get; set; }

    [JsonProperty("end")]
    [JsonPropertyName("end")]
    public DateTime End { get; set; }
}

/// <summary>
/// Imported transaction types.
/// </summary>
public enum ImportedTransactionType
{
    Unknown = -1,
    TransferContract = 1,
    TriggerSmartContract = 31,
    AccountCreateContract = 0,
    FreezeBalanceContract = 11,
    UnfreezeBalanceContract = 12
}

/// <summary>
/// Imported transaction result status.
/// </summary>
public enum ImportedTransactionResult
{
    Success,
    Failed,
    Pending
}

/// <summary>
/// Imported transaction direction relative to wallet.
/// </summary>
public enum ImportedTransactionDirection
{
    Incoming,
    Outgoing,
    Self
}
