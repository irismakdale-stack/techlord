using System.Text.Json.Serialization;
using System.Numerics;

namespace TronColdWallet.Core.Models;

/// <summary>
/// Represents comprehensive blockchain account information.
/// </summary>
public class BlockchainAccount
{
    [JsonPropertyName("address")]
    public string Address { get; set; } = string.Empty;

    [JsonPropertyName("balance")]
    public decimal Balance { get; set; }

    [JsonPropertyName("trc20")]
    public Dictionary<string, TokenBalance> Trc20Balances { get; set; } = new();

    [JsonPropertyName("bandwidth")]
    public BandwidthInfo? Bandwidth { get; set; }

    [JsonPropertyName("energy")]
    public EnergyInfo? Energy { get; set; }

    [JsonPropertyName("frozen")]
    public List<FrozenBalance> FrozenBalances { get; set; } = new();

    [JsonPropertyName("create_time")]
    public long CreateTime { get; set; }

    [JsonPropertyName("latest_operation_time")]
    public long LatestOperationTime { get; set; }

    [JsonPropertyName("account_resource")]
    public AccountResource? AccountResource { get; set; }
}

/// <summary>
/// Represents TRC20 token balance information.
/// </summary>
public class TokenBalance
{
    [JsonPropertyName("contract_address")]
    public string ContractAddress { get; set; } = string.Empty;

    [JsonPropertyName("symbol")]
    public string Symbol { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("decimals")]
    public int Decimals { get; set; }

    [JsonPropertyName("balance")]
    public string Balance { get; set; } = "0";

    [JsonPropertyName("balance_str")]
    public string BalanceStr { get; set; } = "0";

    /// <summary>
    /// Gets the balance as a decimal value considering token decimals.
    /// </summary>
    public decimal GetDecimalBalance()
    {
        if (BigInteger.TryParse(Balance, out var balanceBigInt))
        {
            var divisor = BigInteger.Pow(10, Decimals);
            return (decimal)balanceBigInt / (decimal)divisor;
        }
        return 0;
    }
}

/// <summary>
/// Represents bandwidth information for an account.
/// </summary>
public class BandwidthInfo
{
    [JsonPropertyName("free_net_used")]
    public long FreeNetUsed { get; set; }

    [JsonPropertyName("free_net_limit")]
    public long FreeNetLimit { get; set; }

    [JsonPropertyName("net_used")]
    public long NetUsed { get; set; }

    [JsonPropertyName("net_limit")]
    public long NetLimit { get; set; }

    [JsonPropertyName("total_net_limit")]
    public long TotalNetLimit { get; set; }

    [JsonPropertyName("total_net_weight")]
    public long TotalNetWeight { get; set; }
}

/// <summary>
/// Represents energy information for an account.
/// </summary>
public class EnergyInfo
{
    [JsonPropertyName("energy_used")]
    public long EnergyUsed { get; set; }

    [JsonPropertyName("energy_limit")]
    public long EnergyLimit { get; set; }

    [JsonPropertyName("total_energy_limit")]
    public long TotalEnergyLimit { get; set; }

    [JsonPropertyName("total_energy_weight")]
    public long TotalEnergyWeight { get; set; }
}

/// <summary>
/// Represents frozen balance information.
/// </summary>
public class FrozenBalance
{
    [JsonPropertyName("frozen_balance")]
    public long FrozenBalanceAmount { get; set; }

    [JsonPropertyName("expire_time")]
    public long ExpireTime { get; set; }

    [JsonPropertyName("resource")]
    public string Resource { get; set; } = string.Empty;
}

/// <summary>
/// Represents account resource information.
/// </summary>
public class AccountResource
{
    [JsonPropertyName("frozen_balance_for_energy")]
    public FrozenBalance? FrozenBalanceForEnergy { get; set; }

    [JsonPropertyName("latest_consume_time_for_energy")]
    public long LatestConsumeTimeForEnergy { get; set; }

    [JsonPropertyName("acquired_delegated_frozen_balance_for_energy")]
    public long AcquiredDelegatedFrozenBalanceForEnergy { get; set; }

    [JsonPropertyName("delegated_frozen_balance_for_energy")]
    public long DelegatedFrozenBalanceForEnergy { get; set; }

    [JsonPropertyName("storage_limit")]
    public long StorageLimit { get; set; }

    [JsonPropertyName("storage_usage")]
    public long StorageUsage { get; set; }

    [JsonPropertyName("assets")]
    public Dictionary<string, long> Assets { get; set; } = new();
}

