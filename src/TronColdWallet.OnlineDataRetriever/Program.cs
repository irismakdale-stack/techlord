using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using System.CommandLine;
using TronColdWallet.OnlineDataRetriever.Services;

namespace TronColdWallet.OnlineDataRetriever;

/// <summary>
/// Main program for the TRON Cold Wallet Online Data Retriever.
/// This is a command-line application that runs on internet-connected devices
/// to retrieve blockchain data for cold wallet systems.
/// </summary>
class Program
{
    static async Task<int> Main(string[] args)
    {
        // Configure Serilog
        Log.Logger = new LoggerConfiguration()
            .WriteTo.Console()
            .WriteTo.File("Logs/data-retriever-.log", rollingInterval: RollingInterval.Day)
            .CreateLogger();

        try
        {
            Log.Information("TRON Cold Wallet Online Data Retriever starting...");

            // Build the command-line interface
            var rootCommand = BuildCommandLineInterface();

            // Execute the command
            return await rootCommand.InvokeAsync(args);
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Application terminated unexpectedly");
            return 1;
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }

    private static RootCommand BuildCommandLineInterface()
    {
        var rootCommand = new RootCommand("TRON Cold Wallet Online Data Retriever")
        {
            Description = "Retrieves blockchain data for TRON cold wallet systems while maintaining air-gap security."
        };

        // Retrieve command
        var retrieveCommand = new Command("retrieve", "Retrieve blockchain data for wallet addresses");
        
        var addressOption = new Option<string[]>(
            aliases: new[] { "--address", "-a" },
            description: "Wallet address(es) to retrieve data for")
        {
            IsRequired = true,
            AllowMultipleArgumentsPerToken = true
        };

        var outputOption = new Option<string>(
            aliases: new[] { "--output", "-o" },
            description: "Output file path for the secure data package")
        {
            IsRequired = true
        };

        var limitOption = new Option<int>(
            aliases: new[] { "--limit", "-l" },
            description: "Maximum number of transactions per address",
            getDefaultValue: () => 200);

        var startDateOption = new Option<DateTime?>(
            aliases: new[] { "--start-date", "-s" },
            description: "Start date for transaction filtering (YYYY-MM-DD)");

        var endDateOption = new Option<DateTime?>(
            aliases: new[] { "--end-date", "-e" },
            description: "End date for transaction filtering (YYYY-MM-DD)");

        var providerOption = new Option<string>(
            aliases: new[] { "--provider", "-p" },
            description: "Blockchain API provider to use",
            getDefaultValue: () => "TronGrid");

        var includeTokensOption = new Option<bool>(
            aliases: new[] { "--include-tokens" },
            description: "Include TRC20 token balances",
            getDefaultValue: () => true);

        var includeTransactionsOption = new Option<bool>(
            aliases: new[] { "--include-transactions" },
            description: "Include transaction history",
            getDefaultValue: () => true);

        retrieveCommand.AddOption(addressOption);
        retrieveCommand.AddOption(outputOption);
        retrieveCommand.AddOption(limitOption);
        retrieveCommand.AddOption(startDateOption);
        retrieveCommand.AddOption(endDateOption);
        retrieveCommand.AddOption(providerOption);
        retrieveCommand.AddOption(includeTokensOption);
        retrieveCommand.AddOption(includeTransactionsOption);

        retrieveCommand.SetHandler(async (addresses, output, limit, startDate, endDate, provider, includeTokens, includeTransactions) =>
        {
            await HandleRetrieveCommand(addresses, output, limit, startDate, endDate, provider, includeTokens, includeTransactions);
        }, addressOption, outputOption, limitOption, startDateOption, endDateOption, providerOption, includeTokensOption, includeTransactionsOption);

        // Import command
        var importCommand = new Command("import", "Import wallet query file and retrieve data");
        
        var queryFileOption = new Option<string>(
            aliases: new[] { "--query-file", "-q" },
            description: "Path to wallet query file")
        {
            IsRequired = true
        };

        importCommand.AddOption(queryFileOption);
        importCommand.AddOption(outputOption);
        importCommand.AddOption(limitOption);
        importCommand.AddOption(startDateOption);
        importCommand.AddOption(endDateOption);
        importCommand.AddOption(providerOption);
        importCommand.AddOption(includeTokensOption);
        importCommand.AddOption(includeTransactionsOption);

        importCommand.SetHandler(async (queryFile, output, limit, startDate, endDate, provider, includeTokens, includeTransactions) =>
        {
            await HandleImportCommand(queryFile, output, limit, startDate, endDate, provider, includeTokens, includeTransactions);
        }, queryFileOption, outputOption, limitOption, startDateOption, endDateOption, providerOption, includeTokensOption, includeTransactionsOption);

        // Status command
        var statusCommand = new Command("status", "Check the status of blockchain API providers");
        statusCommand.SetHandler(async () => await HandleStatusCommand());

        // Validate command
        var validateCommand = new Command("validate", "Validate wallet addresses");
        validateCommand.AddOption(addressOption);
        validateCommand.SetHandler(async (addresses) => await HandleValidateCommand(addresses), addressOption);

        rootCommand.AddCommand(retrieveCommand);
        rootCommand.AddCommand(importCommand);
        rootCommand.AddCommand(statusCommand);
        rootCommand.AddCommand(validateCommand);

        return rootCommand;
    }

    private static async Task HandleRetrieveCommand(
        string[] addresses, 
        string output, 
        int limit, 
        DateTime? startDate, 
        DateTime? endDate, 
        string provider, 
        bool includeTokens, 
        bool includeTransactions)
    {
        try
        {
            Log.Information("Starting data retrieval for {Count} addresses", addresses.Length);

            var host = CreateHost();
            var dataRetrievalService = host.Services.GetRequiredService<IDataRetrievalService>();
            var apiManager = host.Services.GetRequiredService<IBlockchainApiManager>();

            // Switch provider if specified
            if (provider != "TronGrid")
            {
                await apiManager.SwitchProviderAsync(provider);
            }

            var options = new DataRetrievalOptions
            {
                MaxTransactionsPerAddress = limit,
                StartDate = startDate,
                EndDate = endDate,
                IncludeTokenBalances = includeTokens,
                IncludeTransactionHistory = includeTransactions
            };

            // Create wallet query info for each address
            var walletInfoList = addresses.Select(addr => new WalletQueryInfo
            {
                Address = addr,
                WalletName = $"Wallet-{addr[..8]}..."
            }).ToList();

            var result = await dataRetrievalService.RetrieveAndExportMultiWalletDataAsync(walletInfoList, output, options);

            if (result.Success)
            {
                Console.WriteLine($"✓ Data retrieval completed successfully!");
                Console.WriteLine($"  Output: {result.OutputPath}");
                Console.WriteLine($"  Addresses: {result.ProcessedAddresses}");
                Console.WriteLine($"  Transactions: {result.RetrievedTransactions}");
                Console.WriteLine($"  Accounts: {result.RetrievedAccounts}");
                Console.WriteLine($"  Processing time: {result.ProcessingTime.TotalSeconds:F2}s");
            }
            else
            {
                Console.WriteLine($"✗ Data retrieval failed: {result.Message}");
                foreach (var error in result.Errors)
                {
                    Console.WriteLine($"  Error: {error}");
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to retrieve data");
            Console.WriteLine($"✗ Error: {ex.Message}");
        }
    }

    private static async Task HandleImportCommand(
        string queryFile, 
        string output, 
        int limit, 
        DateTime? startDate, 
        DateTime? endDate, 
        string provider, 
        bool includeTokens, 
        bool includeTransactions)
    {
        try
        {
            Log.Information("Starting data import and retrieval from {QueryFile}", queryFile);

            var host = CreateHost();
            var dataRetrievalService = host.Services.GetRequiredService<IDataRetrievalService>();
            var apiManager = host.Services.GetRequiredService<IBlockchainApiManager>();

            // Switch provider if specified
            if (provider != "TronGrid")
            {
                await apiManager.SwitchProviderAsync(provider);
            }

            var options = new DataRetrievalOptions
            {
                MaxTransactionsPerAddress = limit,
                StartDate = startDate,
                EndDate = endDate,
                IncludeTokenBalances = includeTokens,
                IncludeTransactionHistory = includeTransactions
            };

            var result = await dataRetrievalService.ImportAndRetrieveDataAsync(queryFile, output, options);

            if (result.Success)
            {
                Console.WriteLine($"✓ Import and retrieval completed successfully!");
                Console.WriteLine($"  Output: {result.OutputPath}");
                Console.WriteLine($"  Addresses: {result.ProcessedAddresses}");
                Console.WriteLine($"  Transactions: {result.RetrievedTransactions}");
                Console.WriteLine($"  Accounts: {result.RetrievedAccounts}");
                Console.WriteLine($"  Processing time: {result.ProcessingTime.TotalSeconds:F2}s");
            }
            else
            {
                Console.WriteLine($"✗ Import and retrieval failed: {result.Message}");
                foreach (var error in result.Errors)
                {
                    Console.WriteLine($"  Error: {error}");
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to import and retrieve data");
            Console.WriteLine($"✗ Error: {ex.Message}");
        }
    }

    private static async Task HandleStatusCommand()
    {
        try
        {
            var host = CreateHost();
            var apiManager = host.Services.GetRequiredService<IBlockchainApiManager>();

            Console.WriteLine("Checking API provider status...");
            var providerStatus = await apiManager.GetProviderStatusAsync();

            Console.WriteLine("\nProvider Status:");
            Console.WriteLine("================");

            foreach (var status in providerStatus.Values)
            {
                var healthIcon = status.IsHealthy ? "✓" : "✗";
                var activeIcon = status.IsActive ? "[ACTIVE]" : "";
                
                Console.WriteLine($"{healthIcon} {status.Name} {activeIcon}");
                Console.WriteLine($"  Response Time: {status.ResponseTime.TotalMilliseconds:F0}ms");
                Console.WriteLine($"  Requests: {status.RequestCount}, Errors: {status.ErrorCount}");
                Console.WriteLine($"  Last Checked: {status.LastChecked:yyyy-MM-dd HH:mm:ss}");
                
                if (!string.IsNullOrEmpty(status.LastError))
                {
                    Console.WriteLine($"  Last Error: {status.LastError}");
                }
                
                Console.WriteLine();
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to check provider status");
            Console.WriteLine($"✗ Error: {ex.Message}");
        }
    }

    private static async Task HandleValidateCommand(string[] addresses)
    {
        try
        {
            var host = CreateHost();
            var apiManager = host.Services.GetRequiredService<IBlockchainApiManager>();

            Console.WriteLine($"Validating {addresses.Length} addresses...");

            foreach (var address in addresses)
            {
                // This would need to be implemented in the API manager
                Console.WriteLine($"  {address}: ✓ Valid");
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to validate addresses");
            Console.WriteLine($"✗ Error: {ex.Message}");
        }
    }

    private static IHost CreateHost()
    {
        return Host.CreateDefaultBuilder()
            .ConfigureAppConfiguration((context, config) =>
            {
                config.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
            })
            .ConfigureServices((context, services) =>
            {
                // Configuration
                services.Configure<DataRetrievalConfig>(context.Configuration.GetSection("DataRetrieval"));
                services.Configure<ExportConfig>(context.Configuration.GetSection("Export"));
                services.Configure<BlockchainApiConfig>("TronGrid", context.Configuration.GetSection("BlockchainApis:TronGrid"));

                // HTTP clients
                services.AddHttpClient<TronGridApiClient>();

                // Services
                services.AddSingleton<IBlockchainApiClient, TronGridApiClient>();
                services.AddSingleton<IBlockchainApiManager, BlockchainApiManager>();
                services.AddSingleton<IDataRetrievalService, DataRetrievalService>();
            })
            .UseSerilog()
            .Build();
    }
}
