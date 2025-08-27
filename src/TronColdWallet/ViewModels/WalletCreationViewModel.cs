#nullable enable
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Extensions.Logging;
using TronColdWallet.Helpers;
using TronColdWallet.Services;

namespace TronColdWallet.ViewModels;

/// <summary>
/// ViewModel for wallet creation functionality.
/// </summary>
public class WalletCreationViewModel : INotifyPropertyChanged
{
    private readonly IWalletService _walletService;
    private readonly IDialogService _dialogService;
    private readonly ILogger<WalletCreationViewModel> _logger;

    private string _walletName = "My TRON Wallet";
    private string _description = "";
    private string _password = "";
    private string _confirmPassword = "";
    private bool _useHdWallet = true;
    private bool _isCreating;

    public WalletCreationViewModel(
        IWalletService walletService,
        IDialogService dialogService,
        ILogger<WalletCreationViewModel> logger)
    {
        _walletService = walletService ?? throw new ArgumentNullException(nameof(walletService));
        _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        CreateWalletCommand = new RelayCommand(CreateWallet, CanCreateWallet);
        CancelCommand = new RelayCommand(Cancel);
    }

    #region Properties

    public string WalletName
    {
        get => _walletName;
        set => SetProperty(ref _walletName, value);
    }

    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value);
    }

    public string Password
    {
        get => _password;
        set => SetProperty(ref _password, value);
    }

    public string ConfirmPassword
    {
        get => _confirmPassword;
        set => SetProperty(ref _confirmPassword, value);
    }

    public bool UseHdWallet
    {
        get => _useHdWallet;
        set => SetProperty(ref _useHdWallet, value);
    }

    public bool IsCreating
    {
        get => _isCreating;
        set => SetProperty(ref _isCreating, value);
    }

    #endregion

    #region Commands

    public ICommand CreateWalletCommand { get; }
    public ICommand CancelCommand { get; }

    #endregion

    #region Methods

    private bool CanCreateWallet()
    {
        return !IsCreating &&
               !string.IsNullOrWhiteSpace(WalletName) &&
               !string.IsNullOrWhiteSpace(Password) &&
               Password.Length >= 8 &&
               Password == ConfirmPassword;
    }

    private async void CreateWallet()
    {
        try
        {
            IsCreating = true;
            _logger.LogInformation("Creating wallet: {WalletName}", WalletName);

            var wallet = await _walletService.CreateWalletAsync(
                WalletName, Password, UseHdWallet, 
                string.IsNullOrWhiteSpace(Description) ? null : Description);

            await _dialogService.ShowSuccessAsync("Wallet Created", 
                $"Wallet '{WalletName}' has been created successfully!\n\n" +
                $"Address: {wallet.Address}\n\n" +
                "Please make sure to backup your recovery phrase securely.");

            // Close dialog or navigate back
            OnWalletCreated?.Invoke();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create wallet");
            await _dialogService.ShowErrorAsync("Wallet Creation Failed", 
                $"Failed to create wallet: {ex.Message}");
        }
        finally
        {
            IsCreating = false;
        }
    }

    private void Cancel()
    {
        OnCancelled?.Invoke();
    }

    #endregion

    #region Events

    public event Action? OnWalletCreated;
    public event Action? OnCancelled;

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
}
