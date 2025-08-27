using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text.Json;
using TronColdWallet.Core.Models;

namespace TronColdWallet.OnlineDataRetriever.Services;

/// <summary>
/// TronGrid API client implementation for retrieving TRON blockchain data.
/// TronGrid is the official TRON API service.
/// </summary>
public class TronGridApiClient : IBlockchainApiClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<TronGridApiClient> _logger;
    private readonly BlockchainApiConfig _config;

    public string ProviderName => "TronGrid";
    public string ApiEndpoint => _config.BaseUrl;

    public TronGridApiClient(
        HttpClient httpClient,
        ILogger<TronGridApiClient> logger,
        IOptions<BlockchainApiConfig> config)
    {
        _httpClient = httpClient;
        _logger = logger;
        _config = config.Value;

        ConfigureHttpClient();
    }

    private void ConfigureHttpClient()
    {
        _httpClient.BaseAddress = new Uri(_config.BaseUrl);
        _httpClient.Timeout = TimeSpan.FromSeconds(_config.TimeoutSeconds);

        // Add API key if provided
        if (!string.IsNullOrEmpty(_config.ApiKey))
        {
            _httpClient.DefaultRequestHeaders.Add("TRON-PRO-API-KEY", _config.ApiKey);
        }

        // Add custom headers
        foreach (var header in _config.Headers)
        {
            _httpClient.DefaultRequestHeaders.Add(header.Key, header.Value);
        }

        _httpClient.DefaultRequestHeaders.Add("User-Agent", "TronColdWallet-DataRetriever/1.0");
    }

    public async Task<BlockchainAccount?> GetAccountInfoAsync(string address)
    {
        try
        {
            _logger.LogInformation("Getting account info for {Address}", address);

            var response = await _httpClient.GetAsync($"/v1/accounts/{address}");
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync();
            var apiResponse = JsonSerializer.Deserialize<TronGridAccountResponse>(content);

            if (apiResponse?.Data?.FirstOrDefault() is var accountData && accountData != null)
            {
                var account = new BlockchainAccount
                {
                    Address = accountData.Address,
                    Balance = accountData.Balance / 1_000_000m, // Convert from SUN to TRX
                    CreateTime = accountData.CreateTime,
                    LatestOperationTime = accountData.LatestOperationTime
                };

                // Get TRC20 token balances
                account.Trc20Balances = await GetTokenBalancesAsync(address);

                // Get account resources
                if (accountData.AccountResource != null)
                {
                    account.AccountResource = new AccountResource
                    {
                        StorageLimit = accountData.AccountResource.StorageLimit,
                        StorageUsage = accountData.AccountResource.StorageUsage
                    };
                }

                return account;
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get account info for {Address}", address);
            throw;
        }
    }

    public async Task<List<BlockchainTransaction>> GetTransactionHistoryAsync(
        string address, 
        int limit = 200, 
        long? startTimestamp = null, 
        long? endTimestamp = null)
    {
        try
        {
            _logger.LogInformation("Getting transaction history for {Address}, limit: {Limit}", address, limit);

            var queryParams = new List<string>
            {
                $"limit={Math.Min(limit, 200)}", // TronGrid max limit is 200
                "only_confirmed=true"
            };

            if (startTimestamp.HasValue)
                queryParams.Add($"min_timestamp={startTimestamp.Value}");

            if (endTimestamp.HasValue)
                queryParams.Add($"max_timestamp={endTimestamp.Value}");

            var query = string.Join("&", queryParams);
            var response = await _httpClient.GetAsync($"/v1/accounts/{address}/transactions?{query}");
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync();
            var apiResponse = JsonSerializer.Deserialize<TronGridTransactionResponse>(content);

            var transactions = new List<BlockchainTransaction>();

            if (apiResponse?.Data != null)
            {
                foreach (var txData in apiResponse.Data)
                {
                    var transaction = ConvertTronGridTransaction(txData);
                    if (transaction != null)
                        transactions.Add(transaction);
                }
            }

            _logger.LogInformation("Retrieved {Count} transactions for {Address}", transactions.Count, address);
            return transactions;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get transaction history for {Address}", address);
            throw;
        }
    }

    public async Task<Dictionary<string, TokenBalance>> GetTokenBalancesAsync(string address, string? contractAddress = null)
    {
        try
        {
            _logger.LogInformation("Getting token balances for {Address}", address);

            var balances = new Dictionary<string, TokenBalance>();

            // Get TRC20 token balances
            var response = await _httpClient.GetAsync($"/v1/accounts/{address}/tokens");
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync();
            var apiResponse = JsonSerializer.Deserialize<TronGridTokenResponse>(content);

            if (apiResponse?.Data != null)
            {
                foreach (var tokenData in apiResponse.Data)
                {
                    if (contractAddress == null || tokenData.TokenId == contractAddress)
                    {
                        var tokenBalance = new TokenBalance
                        {
                            ContractAddress = tokenData.TokenId,
                            Symbol = tokenData.TokenName,
                            Name = tokenData.TokenAbbr,
                            Decimals = tokenData.TokenDecimal,
                            Balance = tokenData.Balance,
                            BalanceStr = tokenData.Balance
                        };

                        balances[tokenData.TokenName] = tokenBalance;
                    }
                }
            }

            return balances;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get token balances for {Address}", address);
            throw;
        }
    }

    public async Task<NetworkStatus> GetNetworkStatusAsync()
    {
        try
        {
            var response = await _httpClient.GetAsync("/wallet/getnowblock");
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync();
            var blockData = JsonSerializer.Deserialize<TronGridBlockResponse>(content);

            return new NetworkStatus
            {
                BlockHeight = blockData?.BlockHeader?.RawData?.Number ?? 0,
                Timestamp = blockData?.BlockHeader?.RawData?.Timestamp ?? 0,
                Network = "mainnet",
                IsHealthy = true
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get network status");
            return new NetworkStatus
            {
                IsHealthy = false,
                Network = "mainnet"
            };
        }
    }

    public async Task<bool> ValidateAddressAsync(string address)
    {
        try
        {
            var response = await _httpClient.PostAsync("/wallet/validateaddress", 
                new StringContent(JsonSerializer.Serialize(new { address }), 
                System.Text.Encoding.UTF8, "application/json"));

            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<TronGridValidateResponse>(content);

            return result?.Result == true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to validate address {Address}", address);
            return false;
        }
    }

    public async Task<BlockchainTransaction?> GetTransactionDetailsAsync(string transactionId)
    {
        try
        {
            var response = await _httpClient.GetAsync($"/v1/transactions/{transactionId}");
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync();
            var txData = JsonSerializer.Deserialize<TronGridTransactionData>(content);

            return txData != null ? ConvertTronGridTransaction(txData) : null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get transaction details for {TxId}", transactionId);
            throw;
        }
    }

    public async Task<bool> IsHealthyAsync()
    {
        try
        {
            var response = await _httpClient.GetAsync("/wallet/getnowblock");
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    private BlockchainTransaction? ConvertTronGridTransaction(TronGridTransactionData txData)
    {
        try
        {
            var transaction = new BlockchainTransaction
            {
                TxId = txData.TxID,
                BlockNumber = txData.BlockNumber,
                BlockTimeStamp = txData.BlockTimeStamp,
                Fee = txData.Fee,
                Result = txData.Ret?.FirstOrDefault()?.ContractRet ?? "UNKNOWN"
            };

            // Convert contract information
            if (txData.RawData?.Contract != null)
            {
                foreach (var contract in txData.RawData.Contract)
                {
                    var contractInfo = new ContractInfo
                    {
                        Type = contract.Type
                    };

                    if (contract.Parameter?.Value != null)
                    {
                        contractInfo.Parameter = new ContractParameter
                        {
                            Value = new ContractValue
                            {
                                OwnerAddress = contract.Parameter.Value.OwnerAddress,
                                ToAddress = contract.Parameter.Value.ToAddress,
                                Amount = contract.Parameter.Value.Amount,
                                ContractAddress = contract.Parameter.Value.ContractAddress,
                                Data = contract.Parameter.Value.Data
                            }
                        };
                    }

                    transaction.Contract.Add(contractInfo);
                }
            }

            return transaction;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to convert TronGrid transaction {TxId}", txData.TxID);
            return null;
        }
    }
}

// TronGrid API response models
public class TronGridAccountResponse
{
    [JsonPropertyName("data")]
    public List<TronGridAccountData>? Data { get; set; }
}

public class TronGridAccountData
{
    [JsonPropertyName("address")]
    public string Address { get; set; } = string.Empty;

    [JsonPropertyName("balance")]
    public long Balance { get; set; }

    [JsonPropertyName("create_time")]
    public long CreateTime { get; set; }

    [JsonPropertyName("latest_operation_time")]
    public long LatestOperationTime { get; set; }

    [JsonPropertyName("account_resource")]
    public TronGridAccountResource? AccountResource { get; set; }
}

public class TronGridAccountResource
{
    [JsonPropertyName("storage_limit")]
    public long StorageLimit { get; set; }

    [JsonPropertyName("storage_usage")]
    public long StorageUsage { get; set; }
}

public class TronGridTransactionResponse
{
    [JsonPropertyName("data")]
    public List<TronGridTransactionData>? Data { get; set; }
}

public class TronGridTransactionData
{
    [JsonPropertyName("txID")]
    public string TxID { get; set; } = string.Empty;

    [JsonPropertyName("blockNumber")]
    public long BlockNumber { get; set; }

    [JsonPropertyName("blockTimeStamp")]
    public long BlockTimeStamp { get; set; }

    [JsonPropertyName("fee")]
    public long Fee { get; set; }

    [JsonPropertyName("ret")]
    public List<TronGridTransactionResult>? Ret { get; set; }

    [JsonPropertyName("raw_data")]
    public TronGridRawData? RawData { get; set; }
}

public class TronGridTransactionResult
{
    [JsonPropertyName("contractRet")]
    public string ContractRet { get; set; } = string.Empty;
}

public class TronGridRawData
{
    [JsonPropertyName("contract")]
    public List<TronGridContract>? Contract { get; set; }
}

public class TronGridContract
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("parameter")]
    public TronGridContractParameter? Parameter { get; set; }
}

public class TronGridContractParameter
{
    [JsonPropertyName("value")]
    public TronGridContractValue? Value { get; set; }
}

public class TronGridContractValue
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
}

public class TronGridTokenResponse
{
    [JsonPropertyName("data")]
    public List<TronGridTokenData>? Data { get; set; }
}

public class TronGridTokenData
{
    [JsonPropertyName("tokenId")]
    public string TokenId { get; set; } = string.Empty;

    [JsonPropertyName("tokenName")]
    public string TokenName { get; set; } = string.Empty;

    [JsonPropertyName("tokenAbbr")]
    public string TokenAbbr { get; set; } = string.Empty;

    [JsonPropertyName("tokenDecimal")]
    public int TokenDecimal { get; set; }

    [JsonPropertyName("balance")]
    public string Balance { get; set; } = "0";
}

public class TronGridBlockResponse
{
    [JsonPropertyName("block_header")]
    public TronGridBlockHeader? BlockHeader { get; set; }
}

public class TronGridBlockHeader
{
    [JsonPropertyName("raw_data")]
    public TronGridBlockRawData? RawData { get; set; }
}

public class TronGridBlockRawData
{
    [JsonPropertyName("number")]
    public long Number { get; set; }

    [JsonPropertyName("timestamp")]
    public long Timestamp { get; set; }
}

public class TronGridValidateResponse
{
    [JsonPropertyName("result")]
    public bool Result { get; set; }
}
