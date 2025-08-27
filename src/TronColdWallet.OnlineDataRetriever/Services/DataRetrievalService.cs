using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Diagnostics;
using System.Text.Json;
using TronColdWallet.Core.Models;

namespace TronColdWallet.OnlineDataRetriever.Services;

/// <summary>
/// Service for retrieving comprehensive blockchain data and creating secure packages.
/// </summary>
public class DataRetrievalService : IDataRetrievalService
{
    private readonly ILogger<DataRetrievalService> _logger;
    private readonly IBlockchainApiManager _apiManager;
    private readonly DataRetrievalConfig _config;
    private readonly ExportConfig _exportConfig;

    public DataRetrievalService(
        ILogger<DataRetrievalService> logger,
        IBlockchainApiManager apiManager,
        IOptions<DataRetrievalConfig> config,
        IOptions<ExportConfig> exportConfig)
    {
        _logger = logger;
        _apiManager = apiManager;
        _config = config.Value;
        _exportConfig = exportConfig.Value;
    }

    public async Task<DataRetrievalResult> RetrieveAndExportWalletDataAsync(
        WalletQueryInfo walletQueryInfo, 
        string outputPath, 
        DataRetrievalOptions? options = null)
    {
        var stopwatch = Stopwatch.StartNew();
        options ??= new DataRetrievalOptions();

        try
        {
            _logger.LogInformation("Starting data retrieval for wallet {Address}", walletQueryInfo.Address);

            var result = new DataRetrievalResult
            {
                OutputPath = outputPath
            };

            // Prepare addresses to query
            var addresses = new List<string> { walletQueryInfo.Address };
            addresses.AddRange(walletQueryInfo.DerivedAddresses);

            // Get comprehensive blockchain data
            var blockchainData = await _apiManager.GetComprehensiveDataAsync(
                addresses,
                options.IncludeTransactionHistory,
                options.IncludeTokenBalances,
                options.MaxTransactionsPerAddress);

            // Apply date filtering if specified
            if (options.StartDate.HasValue || options.EndDate.HasValue)
            {
                blockchainData = FilterByDateRange(blockchainData, options.StartDate, options.EndDate);
            }

            // Validate data if enabled
            if (options.ValidateData)
            {
                var validation = blockchainData.Validate();
                if (!validation.IsValid)
                {
                    result.Errors.AddRange(validation.Errors);
                    result.Warnings.AddRange(validation.Warnings);
                }
            }

            // Create secure data package
            var package = CreateSecureDataPackage(blockchainData, walletQueryInfo);

            // Export the package
            await ExportSecurePackageAsync(package, outputPath, options);

            // Populate result
            result.Success = true;
            result.ProcessedAddresses = addresses.Count;
            result.RetrievedTransactions = blockchainData.Transactions.Count;
            result.RetrievedAccounts = blockchainData.Accounts.Count;
            result.ProcessingTime = stopwatch.Elapsed;
            result.Message = $"Successfully retrieved data for {result.ProcessedAddresses} addresses";

            // Add metadata
            result.Metadata["package_id"] = package.PackageId;
            result.Metadata["data_sources"] = blockchainData.CollectionInfo.DataSources.Select(ds => ds.Provider).ToList();
            result.Metadata["active_provider"] = _apiManager.GetActiveProvider();

            _logger.LogInformation("Data retrieval completed successfully in {Duration}ms", stopwatch.ElapsedMilliseconds);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Data retrieval failed for wallet {Address}", walletQueryInfo.Address);
            
            return new DataRetrievalResult
            {
                Success = false,
                Message = $"Data retrieval failed: {ex.Message}",
                ProcessingTime = stopwatch.Elapsed,
                Errors = new List<string> { ex.Message }
            };
        }
    }

