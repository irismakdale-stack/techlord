#nullable enable
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Microsoft.Extensions.Logging;
using TronColdWallet.Helpers;
using TronColdWallet.Services;
using TronColdWallet.Models;

namespace TronColdWallet.ViewModels;

/// <summary>
/// ViewModel for wallet management functionality.
/// </summary>
public class WalletManagementViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly IWalletService _walletService;
    private readonly IBalanceService _balanceService;
    private readonly IDialogService _dialogService;
    private readonly ILogger<WalletManagementViewModel> _logger;

    private bool _hasWallet;
    private bool _isWalletUnlocked;
    private string? _walletAddress;
    private string _password = "";
    private bool _isLoading;
    private string _walletStatusText = "No wallet found";
    private decimal _trxBalance = 0;
    private decimal _usdtBalance = 0;
    private DateTime? _walletCreatedDate;

    public WalletManagementViewModel(
        IWalletService walletService,
        IBalanceService balanceService,
        IDialogService dialogService,
        ILogger<WalletManagementViewModel> logger)
    {
        _walletService = walletService ?? throw new ArgumentNullException(nameof(walletService));
        _balanceService = balanceService ?? throw new ArgumentNullException(nameof(balanceService));
        _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        InitializeCommands();
        SubscribeToBalanceUpdates();
        _ = LoadWalletStatusAsync(); // Fire and forget - intentional
    }

    #region Properties

    public bool HasWallet
    {
        get => _hasWallet;
        set => SetProperty(ref _hasWallet, value);
    }

    public bool IsWalletUnlocked
    {
        get => _isWalletUnlocked;
        set => SetProperty(ref _isWalletUnlocked, value);
    }

    public string? WalletAddress
    {
        get => _walletAddress;
        set => SetProperty(ref _walletAddress, value);
    }

    public string Password
    {
        get => _password;
        set => SetProperty(ref _password, value);
    }

    public bool IsLoading
    {
        get => _isLoading;
        set => SetProperty(ref _isLoading, value);
    }

    public string WalletStatusText
    {
        get => _walletStatusText;
        set => SetProperty(ref _walletStatusText, value);
    }

    public decimal TrxBalance
    {
        get => _trxBalance;
        set => SetProperty(ref _trxBalance, value);
    }

    public decimal UsdtBalance
    {
        get => _usdtBalance;
        set => SetProperty(ref _usdtBalance, value);
    }

    public string WalletCreatedDate
    {
        get => _walletCreatedDate?.ToString("yyyy-MM-dd HH:mm") ?? "Unknown";
    }

    #endregion

    #region Commands

    public ICommand CreateWalletCommand { get; private set; } = null!;
    public ICommand ImportWalletCommand { get; private set; } = null!;
    public ICommand UnlockWalletCommand { get; private set; } = null!;
    public ICommand LockWalletCommand { get; private set; } = null!;
    public ICommand ExportWalletCommand { get; private set; } = null!;
    public ICommand DeleteWalletCommand { get; private set; } = null!;
    public ICommand ChangePasswordCommand { get; private set; } = null!;
    public ICommand ImportBalanceCommand { get; private set; } = null!;
    public ICommand ExportBalanceCommand { get; private set; } = null!;
    public ICommand RefreshBalanceCommand { get; private set; } = null!;

    #endregion

    #region Initialization

    private void InitializeCommands()
    {
        CreateWalletCommand = new RelayCommand(async () => await CreateWallet(), () => !HasWallet && !IsLoading);
        ImportWalletCommand = new RelayCommand(async () => await ImportWallet(), () => !HasWallet && !IsLoading);
        UnlockWalletCommand = new RelayCommand(async () => await UnlockWallet(), () => HasWallet && !IsWalletUnlocked && !IsLoading);
        LockWalletCommand = new RelayCommand(async () => await LockWallet(), () => IsWalletUnlocked && !IsLoading);
        ExportWalletCommand = new RelayCommand(async () => await ExportWallet(), () => IsWalletUnlocked && !IsLoading);
        DeleteWalletCommand = new RelayCommand(async () => await DeleteWallet(), () => HasWallet && !IsLoading);
        ChangePasswordCommand = new RelayCommand(async () => await ChangePassword(), () => IsWalletUnlocked && !IsLoading);
        ImportBalanceCommand = new RelayCommand(async () => await ImportBalance(), () => HasWallet && !IsLoading);
        ExportBalanceCommand = new RelayCommand(async () => await ExportBalance(), () => HasWallet && !IsLoading);
        RefreshBalanceCommand = new RelayCommand(async () => await RefreshBalance(), () => HasWallet && !IsLoading);
    }

    private async Task LoadWalletStatusAsync()
    {
        try
        {
            IsLoading = true;
            HasWallet = await _walletService.HasWalletAsync();
            IsWalletUnlocked = await _walletService.IsWalletUnlockedAsync();

            if (HasWallet)
            {
                WalletAddress = await _walletService.GetWalletAddressAsync();

                // Update status text
                WalletStatusText = IsWalletUnlocked ? "Wallet unlocked and ready" : "Wallet locked";

                // Load balances if wallet is unlocked
                if (IsWalletUnlocked && !string.IsNullOrEmpty(WalletAddress))
                {
                    try
                    {
                        TrxBalance = await _balanceService.GetTrxBalanceAsync(WalletAddress);
                        UsdtBalance = await _balanceService.GetUsdtBalanceAsync(WalletAddress);

                        // Ensure balance file exists for the wallet (creates default if missing)
                        await EnsureBalanceFileExistsAsync();
                    }
                    catch (Exception balanceEx)
                    {
                        _logger.LogWarning(balanceEx, "Failed to load wallet balances");
                        TrxBalance = 0;
                        UsdtBalance = 0;
                    }
                }

                // Load wallet creation date
                try
                {
                    _walletCreatedDate = await _walletService.GetWalletCreationDateAsync();
                    OnPropertyChanged(nameof(WalletCreatedDate));
                }
                catch (Exception dateEx)
                {
                    _logger.LogWarning(dateEx, "Failed to load wallet creation date");
                    _walletCreatedDate = null;
                }
            }
            else
            {
                WalletStatusText = "No wallet found";
                WalletAddress = null;
                TrxBalance = 0;
                UsdtBalance = 0;
                _walletCreatedDate = null;
                OnPropertyChanged(nameof(WalletCreatedDate));
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load wallet status");
            WalletStatusText = "Error loading wallet status";
        }
        finally
        {
            IsLoading = false;
        }
    }

    #endregion

    #region Command Implementations

    private async Task CreateWallet()
    {
        try
        {
            var result = await _dialogService.ShowWalletCreationDialogAsync();
            if (result.Success)
            {
                IsLoading = true;
                var wallet = await _walletService.CreateWalletAsync(
                    result.WalletName!, result.Password!, result.UseHdWallet, result.Description);

                await _dialogService.ShowSuccessAsync("Wallet Created", 
                    $"Wallet created successfully!\nAddress: {wallet.Address}");

                await LoadWalletStatusAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create wallet");
            await _dialogService.ShowErrorAsync("Error", $"Failed to create wallet: {ex.Message}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task ImportWallet()
    {
        try
        {
            var result = await _dialogService.ShowWalletImportDialogAsync();
            if (result.Success)
            {
                IsLoading = true;
                
                if (result.ImportType == WalletImportType.Mnemonic)
                {
                    await _walletService.ImportWalletFromMnemonicAsync(
                        result.WalletName!, result.ImportData!, result.Password!, result.Description);
                }
                else if (result.ImportType == WalletImportType.PrivateKey)
                {
                    var privateKeyBytes = Convert.FromHexString(result.ImportData!);
                    await _walletService.ImportWalletFromPrivateKeyAsync(
                        result.WalletName!, privateKeyBytes, result.Password!, result.Description);
                }

                await _dialogService.ShowSuccessAsync("Wallet Imported", "Wallet imported successfully!");
                await LoadWalletStatusAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import wallet");
            await _dialogService.ShowErrorAsync("Error", $"Failed to import wallet: {ex.Message}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task UnlockWallet()
    {
        try
        {
            if (string.IsNullOrEmpty(Password))
            {
                var passwordResult = await _dialogService.ShowPasswordInputAsync("Unlock Wallet", "Enter wallet password:");
                if (!passwordResult.Success)
                    return;
                Password = passwordResult.Password!;
            }

            IsLoading = true;
            var success = await _walletService.UnlockWalletAsync(Password);
            
            if (success)
            {
                await LoadWalletStatusAsync();
                Password = ""; // Clear password
            }
            else
            {
                await _dialogService.ShowErrorAsync("Unlock Failed", "Invalid password or corrupted wallet file.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to unlock wallet");
            await _dialogService.ShowErrorAsync("Error", $"Failed to unlock wallet: {ex.Message}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task LockWallet()
    {
        try
        {
            await _walletService.LockWalletAsync();
            await LoadWalletStatusAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to lock wallet");
            await _dialogService.ShowErrorAsync("Error", $"Failed to lock wallet: {ex.Message}");
        }
    }

    private async Task ExportWallet()
    {
        try
        {
            var filePath = await _dialogService.ShowSaveFileDialogAsync(
                "Export Wallet", "Wallet files (*.json)|*.json|All files (*.*)|*.*", "wallet-backup.json");
            
            if (!string.IsNullOrEmpty(filePath))
            {
                var passwordResult = await _dialogService.ShowPasswordInputAsync(
                    "Export Password", "Enter password for exported wallet:");
                
                if (passwordResult.Success)
                {
                    await _walletService.ExportWalletAsync(filePath, passwordResult.Password!);
                    await _dialogService.ShowSuccessAsync("Export Complete", 
                        $"Wallet exported to: {filePath}");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export wallet");
            await _dialogService.ShowErrorAsync("Error", $"Failed to export wallet: {ex.Message}");
        }
    }

    private async Task DeleteWallet()
    {
        try
        {
            var confirm = await _dialogService.ShowConfirmationAsync(
                "Delete Wallet", 
                "Are you sure you want to permanently delete this wallet?\n\nThis action cannot be undone!");
            
            if (confirm)
            {
                var passwordResult = await _dialogService.ShowPasswordInputAsync(
                    "Confirm Deletion", "Enter wallet password to confirm deletion:");
                
                if (passwordResult.Success)
                {
                    var success = await _walletService.DeleteWalletAsync(passwordResult.Password!);
                    if (success)
                    {
                        await _dialogService.ShowSuccessAsync("Wallet Deleted", "Wallet has been permanently deleted.");
                        await LoadWalletStatusAsync();
                    }
                    else
                    {
                        await _dialogService.ShowErrorAsync("Deletion Failed", "Invalid password or deletion failed.");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete wallet");
            await _dialogService.ShowErrorAsync("Error", $"Failed to delete wallet: {ex.Message}");
        }
    }

    private async Task ChangePassword()
    {
        try
        {
            var currentPasswordResult = await _dialogService.ShowPasswordInputAsync(
                "Change Password", "Enter current password:");
            
            if (currentPasswordResult.Success)
            {
                var newPasswordResult = await _dialogService.ShowPasswordInputAsync(
                    "New Password", "Enter new password:", true);
                
                if (newPasswordResult.Success && newPasswordResult.Password == newPasswordResult.ConfirmPassword)
                {
                    var success = await _walletService.ChangePasswordAsync(
                        currentPasswordResult.Password!, newPasswordResult.Password!);
                    
                    if (success)
                    {
                        await _dialogService.ShowSuccessAsync("Password Changed", 
                            "Wallet password has been changed successfully.");
                    }
                    else
                    {
                        await _dialogService.ShowErrorAsync("Password Change Failed", 
                            "Failed to change password. Please check your current password.");
                    }
                }
                else
                {
                    await _dialogService.ShowErrorAsync("Password Mismatch", 
                        "New passwords do not match.");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to change password");
            await _dialogService.ShowErrorAsync("Error", $"Failed to change password: {ex.Message}");
        }
    }

    #endregion

    #region Private Helper Methods

    private async Task EnsureBalanceFileExistsAsync()
    {
        try
        {
            if (string.IsNullOrEmpty(WalletAddress))
                return;

            // Check if balance data exists by trying to get the last update time
            var lastUpdate = await _balanceService.GetLastBalanceUpdateAsync(WalletAddress);
            if (lastUpdate == null)
            {
                _logger.LogInformation("Creating default balance file for wallet address: {Address}", WalletAddress);

                // Create default balance data with zero balances
                await _balanceService.UpdateBalancesAsync(WalletAddress, 0.0m, 0.0m, isManual: true);

                _logger.LogInformation("Default balance file created successfully");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to ensure balance file exists");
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

    #region Balance Management

    private async Task ImportBalance()
    {
        try
        {
            IsLoading = true;

            var result = await _dialogService.ShowFileDialogAsync("Import Balance Data",
                "JSON files (*.json)|*.json|All files (*.*)|*.*", false);

            if (result.Success && !string.IsNullOrEmpty(result.FilePath))
            {
                var balanceData = await File.ReadAllTextAsync(result.FilePath);
                await _balanceService.ImportBalanceDataAsync(balanceData);
                await LoadWalletStatusAsync();

                await _dialogService.ShowSuccessAsync("Balance Imported",
                    "Balance data has been imported successfully.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import balance data");
            await _dialogService.ShowErrorAsync("Import Failed",
                $"Failed to import balance data: {ex.Message}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task ExportBalance()
    {
        try
        {
            IsLoading = true;

            var result = await _dialogService.ShowFileDialogAsync("Export Balance Data",
                "JSON files (*.json)|*.json", true);

            if (result.Success && !string.IsNullOrEmpty(result.FilePath))
            {
                var balanceData = await _balanceService.ExportBalanceDataAsync(WalletAddress ?? "");
                await File.WriteAllTextAsync(result.FilePath, balanceData);

                await _dialogService.ShowSuccessAsync("Balance Exported",
                    $"Balance data has been exported to:\n{result.FilePath}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export balance data");
            await _dialogService.ShowErrorAsync("Export Failed",
                $"Failed to export balance data: {ex.Message}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task RefreshBalance()
    {
        try
        {
            IsLoading = true;
            await LoadWalletStatusAsync();

            await _dialogService.ShowInfoAsync("Balance Refreshed",
                "Balance information has been refreshed from local storage.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to refresh balance");
            await _dialogService.ShowErrorAsync("Refresh Failed",
                $"Failed to refresh balance: {ex.Message}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void SubscribeToBalanceUpdates()
    {
        try
        {
            _balanceService.BalanceUpdated += OnBalanceUpdated;
            _logger.LogDebug("Subscribed to balance update events");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to subscribe to balance update events");
        }
    }

    private void OnBalanceUpdated(object? sender, BalanceUpdatedEventArgs e)
    {
        try
        {
            // Only update if this is for our current wallet
            if (string.IsNullOrEmpty(WalletAddress) || !string.Equals(e.WalletAddress, WalletAddress, StringComparison.OrdinalIgnoreCase))
                return;

            _logger.LogInformation("Received balance update for wallet {Address}: TRX={TrxBalance}, USDT={UsdtBalance}",
                e.WalletAddress, e.NewTrxBalance, e.NewUsdtBalance);

            // Update balance properties on UI thread
            Application.Current.Dispatcher.Invoke(() =>
            {
                TrxBalance = e.NewTrxBalance;
                UsdtBalance = e.NewUsdtBalance;

                _logger.LogDebug("Updated UI balance display: TRX={TrxBalance}, USDT={UsdtBalance}",
                    TrxBalance, UsdtBalance);
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to handle balance update event");
        }
    }

    public void Dispose()
    {
        try
        {
            _balanceService.BalanceUpdated -= OnBalanceUpdated;
            _logger.LogDebug("Unsubscribed from balance update events");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to unsubscribe from balance update events");
        }
    }

    #endregion
}
