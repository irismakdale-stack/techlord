using Newtonsoft.Json;

namespace TronTransactionBroadcaster.Models
{
    /// <summary>
    /// Represents the structure of the exported transaction JSON file from the cold wallet
    /// </summary>
    public class TransactionFile
    {
        [JsonProperty("transaction")]
        public ColdWalletTransaction? Transaction { get; set; }

        [JsonProperty("broadcastData")]
        public string? BroadcastData { get; set; }

        [JsonProperty("exportedAt")]
        public DateTime ExportedAt { get; set; }

        [JsonProperty("filename")]
        public string? Filename { get; set; }

        [JsonProperty("version")]
        public string? Version { get; set; }
    }

    /// <summary>
    /// Represents the transaction data structure from the cold wallet
    /// </summary>
    public class ColdWalletTransaction
    {
        [JsonProperty("txId")]
        public string? TxId { get; set; }

        [JsonProperty("fromAddress")]
        public string? FromAddress { get; set; }

        [JsonProperty("toAddress")]
        public string? ToAddress { get; set; }

        [JsonProperty("amount")]
        public AmountInfo? Amount { get; set; }

        [JsonProperty("tokenContract")]
        public string? TokenContract { get; set; }

        [JsonProperty("type")]
        public int Type { get; set; }

        [JsonProperty("feeLimit")]
        public long FeeLimit { get; set; }

        [JsonProperty("gasLimit")]
        public long GasLimit { get; set; }

        [JsonProperty("expiration")]
        public long Expiration { get; set; }

        [JsonProperty("refBlockHash")]
        public string? RefBlockHash { get; set; }

        [JsonProperty("refBlockNum")]
        public int RefBlockNum { get; set; }

        [JsonProperty("timestamp")]
        public long Timestamp { get; set; }

        [JsonProperty("rawData")]
        public string? RawData { get; set; }

        [JsonProperty("signature")]
        public string? Signature { get; set; }

        [JsonProperty("isSigned")]
        public bool IsSigned { get; set; }

        [JsonProperty("memo")]
        public string? Memo { get; set; }

        [JsonProperty("status")]
        public int Status { get; set; }
    }

    /// <summary>
    /// Represents amount information with additional properties
    /// </summary>
    public class AmountInfo
    {
        [JsonProperty("isPowerOfTwo")]
        public bool IsPowerOfTwo { get; set; }

        [JsonProperty("isZero")]
        public bool IsZero { get; set; }

        [JsonProperty("isOne")]
        public bool IsOne { get; set; }

        [JsonProperty("isEven")]
        public bool IsEven { get; set; }

        [JsonProperty("sign")]
        public int Sign { get; set; }

        [JsonProperty("value")]
        public object? Value { get; set; }
    }

    // Legacy models for backward compatibility with other transaction formats
    /// <summary>
    /// Legacy transaction data structure for backward compatibility
    /// </summary>
    public class TransactionData
    {
        [JsonProperty("raw_data")]
        public RawData? RawData { get; set; }

        [JsonProperty("signature")]
        public string[]? Signature { get; set; }

        [JsonProperty("txID")]
        public string? TxID { get; set; }

        [JsonProperty("raw_data_hex")]
        public string? RawDataHex { get; set; }
    }

    /// <summary>
    /// Legacy raw transaction data for backward compatibility
    /// </summary>
    public class RawData
    {
        [JsonProperty("contract")]
        public Contract[]? Contract { get; set; }

        [JsonProperty("ref_block_bytes")]
        public string? RefBlockBytes { get; set; }

        [JsonProperty("ref_block_hash")]
        public string? RefBlockHash { get; set; }

        [JsonProperty("expiration")]
        public long Expiration { get; set; }

        [JsonProperty("timestamp")]
        public long Timestamp { get; set; }

        [JsonProperty("fee_limit")]
        public long? FeeLimit { get; set; }
    }

    /// <summary>
    /// Legacy contract structure for backward compatibility
    /// </summary>
    public class Contract
    {
        [JsonProperty("parameter")]
        public Parameter? Parameter { get; set; }

        [JsonProperty("type")]
        public string? Type { get; set; }
    }

    /// <summary>
    /// Legacy contract parameters for backward compatibility
    /// </summary>
    public class Parameter
    {
        [JsonProperty("value")]
        public object? Value { get; set; }

        [JsonProperty("type_url")]
        public string? TypeUrl { get; set; }
    }
}