    public async Task<DataRetrievalResult> RetrieveAndExportMultiWalletDataAsync(
        IEnumerable<WalletQueryInfo> walletInfoList,
        string outputPath,
        DataRetrievalOptions? options = null)
    {
        var stopwatch = Stopwatch.StartNew();
        options ??= new DataRetrievalOptions();

        try
        {
            var walletList = walletInfoList.ToList();
            _logger.LogInformation("Starting multi-wallet data retrieval for {Count} wallets", walletList.Count);

            var result = new DataRetrievalResult
            {
                OutputPath = outputPath
            };

            // Collect all addresses
            var allAddresses = new List<string>();
            foreach (var walletInfo in walletList)
            {
                allAddresses.Add(walletInfo.Address);
                allAddresses.AddRange(walletInfo.DerivedAddresses);
            }

            // Remove duplicates
            allAddresses = allAddresses.Distinct().ToList();

            // Get comprehensive blockchain data for all addresses
            var blockchainData = await _apiManager.GetComprehensiveDataAsync(
                allAddresses,
                options.IncludeTransactionHistory,
                options.IncludeTokenBalances,
                options.MaxTransactionsPerAddress);

            // Apply date filtering if specified
            if (options.StartDate.HasValue || options.EndDate.HasValue)
            {
                blockchainData = FilterByDateRange(blockchainData, options.StartDate, options.EndDate);
            }

            // Validate data if enabled
            if (options.ValidateData)
            {
                var validation = blockchainData.Validate();
                if (!validation.IsValid)
                {
                    result.Errors.AddRange(validation.Errors);
                    result.Warnings.AddRange(validation.Warnings);
                }
            }

            // Create secure data package with multi-wallet info
            var package = CreateMultiWalletSecureDataPackage(blockchainData, walletList);

            // Export the package
            await ExportSecurePackageAsync(package, outputPath, options);

            // Populate result
            result.Success = true;
            result.ProcessedAddresses = allAddresses.Count;
            result.RetrievedTransactions = blockchainData.Transactions.Count;
            result.RetrievedAccounts = blockchainData.Accounts.Count;
            result.ProcessingTime = stopwatch.Elapsed;
            result.Message = $"Successfully retrieved data for {walletList.Count} wallets ({result.ProcessedAddresses} addresses)";

            // Add metadata
            result.Metadata["package_id"] = package.PackageId;
            result.Metadata["wallet_count"] = walletList.Count;
            result.Metadata["data_sources"] = blockchainData.CollectionInfo.DataSources.Select(ds => ds.Provider).ToList();

            _logger.LogInformation("Multi-wallet data retrieval completed successfully in {Duration}ms", stopwatch.ElapsedMilliseconds);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Multi-wallet data retrieval failed");
            
            return new DataRetrievalResult
            {
                Success = false,
                Message = $"Multi-wallet data retrieval failed: {ex.Message}",
                ProcessingTime = stopwatch.Elapsed,
                Errors = new List<string> { ex.Message }
            };
        }
    }

    public async Task<DataRetrievalResult> ImportAndRetrieveDataAsync(
        string queryFilePath,
        string outputPath,
        DataRetrievalOptions? options = null)
    {
        try
        {
            _logger.LogInformation("Importing wallet query file from {Path}", queryFilePath);

            // Read and parse the query file
            var queryFileContent = await File.ReadAllTextAsync(queryFilePath);
            var queryData = JsonSerializer.Deserialize<WalletQueryFileData>(queryFileContent);

            if (queryData?.Wallets == null || !queryData.Wallets.Any())
            {
                return new DataRetrievalResult
                {
                    Success = false,
                    Message = "No wallet information found in query file"
                };
            }

            // Convert to WalletQueryInfo objects
            var walletInfoList = queryData.Wallets.Select(w => new WalletQueryInfo
            {
                Address = w.Address,
                ExtendedPublicKey = w.ExtendedPublicKey,
                DerivedAddresses = w.DerivedAddresses ?? new List<string>(),
                WalletName = w.WalletName ?? string.Empty,
                Metadata = w.Metadata ?? new Dictionary<string, string>()
            }).ToList();

            // Retrieve data for all wallets
            return await RetrieveAndExportMultiWalletDataAsync(walletInfoList, outputPath, options);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import and retrieve data from {Path}", queryFilePath);
            
            return new DataRetrievalResult
            {
                Success = false,
                Message = $"Import and retrieval failed: {ex.Message}",
                Errors = new List<string> { ex.Message }
            };
        }
    }

