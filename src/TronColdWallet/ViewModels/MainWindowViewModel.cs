#nullable enable
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TronColdWallet.Helpers;
using TronColdWallet.Services;
using TronColdWallet.Views;

namespace TronColdWallet.ViewModels;

/// <summary>
/// Main window view model that manages navigation and overall application state.
/// </summary>
public class MainWindowViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly IWalletService _walletService;
    private readonly IDialogService _dialogService;
    private readonly ILogger<MainWindowViewModel> _logger;
    private readonly IServiceProvider _serviceProvider;

    private object? _currentPage;
    private string _currentPageTitle = "Welcome";
    private string _currentPageDescription = "Secure offline TRON wallet for TRC20 USDT transactions";
    private bool _isLoading;
    private string _loadingMessage = "Loading...";
    private bool _hasWallet;
    private bool _isWalletUnlocked;

    public MainWindowViewModel(
        IWalletService walletService,
        IDialogService dialogService,
        ILogger<MainWindowViewModel> logger,
        IServiceProvider serviceProvider)
    {
        _walletService = walletService ?? throw new ArgumentNullException(nameof(walletService));
        _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));

        // Subscribe to wallet status changes
        _walletService.WalletStatusChanged += OnWalletStatusChanged;

        InitializeCommands();
        InitializeAsync();
    }

    #region Properties

    public object? CurrentPage
    {
        get => _currentPage;
        set => SetProperty(ref _currentPage, value);
    }

    public string CurrentPageTitle
    {
        get => _currentPageTitle;
        set => SetProperty(ref _currentPageTitle, value);
    }

    public string CurrentPageDescription
    {
        get => _currentPageDescription;
        set => SetProperty(ref _currentPageDescription, value);
    }

    public bool IsLoading
    {
        get => _isLoading;
        set => SetProperty(ref _isLoading, value);
    }

    public string LoadingMessage
    {
        get => _loadingMessage;
        set => SetProperty(ref _loadingMessage, value);
    }

    public bool HasWallet
    {
        get => _hasWallet;
        set
        {
            if (SetProperty(ref _hasWallet, value))
            {
                RefreshCommandStates();
            }
        }
    }

    public bool IsWalletUnlocked
    {
        get => _isWalletUnlocked;
        set
        {
            if (SetProperty(ref _isWalletUnlocked, value))
            {
                RefreshCommandStates();
            }
        }
    }

    #endregion

    #region Commands

    public ICommand NavigateToDashboardCommand { get; private set; } = null!;
    public ICommand NavigateToWalletCommand { get; private set; } = null!;
    public ICommand NavigateToTransactionCommand { get; private set; } = null!;
    public ICommand NavigateToSecurityCommand { get; private set; } = null!;
    public ICommand NavigateToImportCommand { get; private set; } = null!;
    public ICommand NavigateToSettingsCommand { get; private set; } = null!;
    public ICommand CreateWalletCommand { get; private set; } = null!;
    public ICommand LockWalletCommand { get; private set; } = null!;
    public ICommand RefreshCommand { get; private set; } = null!;

    #endregion

    #region Initialization

    private void InitializeCommands()
    {
        NavigateToDashboardCommand = new RelayCommand(NavigateToDashboard, () => HasWallet);
        NavigateToWalletCommand = new RelayCommand(NavigateToWallet);
        NavigateToTransactionCommand = new RelayCommand(NavigateToTransaction, () => HasWallet);
        NavigateToSecurityCommand = new RelayCommand(NavigateToSecurity, () => HasWallet);
        NavigateToImportCommand = new RelayCommand(NavigateToImport);
        NavigateToSettingsCommand = new RelayCommand(NavigateToSettings);
        CreateWalletCommand = new RelayCommand(CreateWallet, () => !HasWallet);
        LockWalletCommand = new RelayCommand(LockWallet, () => IsWalletUnlocked);
        RefreshCommand = new RelayCommand(Refresh);
    }

    private async void InitializeAsync()
    {
        try
        {
            IsLoading = true;
            LoadingMessage = "Initializing application...";

            _logger.LogInformation("Initializing main window");

            // Check for existing wallets
            await CheckWalletStatus();

            // Navigate to appropriate initial page
            if (HasWallet)
            {
                NavigateToDashboard();
            }
            else
            {
                NavigateToWallet();
            }

            _logger.LogInformation("Main window initialized successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize main window");
            await _dialogService.ShowErrorAsync("Initialization Error", 
                "Failed to initialize the application. Please check the logs for details.");
        }
        finally
        {
            IsLoading = false;
        }
    }

    #endregion

    #region Command State Management

    /// <summary>
    /// Refreshes the state of all commands to update button enabled/disabled states.
    /// </summary>
    private void RefreshCommandStates()
    {
        try
        {
            // Force command manager to re-evaluate all commands
            CommandManager.InvalidateRequerySuggested();

            // If using RelayCommand with RaiseCanExecuteChanged method, call it for specific commands
            if (NavigateToDashboardCommand is RelayCommand dashboardCmd)
                dashboardCmd.RaiseCanExecuteChanged();
            if (NavigateToTransactionCommand is RelayCommand transactionCmd)
                transactionCmd.RaiseCanExecuteChanged();
            if (NavigateToSecurityCommand is RelayCommand securityCmd)
                securityCmd.RaiseCanExecuteChanged();
            if (CreateWalletCommand is RelayCommand createCmd)
                createCmd.RaiseCanExecuteChanged();
            if (LockWalletCommand is RelayCommand lockCmd)
                lockCmd.RaiseCanExecuteChanged();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to refresh command states");
        }
    }

    #endregion

    #region Navigation

    private void NavigateToDashboard()
    {
        try
        {
            if (!HasWallet) return;

            _logger.LogInformation("Navigating to dashboard");

            CurrentPageTitle = "Dashboard";
            CurrentPageDescription = "Overview of your TRON wallet and recent activity";

            // Create wallet management view for now (dashboard will be implemented later)
            var walletViewModel = _serviceProvider.GetRequiredService<WalletManagementViewModel>();
            var walletView = new WalletManagementView(walletViewModel);
            CurrentPage = walletView;

            _logger.LogInformation("Successfully navigated to dashboard");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to navigate to dashboard");

            // Show error to user
            Application.Current.Dispatcher.BeginInvoke(async () =>
            {
                await _dialogService.ShowErrorAsync("Navigation Error",
                    $"Failed to open dashboard: {ex.Message}");
            });
        }
    }

    private void NavigateToWallet()
    {
        try
        {
            _logger.LogInformation("Navigating to wallet management");

            CurrentPageTitle = "Wallet Management";
            CurrentPageDescription = HasWallet
                ? "Manage your TRON wallet settings and security"
                : "Create or import a TRON wallet to get started";

            var walletViewModel = _serviceProvider.GetRequiredService<WalletManagementViewModel>();
            var walletView = new WalletManagementView(walletViewModel);
            CurrentPage = walletView;

            _logger.LogInformation("Successfully navigated to wallet management");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to navigate to wallet management");

            // Show error to user
            Application.Current.Dispatcher.BeginInvoke(async () =>
            {
                await _dialogService.ShowErrorAsync("Navigation Error",
                    $"Failed to open wallet management: {ex.Message}");
            });
        }
    }

    private void NavigateToTransaction()
    {
        try
        {
            if (!HasWallet) return;

            _logger.LogInformation("Navigating to transactions");

            CurrentPageTitle = "Transactions";
            CurrentPageDescription = "Create and sign USDT transactions offline";

            var transactionViewModel = _serviceProvider.GetRequiredService<TransactionViewModel>();
            var transactionView = new TransactionView(transactionViewModel);
            CurrentPage = transactionView;

            _logger.LogInformation("Successfully navigated to transactions");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to navigate to transactions");

            // Show error to user
            Application.Current.Dispatcher.BeginInvoke(async () =>
            {
                await _dialogService.ShowErrorAsync("Navigation Error",
                    $"Failed to open transactions: {ex.Message}");
            });
        }
    }

    private void NavigateToSecurity()
    {
        try
        {
            if (!HasWallet) return;

            _logger.LogInformation("Navigating to security");

            CurrentPageTitle = "Security";
            CurrentPageDescription = "Manage wallet security settings and backup options";

            // Use settings view for now (security will be implemented later)
            var settingsViewModel = _serviceProvider.GetRequiredService<SettingsViewModel>();
            var settingsView = new SettingsView(settingsViewModel);
            CurrentPage = settingsView;

            _logger.LogInformation("Successfully navigated to security");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to navigate to security");

            // Show error to user
            Application.Current.Dispatcher.BeginInvoke(async () =>
            {
                await _dialogService.ShowErrorAsync("Navigation Error",
                    $"Failed to open security: {ex.Message}");
            });
        }
    }

    private void NavigateToImport()
    {
        try
        {
            _logger.LogInformation("Navigating to data import");

            CurrentPageTitle = "Import Data";
            CurrentPageDescription = "Import blockchain data from sync application";

            var importViewModel = _serviceProvider.GetRequiredService<DataImportViewModel>();
            var importView = new DataImportView(importViewModel);
            CurrentPage = importView;

            _logger.LogInformation("Successfully navigated to data import");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to navigate to data import");

            // Show error to user
            Application.Current.Dispatcher.BeginInvoke(async () =>
            {
                await _dialogService.ShowErrorAsync("Navigation Error",
                    $"Failed to open data import: {ex.Message}");
            });
        }
    }

    private void NavigateToSettings()
    {
        try
        {
            _logger.LogInformation("Navigating to settings");

            CurrentPageTitle = "Settings";
            CurrentPageDescription = "Application preferences and configuration";

            var settingsViewModel = _serviceProvider.GetRequiredService<SettingsViewModel>();
            var settingsView = new SettingsView(settingsViewModel);
            CurrentPage = settingsView;

            _logger.LogInformation("Successfully navigated to settings");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to navigate to settings");

            // Show error to user and fallback to dashboard
            Application.Current.Dispatcher.BeginInvoke(async () =>
            {
                await _dialogService.ShowErrorAsync("Navigation Error",
                    $"Failed to open settings: {ex.Message}");
            });

            // Fallback to dashboard
            NavigateToDashboard();
        }
    }

    #endregion

    #region Wallet Operations

    private async void CreateWallet()
    {
        try
        {
            _logger.LogInformation("Starting wallet creation process");

            // Show wallet creation dialog
            var result = await _dialogService.ShowWalletCreationDialogAsync();

            if (result.Success)
            {
                IsLoading = true;
                LoadingMessage = "Creating wallet...";

                // Actually create the wallet
                var wallet = await _walletService.CreateWalletAsync(
                    result.WalletName!, result.Password!, result.UseHdWallet, result.Description);

                // Update wallet status
                await CheckWalletStatus();
                NavigateToDashboard();

                await _dialogService.ShowSuccessAsync("Wallet Created",
                    $"Wallet '{wallet.Name}' has been created successfully!\n\n" +
                    $"Address: {wallet.Address}\n\n" +
                    "Please make sure to backup your recovery phrase securely.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create wallet");
            await _dialogService.ShowErrorAsync("Wallet Creation Failed",
                $"Failed to create wallet: {ex.Message}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async void LockWallet()
    {
        try
        {
            _logger.LogInformation("Locking wallet");
            
            await _walletService.LockWalletAsync();
            await CheckWalletStatus();
            
            _logger.LogInformation("Wallet locked successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to lock wallet");
            await _dialogService.ShowErrorAsync("Lock Failed", 
                "Failed to lock wallet. Please try again.");
        }
    }

    private async void Refresh()
    {
        try
        {
            IsLoading = true;
            LoadingMessage = "Refreshing...";
            
            await CheckWalletStatus();
            
            _logger.LogInformation("Application state refreshed");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to refresh application state");
        }
        finally
        {
            IsLoading = false;
        }
    }

    #endregion

    #region Helper Methods

    private async Task CheckWalletStatus()
    {
        try
        {
            HasWallet = await _walletService.HasWalletAsync();
            IsWalletUnlocked = HasWallet && await _walletService.IsWalletUnlockedAsync();
            
            _logger.LogDebug("Wallet status: HasWallet={HasWallet}, IsUnlocked={IsUnlocked}", 
                HasWallet, IsWalletUnlocked);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to check wallet status");
            HasWallet = false;
            IsWalletUnlocked = false;
        }
    }

    #endregion

    #region Event Handlers

    private void OnWalletStatusChanged(object? sender, WalletStatusChangedEventArgs e)
    {
        try
        {
            _logger.LogDebug("Wallet status changed: HasWallet={HasWallet}, IsUnlocked={IsUnlocked}",
                e.HasWallet, e.IsUnlocked);

            // Update properties on UI thread
            Application.Current.Dispatcher.Invoke(() =>
            {
                HasWallet = e.HasWallet;
                IsWalletUnlocked = e.IsUnlocked;
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to handle wallet status change");
        }
    }

    #endregion

    #region INotifyPropertyChanged

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    #endregion

    #region IDisposable

    public void Dispose()
    {
        // Unsubscribe from events
        _walletService.WalletStatusChanged -= OnWalletStatusChanged;
    }

    #endregion
}