/// <summary>
/// Represents detailed blockchain transaction information from API responses.
/// </summary>
public class BlockchainTransaction
{
    [JsonPropertyName("txID")]
    public string TxId { get; set; } = string.Empty;

    [JsonPropertyName("blockNumber")]
    public long BlockNumber { get; set; }

    [JsonPropertyName("blockTimeStamp")]
    public long BlockTimeStamp { get; set; }

    [JsonPropertyName("contractResult")]
    public List<string> ContractResult { get; set; } = new();

    [JsonPropertyName("contract")]
    public List<ContractInfo> Contract { get; set; } = new();

    [JsonPropertyName("ret")]
    public List<TransactionResult> Ret { get; set; } = new();

    [JsonPropertyName("signature")]
    public List<string> Signature { get; set; } = new();

    [JsonPropertyName("fee")]
    public long Fee { get; set; }

    [JsonPropertyName("result")]
    public string Result { get; set; } = string.Empty;

    [JsonPropertyName("resMessage")]
    public string ResMessage { get; set; } = string.Empty;

    [JsonPropertyName("withdraw_amount")]
    public long WithdrawAmount { get; set; }

    [JsonPropertyName("unfreeze_amount")]
    public long UnfreezeAmount { get; set; }

    [JsonPropertyName("internal_transactions")]
    public List<InternalTransaction> InternalTransactions { get; set; } = new();

    [JsonPropertyName("trc20TransferInfo")]
    public List<Trc20TransferInfo> Trc20TransferInfo { get; set; } = new();

    [JsonPropertyName("cost")]
    public TransactionCost? Cost { get; set; }

    /// <summary>
    /// Converts blockchain transaction to internal TronTransaction model.
    /// </summary>
    public TronTransaction ToTronTransaction()
    {
        var transaction = new TronTransaction
        {
            TxId = TxId,
            Timestamp = BlockTimeStamp,
            Status = Result == "SUCCESS" ? TransactionStatus.Confirmed : TransactionStatus.Failed,
            FeeLimit = Fee
        };

        // Process contract information
        if (Contract.Any())
        {
            var contract = Contract.First();
            transaction.Type = contract.Type switch
            {
                "TransferContract" => TransactionType.TransferContract,
                "TriggerSmartContract" => TransactionType.TriggerSmartContract,
                "FreezeBalanceContract" => TransactionType.FreezeBalanceContract,
                "UnfreezeBalanceContract" => TransactionType.UnfreezeBalanceContract,
                _ => TransactionType.Unknown
            };

            if (contract.Parameter?.Value != null)
            {
                transaction.FromAddress = contract.Parameter.Value.OwnerAddress ?? string.Empty;
                transaction.ToAddress = contract.Parameter.Value.ToAddress ?? string.Empty;
                transaction.Amount = new BigInteger(contract.Parameter.Value.Amount);
            }
        }

        // Process TRC20 transfers
        if (Trc20TransferInfo.Any())
        {
            var trc20Info = Trc20TransferInfo.First();
            transaction.TokenContract = trc20Info.ContractAddress;
            transaction.FromAddress = trc20Info.FromAddress;
            transaction.ToAddress = trc20Info.ToAddress;
            transaction.Amount = BigInteger.Parse(trc20Info.Amount);
            transaction.Type = TransactionType.TriggerSmartContract;
        }

        return transaction;
    }
}

/// <summary>
/// Represents contract information within a transaction.
/// </summary>
public class ContractInfo
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("parameter")]
    public ContractParameter? Parameter { get; set; }
}

/// <summary>
/// Represents contract parameters.
/// </summary>
public class ContractParameter
{
    [JsonPropertyName("value")]
    public ContractValue? Value { get; set; }

    [JsonPropertyName("type_url")]
    public string TypeUrl { get; set; } = string.Empty;
}

/// <summary>
/// Represents contract parameter values.
/// </summary>
public class ContractValue
{
    [JsonPropertyName("owner_address")]
    public string? OwnerAddress { get; set; }

    [JsonPropertyName("to_address")]
    public string? ToAddress { get; set; }

    [JsonPropertyName("amount")]
    public long Amount { get; set; }

    [JsonPropertyName("contract_address")]
    public string? ContractAddress { get; set; }

    [JsonPropertyName("data")]
    public string? Data { get; set; }

    [JsonPropertyName("call_value")]
    public long CallValue { get; set; }

    [JsonPropertyName("call_token_value")]
    public long CallTokenValue { get; set; }

    [JsonPropertyName("token_id")]
    public long TokenId { get; set; }
}

/// <summary>
/// Represents transaction execution result.
/// </summary>
public class TransactionResult
{
    [JsonPropertyName("contractRet")]
    public string ContractRet { get; set; } = string.Empty;

