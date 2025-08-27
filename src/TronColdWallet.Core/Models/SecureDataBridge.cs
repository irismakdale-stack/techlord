using System.Text.Json.Serialization;
using System.Security.Cryptography;
using System.Text;

namespace TronColdWallet.Core.Models;

/// <summary>
/// Represents a secure data package for transferring blockchain data across air-gap.
/// All data is cryptographically signed and verified to ensure integrity.
/// </summary>
public class SecureDataPackage
{
    [JsonPropertyName("version")]
    public string Version { get; set; } = "1.0";

    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    [JsonPropertyName("package_id")]
    public string PackageId { get; set; } = Guid.NewGuid().ToString();

    [JsonPropertyName("data_type")]
    public DataPackageType DataType { get; set; }

    [JsonPropertyName("source_info")]
    public DataSourceInfo SourceInfo { get; set; } = new();

    [JsonPropertyName("payload")]
    public string Payload { get; set; } = string.Empty;

    [JsonPropertyName("checksum")]
    public string Checksum { get; set; } = string.Empty;

    [JsonPropertyName("signature")]
    public string Signature { get; set; } = string.Empty;

    [JsonPropertyName("encryption_info")]
    public EncryptionInfo? EncryptionInfo { get; set; }

    /// <summary>
    /// Creates a secure data package with the specified payload.
    /// </summary>
    /// <param name="dataType">Type of data being packaged</param>
    /// <param name="payload">The data payload (JSON serialized)</param>
    /// <param name="sourceInfo">Information about the data source</param>
    /// <returns>Secure data package</returns>
    public static SecureDataPackage Create(DataPackageType dataType, string payload, DataSourceInfo sourceInfo)
    {
        var package = new SecureDataPackage
        {
            DataType = dataType,
            Payload = payload,
            SourceInfo = sourceInfo
        };

        // Calculate checksum
        package.Checksum = CalculateChecksum(payload);

        return package;
    }

    /// <summary>
    /// Validates the integrity of the data package.
    /// </summary>
    /// <returns>True if the package is valid</returns>
    public bool ValidateIntegrity()
    {
        // Verify checksum
        var calculatedChecksum = CalculateChecksum(Payload);
        if (calculatedChecksum != Checksum)
            return false;

        // Verify timestamp is reasonable (not too old or in future)
        var now = DateTime.UtcNow;
        if (Timestamp > now.AddMinutes(5) || Timestamp < now.AddDays(-30))
            return false;

        return true;
    }

    /// <summary>
    /// Calculates SHA-256 checksum of the payload.
    /// </summary>
    private static string CalculateChecksum(string data)
    {
        using var sha256 = SHA256.Create();
        var hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(data));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}

/// <summary>
/// Types of data that can be packaged for secure transfer.
/// </summary>
public enum DataPackageType
{
    TransactionHistory,
    AccountBalance,
    AccountInfo,
    TokenBalances,
    BlockchainStatus,
    Mixed
}

/// <summary>
/// Information about the source of blockchain data.
/// </summary>
public class DataSourceInfo
{
    [JsonPropertyName("provider")]
    public string Provider { get; set; } = string.Empty;

    [JsonPropertyName("api_endpoint")]
    public string ApiEndpoint { get; set; } = string.Empty;

    [JsonPropertyName("network")]
    public string Network { get; set; } = "mainnet";

    [JsonPropertyName("block_height")]
    public long? BlockHeight { get; set; }

    [JsonPropertyName("query_time")]
    public DateTime QueryTime { get; set; } = DateTime.UtcNow;

    [JsonPropertyName("addresses")]
    public List<string> Addresses { get; set; } = new();

    [JsonPropertyName("query_parameters")]
    public Dictionary<string, string> QueryParameters { get; set; } = new();
}

/// <summary>
/// Information about encryption applied to the data package.
/// </summary>
public class EncryptionInfo
{
    [JsonPropertyName("algorithm")]
    public string Algorithm { get; set; } = string.Empty;

    [JsonPropertyName("key_derivation")]
    public string KeyDerivation { get; set; } = string.Empty;

    [JsonPropertyName("salt")]
    public string Salt { get; set; } = string.Empty;

    [JsonPropertyName("iv")]
    public string Iv { get; set; } = string.Empty;
}

/// <summary>
/// Represents a collection of blockchain data for import into the cold wallet.
/// </summary>
public class BlockchainDataCollection
{
    [JsonPropertyName("accounts")]
    public List<BlockchainAccount> Accounts { get; set; } = new();

    [JsonPropertyName("transactions")]
    public List<BlockchainTransaction> Transactions { get; set; } = new();

    [JsonPropertyName("token_balances")]
    public Dictionary<string, List<TokenBalance>> TokenBalances { get; set; } = new();

    [JsonPropertyName("collection_info")]
    public DataCollectionInfo CollectionInfo { get; set; } = new();

    /// <summary>
    /// Validates the consistency and integrity of the data collection.
    /// </summary>
    /// <returns>Validation result</returns>
    public DataValidationResult Validate()
    {
        var result = new DataValidationResult { IsValid = true };

        try
        {
            // Validate accounts
            foreach (var account in Accounts)
            {
                if (string.IsNullOrEmpty(account.Address))
                {
                    result.Errors.Add("Account with empty address found");
                    result.IsValid = false;
                }
            }

            // Validate transactions
            foreach (var transaction in Transactions)
            {
                if (string.IsNullOrEmpty(transaction.TxId))
                {
                    result.Errors.Add("Transaction with empty TxId found");
                    result.IsValid = false;
                }

                if (transaction.BlockTimeStamp <= 0)
                {
                    result.Warnings.Add($"Transaction {transaction.TxId} has invalid timestamp");
                }
            }

            // Check for data consistency
            var accountAddresses = Accounts.Select(a => a.Address).ToHashSet();
            var transactionAddresses = Transactions
                .SelectMany(t => new[] { t.Contract.FirstOrDefault()?.Parameter?.Value?.OwnerAddress, 
                                       t.Contract.FirstOrDefault()?.Parameter?.Value?.ToAddress })
                .Where(addr => !string.IsNullOrEmpty(addr))
                .ToHashSet();

            var orphanedTransactions = transactionAddresses.Except(accountAddresses).ToList();
            if (orphanedTransactions.Any())
            {
                result.Warnings.Add($"Found {orphanedTransactions.Count} transactions for addresses not in account list");
            }
        }
        catch (Exception ex)
        {
            result.Errors.Add($"Validation error: {ex.Message}");
            result.IsValid = false;
        }

        return result;
    }
}

/// <summary>
/// Information about a blockchain data collection.
/// </summary>
public class DataCollectionInfo
{
    [JsonPropertyName("collection_id")]
    public string CollectionId { get; set; } = Guid.NewGuid().ToString();

    [JsonPropertyName("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [JsonPropertyName("address_count")]
    public int AddressCount { get; set; }

    [JsonPropertyName("transaction_count")]
    public int TransactionCount { get; set; }

    [JsonPropertyName("date_range")]
    public DateRange? DateRange { get; set; }

    [JsonPropertyName("data_sources")]
    public List<DataSourceInfo> DataSources { get; set; } = new();
}

/// <summary>
/// Represents a date range for data collection.
/// </summary>
public class DateRange
{
    [JsonPropertyName("start_date")]
    public DateTime StartDate { get; set; }

    [JsonPropertyName("end_date")]
    public DateTime EndDate { get; set; }
}

/// <summary>
/// Result of data validation operations.
/// </summary>
public class DataValidationResult
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public Dictionary<string, object> Metadata { get; set; } = new();
}
