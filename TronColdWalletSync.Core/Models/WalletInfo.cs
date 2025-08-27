using System.Text.Json.Serialization;
using Newtonsoft.Json;

namespace TronColdWalletSync.Core.Models;

/// <summary>
/// Represents a wallet address for synchronization (public address only).
/// </summary>
public class WalletInfo
{
    /// <summary>
    /// TRON wallet address (Base58Check format).
    /// </summary>
    [JsonProperty("address")]
    [JsonPropertyName("address")]
    public string Address { get; set; } = string.Empty;

    /// <summary>
    /// Optional wallet name/label for identification.
    /// </summary>
    [JsonProperty("name")]
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>
    /// When this wallet was added to the sync application.
    /// </summary>
    [JsonProperty("addedAt")]
    [JsonPropertyName("addedAt")]
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Last time this wallet was synchronized.
    /// </summary>
    [JsonProperty("lastSyncAt")]
    [JsonPropertyName("lastSyncAt")]
    public DateTime? LastSyncAt { get; set; }

    /// <summary>
    /// Whether this wallet is currently being monitored.
    /// </summary>
    [JsonProperty("isActive")]
    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Current balances for this wallet.
    /// </summary>
    [JsonProperty("balances")]
    [JsonPropertyName("balances")]
    public WalletBalances Balances { get; set; } = new();

    /// <summary>
    /// Account resources (energy, bandwidth).
    /// </summary>
    [JsonProperty("resources")]
    [JsonPropertyName("resources")]
    public AccountResources Resources { get; set; } = new();
}

/// <summary>
/// Represents wallet balances for TRX and tokens.
/// </summary>
public class WalletBalances
{
    /// <summary>
    /// TRX balance in SUN (1 TRX = 1,000,000 SUN).
    /// </summary>
    [JsonProperty("trxBalance")]
    [JsonPropertyName("trxBalance")]
    public long TrxBalance { get; set; }

    /// <summary>
    /// TRX balance in human-readable format.
    /// </summary>
    [JsonProperty("trxBalanceFormatted")]
    [JsonPropertyName("trxBalanceFormatted")]
    public decimal TrxBalanceFormatted => TrxBalance / 1_000_000m;

    /// <summary>
    /// TRC20 token balances.
    /// </summary>
    [JsonProperty("tokenBalances")]
    [JsonPropertyName("tokenBalances")]
    public List<TokenBalance> TokenBalances { get; set; } = new();

    /// <summary>
    /// Last time balances were updated.
    /// </summary>
    [JsonProperty("lastUpdated")]
    [JsonPropertyName("lastUpdated")]
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Represents a TRC20 token balance.
/// </summary>
public class TokenBalance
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

    /// <summary>
    /// Formatted balance (human-readable).
    /// </summary>
    [JsonProperty("balanceFormatted")]
    [JsonPropertyName("balanceFormatted")]
    public decimal BalanceFormatted
    {
        get
        {
            if (decimal.TryParse(Balance, out var balance) && Decimals > 0)
            {
                return balance / (decimal)Math.Pow(10, Decimals);
            }
            return 0;
        }
    }
}

/// <summary>
/// Represents account resources (energy, bandwidth).
/// </summary>
public class AccountResources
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