    [JsonPropertyName("fee")]
    public long Fee { get; set; }
}

/// <summary>
/// Represents internal transaction information.
/// </summary>
public class InternalTransaction
{
    [JsonPropertyName("hash")]
    public string Hash { get; set; } = string.Empty;

    [JsonPropertyName("caller_address")]
    public string CallerAddress { get; set; } = string.Empty;

    [JsonPropertyName("transferTo_address")]
    public string TransferToAddress { get; set; } = string.Empty;

    [JsonPropertyName("callValueInfo")]
    public List<CallValueInfo> CallValueInfo { get; set; } = new();

    [JsonPropertyName("note")]
    public string Note { get; set; } = string.Empty;
}

/// <summary>
/// Represents call value information in internal transactions.
/// </summary>
public class CallValueInfo
{
    [JsonPropertyName("callValue")]
    public long CallValue { get; set; }

    [JsonPropertyName("tokenId")]
    public string TokenId { get; set; } = string.Empty;
}

/// <summary>
/// Represents TRC20 transfer information within a transaction.
/// </summary>
public class Trc20TransferInfo
{
    [JsonPropertyName("contract_address")]
    public string ContractAddress { get; set; } = string.Empty;

    [JsonPropertyName("from_address")]
    public string FromAddress { get; set; } = string.Empty;

    [JsonPropertyName("to_address")]
    public string ToAddress { get; set; } = string.Empty;

    [JsonPropertyName("amount")]
    public string Amount { get; set; } = "0";

    [JsonPropertyName("amount_str")]
    public string AmountStr { get; set; } = "0";

    [JsonPropertyName("symbol")]
    public string Symbol { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("decimals")]
    public int Decimals { get; set; }

    [JsonPropertyName("level")]
    public int Level { get; set; }
}

/// <summary>
/// Represents transaction cost information.
/// </summary>
public class TransactionCost
{
    [JsonPropertyName("net_fee")]
    public long NetFee { get; set; }

    [JsonPropertyName("energy_fee")]
    public long EnergyFee { get; set; }

    [JsonPropertyName("energy_usage")]
    public long EnergyUsage { get; set; }

    [JsonPropertyName("energy_fee_cost")]
    public long EnergyFeeCost { get; set; }

    [JsonPropertyName("energy_usage_total")]
    public long EnergyUsageTotal { get; set; }

    [JsonPropertyName("origin_energy_usage")]
    public long OriginEnergyUsage { get; set; }

    [JsonPropertyName("net_usage")]
    public long NetUsage { get; set; }
}

/// <summary>
/// Represents a blockchain API response wrapper.
/// </summary>
/// <typeparam name="T">The type of data contained in the response</typeparam>
public class BlockchainApiResponse<T>
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("data")]
    public T? Data { get; set; }

    [JsonPropertyName("meta")]
    public ApiResponseMeta? Meta { get; set; }

    [JsonPropertyName("error")]
    public string? Error { get; set; }

    [JsonPropertyName("code")]
    public int Code { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }
}

/// <summary>
/// Represents metadata in API responses.
/// </summary>
public class ApiResponseMeta
{
    [JsonPropertyName("at")]
    public long At { get; set; }

    [JsonPropertyName("page_size")]
    public int PageSize { get; set; }

    [JsonPropertyName("fingerprint")]
    public string Fingerprint { get; set; } = string.Empty;

    [JsonPropertyName("links")]
    public ApiLinks? Links { get; set; }
}

/// <summary>
/// Represents pagination links in API responses.
/// </summary>
public class ApiLinks
{
    [JsonPropertyName("next")]
    public string? Next { get; set; }

    [JsonPropertyName("prev")]
    public string? Prev { get; set; }
}

/// <summary>
/// Represents a paginated list of transactions from blockchain APIs.
/// </summary>
public class TransactionListResponse
{
    [JsonPropertyName("data")]
    public List<BlockchainTransaction> Data { get; set; } = new();

    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("meta")]
    public ApiResponseMeta? Meta { get; set; }

    [JsonPropertyName("total")]
    public int Total { get; set; }

    [JsonPropertyName("rangeTotal")]
    public int RangeTotal { get; set; }

    [JsonPropertyName("wholeChainTxCount")]
    public long WholeChainTxCount { get; set; }
}

/// <summary>
/// Represents account information response from blockchain APIs.
/// </summary>
public class AccountInfoResponse
{
    [JsonPropertyName("data")]
    public List<BlockchainAccount> Data { get; set; } = new();

    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("meta")]
    public ApiResponseMeta? Meta { get; set; }
}