    private BlockchainDataCollection FilterByDateRange(
        BlockchainDataCollection data, 
        DateTime? startDate, 
        DateTime? endDate)
    {
        if (!startDate.HasValue && !endDate.HasValue)
            return data;

        var filteredData = new BlockchainDataCollection
        {
            Accounts = data.Accounts,
            TokenBalances = data.TokenBalances,
            CollectionInfo = data.CollectionInfo
        };

        var startTimestamp = startDate?.ToUnixTimeMilliseconds() ?? 0;
        var endTimestamp = endDate?.ToUnixTimeMilliseconds() ?? long.MaxValue;

        filteredData.Transactions = data.Transactions
            .Where(t => t.BlockTimeStamp >= startTimestamp && t.BlockTimeStamp <= endTimestamp)
            .ToList();

        _logger.LogInformation("Filtered transactions by date range: {Original} -> {Filtered}", 
            data.Transactions.Count, filteredData.Transactions.Count);

        return filteredData;
    }

    private SecureDataPackage CreateSecureDataPackage(BlockchainDataCollection data, WalletQueryInfo walletInfo)
    {
        var sourceInfo = new DataSourceInfo
        {
            Provider = _apiManager.GetActiveProvider(),
            Network = "mainnet",
            Addresses = new List<string> { walletInfo.Address },
            QueryTime = DateTime.UtcNow
        };

        sourceInfo.Addresses.AddRange(walletInfo.DerivedAddresses);

        var payload = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = false });
        return SecureDataPackage.Create(DataPackageType.Mixed, payload, sourceInfo);
    }

    private SecureDataPackage CreateMultiWalletSecureDataPackage(
        BlockchainDataCollection data, 
        List<WalletQueryInfo> walletList)
    {
        var allAddresses = new List<string>();
        foreach (var wallet in walletList)
        {
            allAddresses.Add(wallet.Address);
            allAddresses.AddRange(wallet.DerivedAddresses);
        }

        var sourceInfo = new DataSourceInfo
        {
            Provider = _apiManager.GetActiveProvider(),
            Network = "mainnet",
            Addresses = allAddresses.Distinct().ToList(),
            QueryTime = DateTime.UtcNow
        };

        sourceInfo.QueryParameters["wallet_count"] = walletList.Count.ToString();

        var payload = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = false });
        return SecureDataPackage.Create(DataPackageType.Mixed, payload, sourceInfo);
    }

    private async Task ExportSecurePackageAsync(
        SecureDataPackage package, 
        string outputPath, 
        DataRetrievalOptions options)
    {
        var packageJson = JsonSerializer.Serialize(package, new JsonSerializerOptions { WriteIndented = true });

        // Create output directory if it doesn't exist
        var outputDir = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
        {
            Directory.CreateDirectory(outputDir);
        }

        // Write the package to file
        await File.WriteAllTextAsync(outputPath, packageJson);

        _logger.LogInformation("Secure data package exported to {Path}", outputPath);
    }
}

/// <summary>
/// Configuration for export operations.
/// </summary>
public class ExportConfig
{
    public string DefaultFormat { get; set; } = "SecurePackage";
    public bool EnableEncryption { get; set; } = true;
    public string CompressionLevel { get; set; } = "Optimal";
    public bool IncludeMetadata { get; set; } = true;
}

/// <summary>
/// Data structure for wallet query files.
/// </summary>
public class WalletQueryFileData
{
    [JsonPropertyName("version")]
    public string Version { get; set; } = "1.0";

    [JsonPropertyName("created_at")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("wallet_count")]
    public int WalletCount { get; set; }

    [JsonPropertyName("wallets")]
    public List<WalletQueryFileEntry> Wallets { get; set; } = new();
}

/// <summary>
/// Entry in wallet query files.
/// </summary>
public class WalletQueryFileEntry
{
    [JsonPropertyName("address")]
    public string Address { get; set; } = string.Empty;

    [JsonPropertyName("extended_public_key")]
    public string? ExtendedPublicKey { get; set; }

    [JsonPropertyName("derived_addresses")]
    public List<string>? DerivedAddresses { get; set; }

    [JsonPropertyName("wallet_name")]
    public string? WalletName { get; set; }

    [JsonPropertyName("metadata")]
    public Dictionary<string, string>? Metadata { get; set; }
}
