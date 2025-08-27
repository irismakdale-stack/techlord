using System.Numerics;
using System.Linq;
using Newtonsoft.Json;

namespace TronColdWallet.Core.Models;

/// <summary>
/// Represents a TRON transaction with support for TRC20 token transfers.
/// </summary>
public class TronTransaction
{
    /// <summary>
    /// Transaction hash (after signing and broadcasting).
    /// </summary>
    public string? TxId { get; set; }

    /// <summary>
    /// Sender's TRON address.
    /// </summary>
    public string FromAddress { get; set; } = string.Empty;

    /// <summary>
    /// Recipient's TRON address.
    /// </summary>
    public string ToAddress { get; set; } = string.Empty;

    /// <summary>
    /// Amount to transfer (in smallest unit - for USDT, this is in micro-USDT, 6 decimals).
    /// </summary>
    [Newtonsoft.Json.JsonConverter(typeof(BigIntegerNewtonsoftJsonConverter))]
    public BigInteger Amount { get; set; }

    /// <summary>
    /// Token contract address (for TRC20 tokens like USDT).
    /// </summary>
    public string? TokenContract { get; set; }

    /// <summary>
    /// Transaction type.
    /// </summary>
    public TransactionType Type { get; set; }

    /// <summary>
    /// Fee limit for the transaction (in SUN, 1 TRX = 1,000,000 SUN).
    /// </summary>
    public long FeeLimit { get; set; }

    /// <summary>
    /// Gas limit for smart contract execution.
    /// </summary>
    public long GasLimit { get; set; }

    /// <summary>
    /// Transaction expiration timestamp.
    /// </summary>
    public long Expiration { get; set; }

    /// <summary>
    /// Reference block hash for transaction validation.
    /// </summary>
    public string RefBlockHash { get; set; } = string.Empty;

    /// <summary>
    /// Reference block number for transaction validation.
    /// </summary>
    public long RefBlockNum { get; set; }

    /// <summary>
    /// Transaction timestamp.
    /// </summary>
    public long Timestamp { get; set; }

    /// <summary>
    /// Raw transaction data (before signing).
    /// </summary>
    public byte[]? RawData { get; set; }

    /// <summary>
    /// Transaction signature.
    /// </summary>
    public byte[]? Signature { get; set; }

    /// <summary>
    /// Indicates if the transaction has been signed.
    /// </summary>
    public bool IsSigned => Signature != null && Signature.Length > 0;

    /// <summary>
    /// Transaction memo/note.
    /// </summary>
    public string? Memo { get; set; }

    /// <summary>
    /// Current status of the transaction.
    /// </summary>
    public TransactionStatus Status { get; set; } = TransactionStatus.Pending;

    /// <summary>
    /// Creates a new TRC20 USDT transfer transaction.
    /// </summary>
    /// <param name="fromAddress">Sender address</param>
    /// <param name="toAddress">Recipient address</param>
    /// <param name="amount">Amount in micro-USDT (6 decimals)</param>
    /// <param name="usdtContract">USDT contract address</param>
    /// <param name="feeLimit">Fee limit in SUN</param>
    /// <returns>New transaction instance</returns>
    public static TronTransaction CreateUsdtTransfer(
        string fromAddress,
        string toAddress,
        BigInteger amount,
        string usdtContract,
        long feeLimit = 100_000_000) // 100 TRX default fee limit
    {
        return new TronTransaction
        {
            TxId = GenerateTransactionId(),
            FromAddress = fromAddress,
            ToAddress = toAddress,
            Amount = amount,
            TokenContract = usdtContract,
            Type = TransactionType.TriggerSmartContract,
            FeeLimit = feeLimit,
            GasLimit = 100_000,
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            Expiration = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeMilliseconds(),
            Status = TransactionStatus.Pending
        };
    }

    /// <summary>
    /// Creates a new TRX transfer transaction.
    /// </summary>
    /// <param name="fromAddress">Sender address</param>
    /// <param name="toAddress">Recipient address</param>
    /// <param name="amount">Amount in SUN (1 TRX = 1,000,000 SUN)</param>
    /// <returns>New transaction instance</returns>
    public static TronTransaction CreateTrxTransfer(
        string fromAddress,
        string toAddress,
        BigInteger amount)
    {
        return new TronTransaction
        {
            TxId = GenerateTransactionId(),
            FromAddress = fromAddress,
            ToAddress = toAddress,
            Amount = amount,
            Type = TransactionType.TransferContract,
            FeeLimit = 1_000_000, // 1 TRX fee limit for TRX transfers
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            Expiration = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeMilliseconds(),
            Status = TransactionStatus.Pending
        };
    }

