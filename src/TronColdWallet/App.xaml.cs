#nullable enable
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using TronColdWallet.Core.Services;
using TronColdWallet.Services;
using TronColdWallet.ViewModels;
using TronColdWallet.Views;

namespace TronColdWallet;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    private IHost? _host;

    protected override void OnStartup(StartupEventArgs e)
    {
        try
        {
            // Configure logging
            ConfigureLogging();
            Log.Information("Logging configured successfully");

            // Hook global exception handlers early
            HookGlobalExceptionHandlers();

            // Build host with dependency injection
            _host = CreateHostBuilder().Build();
            Log.Information("Host built successfully");

            // Start the host
            _host.Start();
            Log.Information("Host started successfully");

            // Show main window
            var mainWindow = _host.Services.GetRequiredService<MainWindow>();
            Log.Information("MainWindow service resolved successfully");

            mainWindow.Show();
            Log.Information("MainWindow shown successfully");

            base.OnStartup(e);
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Failed to start application");
            MessageBox.Show($"Failed to start application: {ex.Message}", "Startup Error", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Dispose();
        Log.CloseAndFlush();
        base.OnExit(e);
    }

    private static IHostBuilder CreateHostBuilder()
    {
        return Host.CreateDefaultBuilder()
            .ConfigureAppConfiguration((context, config) =>
            {
                // Set base path to the application directory
                var appDirectory = AppDomain.CurrentDomain.BaseDirectory;
                config.SetBasePath(appDirectory);
                config.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
            })
            .ConfigureServices((context, services) =>
            {
                // Configuration
                services.Configure<AppSettings>(context.Configuration.GetSection("Application"));
                services.Configure<SecuritySettings>(context.Configuration.GetSection("Security"));
                services.Configure<TronSettings>(context.Configuration.GetSection("TRON"));

                // Core Services
                services.AddSingleton<IFileService, FileService>();
                services.AddSingleton<ISecurityService, SecurityService>();
                services.AddSingleton<IBalanceService, BalanceService>();
                services.AddSingleton<ITransactionImportService, TransactionImportService>();
                services.AddSingleton<IWalletService, WalletService>();
                services.AddSingleton<ITransactionService, TransactionService>();
                services.AddSingleton<IDialogService, DialogService>();
                services.AddSingleton<ISecureDataBridgeService, SecureDataBridgeService>();
                services.AddSingleton<ITransactionHistoryManager, TransactionHistoryManager>();
                services.AddSingleton<ISecurityValidationService, SecurityValidationService>();

                // Import Services
                services.AddSingleton<WalletImportService>();
                services.AddSingleton<WalletDataIntegrationService>();
                services.AddSingleton<ImportValidationService>();
                services.AddSingleton<WalletDataService>();

                // ViewModels
                services.AddTransient<MainWindowViewModel>();
                services.AddTransient<WalletCreationViewModel>();
                services.AddTransient<WalletManagementViewModel>();
                services.AddTransient<TransactionViewModel>();
                services.AddTransient<SettingsViewModel>();
                services.AddTransient<DataImportViewModel>();

                // Views
                services.AddTransient<MainWindow>();
                services.AddTransient<WalletCreationWindow>();
                services.AddTransient<WalletManagementView>();
                services.AddTransient<TransactionView>();
                services.AddTransient<TransactionWindow>();
                services.AddTransient<SettingsView>();
                services.AddTransient<SettingsWindow>();
                services.AddTransient<DataImportView>();
            })
            .UseSerilog();
    }

    private static void ConfigureLogging()
    {
        // Use base directory of the executable to avoid issues when current working directory differs
        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        var logDirectory = Path.Combine(baseDir, "Logs");
        Directory.CreateDirectory(logDirectory);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .WriteTo.File(
                path: Path.Combine(logDirectory, "tron-cold-wallet-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 10,
                fileSizeLimitBytes: 10 * 1024 * 1024, // 10MB
                shared: true,
                flushToDiskInterval: TimeSpan.FromSeconds(1),
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
            .WriteTo.Console(outputTemplate: "{Timestamp:HH:mm:ss} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
            .CreateLogger();
    }

    private static void HookGlobalExceptionHandlers()
    {
        // UI thread exceptions
        Current.DispatcherUnhandledException += (s, e) =>
        {
            try { Log.Fatal(e.Exception, "DispatcherUnhandledException"); } catch { }
            e.Handled = false; // allow default WPF crash behavior, but we have the log
        };

        // Non-UI thread exceptions
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
        {
            try { Log.Fatal(e.ExceptionObject as Exception, "AppDomain.UnhandledException"); } catch { }
        };

        // Unobserved task exceptions
        TaskScheduler.UnobservedTaskException += (s, e) =>
        {
            try { Log.Fatal(e.Exception, "TaskScheduler.UnobservedTaskException"); } catch { }
            // Do not set e.SetObserved() here; let it crash in dev to surface issues. Logs will contain details.
        };
    }
}

/// <summary>
/// Application settings configuration.
/// </summary>
public class AppSettings
{
    public string Name { get; set; } = "TRON Cold Wallet";
    public string Version { get; set; } = "1.0.0";
    public string DataDirectory { get; set; } = "Data";
    public string LogDirectory { get; set; } = "Logs";
    public int MaxLogFiles { get; set; } = 10;
    public int MaxLogFileSizeMB { get; set; } = 10;
}

/// <summary>
/// Security settings configuration.
/// </summary>
public class SecuritySettings
{
    public int KeyDerivationIterations { get; set; } = 100000;
    public int SaltSize { get; set; } = 32;
    public int KeySize { get; set; } = 32;
    public int SecureMemoryTimeout { get; set; } = 300;
}

/// <summary>
/// TRON blockchain settings configuration.
/// </summary>
public class TronSettings
{
    public string NetworkType { get; set; } = "Mainnet";
    public string TRC20_USDT_ContractAddress { get; set; } = "TR7NHqjeKQxGTCi8q8ZY4pL8otSzgjLj6t";
    public long DefaultGasLimit { get; set; } = 100000;
    public long DefaultFeeLimit { get; set; } = 100000000;
}