    /// <summary>
    /// Converts the transaction to JSON format for export.
    /// </summary>
    /// <returns>JSON representation of the transaction</returns>
    public string ToJson()
    {
        var settings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Ignore
        };

        return JsonConvert.SerializeObject(this, settings);
    }

    /// <summary>
    /// Creates a transaction from JSON data.
    /// </summary>
    /// <param name="json">JSON representation of the transaction</param>
    /// <returns>Transaction instance</returns>
    public static TronTransaction FromJson(string json)
    {
        if (string.IsNullOrEmpty(json))
            throw new ArgumentException("JSON cannot be null or empty", nameof(json));

        var transaction = JsonConvert.DeserializeObject<TronTransaction>(json);
        return transaction ?? throw new ArgumentException("Invalid JSON format", nameof(json));
    }

    /// <summary>
    /// Gets a human-readable description of the transaction.
    /// </summary>
    /// <returns>Transaction description</returns>
    public string GetDescription()
    {
        return Type switch
        {
            TransactionType.TransferContract => $"Transfer {(decimal)Amount / 1_000_000m:F6} TRX to {ToAddress}",
            TransactionType.TriggerSmartContract when !string.IsNullOrEmpty(TokenContract) =>
                $"Transfer {(decimal)Amount / 1_000_000m:F6} USDT to {ToAddress}",
            _ => $"{Type} transaction to {ToAddress}"
        };
    }

    /// <summary>
    /// Validates the transaction data.
    /// </summary>
    /// <returns>True if valid, false otherwise</returns>
    public bool IsValid()
    {
        try
        {
            // Basic validation
            if (string.IsNullOrEmpty(FromAddress) || string.IsNullOrEmpty(ToAddress))
                return false;

            if (Amount <= 0)
                return false;

            if (FeeLimit <= 0)
                return false;

            if (Expiration <= DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())
                return false;

            // Address format validation would go here
            // For now, just check they're not empty and have reasonable length
            if (FromAddress.Length < 30 || ToAddress.Length < 30)
                return false;

            // TRC20 specific validation
            if (Type == TransactionType.TriggerSmartContract)
            {
                if (string.IsNullOrEmpty(TokenContract))
                    return false;

                if (TokenContract.Length < 30)
                    return false;
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Creates a copy of the transaction.
    /// </summary>
    /// <returns>Deep copy of the transaction</returns>
    public TronTransaction Clone()
    {
        var json = ToJson();
        return FromJson(json);
    }

    /// <summary>
    /// Generates a unique transaction ID for offline tracking.
    /// </summary>
    /// <returns>Unique transaction ID</returns>
    private static string GenerateTransactionId()
    {
        // Generate a unique ID based on timestamp and random bytes
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var random = new Random();
        var randomBytes = new byte[16];
        random.NextBytes(randomBytes);

        var combined = BitConverter.GetBytes(timestamp).Concat(randomBytes).ToArray();
        var hash = System.Security.Cryptography.SHA256.HashData(combined);

        return Convert.ToHexString(hash)[..32].ToLowerInvariant();
    }
}

/// <summary>
/// TRON transaction types.
/// </summary>
public enum TransactionType
{
    /// <summary>
    /// Unknown or unsupported transaction type.
    /// </summary>
    Unknown = -1,

    /// <summary>
    /// TRX transfer transaction.
    /// </summary>
    TransferContract = 1,

    /// <summary>
    /// Smart contract execution (used for TRC20 transfers).
    /// </summary>
    TriggerSmartContract = 31,

    /// <summary>
    /// Account creation transaction.
    /// </summary>
    AccountCreateContract = 0,

    /// <summary>
    /// Freeze balance transaction.
    /// </summary>
    FreezeBalanceContract = 11,

    /// <summary>
    /// Unfreeze balance transaction.
    /// </summary>
    UnfreezeBalanceContract = 12
}

/// <summary>
/// Transaction status enumeration.
/// </summary>
public enum TransactionStatus
{
    /// <summary>
    /// Transaction is being prepared.
    /// </summary>
    Pending,

    /// <summary>
    /// Transaction has been signed but not broadcast.
    /// </summary>
    Signed,

    /// <summary>
    /// Transaction has been broadcast to the network.
    /// </summary>
    Broadcast,

    /// <summary>
    /// Transaction has been confirmed on the blockchain.
    /// </summary>
    Confirmed,

    /// <summary>
    /// Transaction failed or was rejected.
    /// </summary>
    Failed
}
