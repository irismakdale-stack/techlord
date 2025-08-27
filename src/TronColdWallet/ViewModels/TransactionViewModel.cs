#nullable enable
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Microsoft.Extensions.Logging;
using TronColdWallet.Core.Models;
using TronColdWallet.Helpers;
using TronColdWallet.Services;
using TronColdWallet.Models;
using CoreTransactionType = TronColdWallet.Core.Models.TransactionType;
using UITransactionType = TronColdWallet.Models.TransactionType;

namespace TronColdWallet.ViewModels;

/// <summary>
/// ViewModel for transaction management functionality.
/// </summary>
public class TransactionViewModel : INotifyPropertyChanged
{
    private readonly ITransactionService _transactionService;
    private readonly IWalletService _walletService;
    private readonly IDialogService _dialogService;
    private readonly ILogger<TransactionViewModel> _logger;

    private string _recipientAddress = "";
    private decimal _amount;
    private decimal _feeLimit = 100m;
    private string _memo = "";
    private UITransactionType _transactionType = UITransactionType.USDT;
    private bool _isCreating;
    private bool _isLoading;
    private string _errorMessage = "";
    private TronTransaction? _currentTransaction;
    private List<TronTransaction> _transactionHistory = new();

    public TransactionViewModel(
        ITransactionService transactionService,
        IWalletService walletService,
        IDialogService dialogService,
        ILogger<TransactionViewModel> logger)
    {
        _transactionService = transactionService ?? throw new ArgumentNullException(nameof(transactionService));
        _walletService = walletService ?? throw new ArgumentNullException(nameof(walletService));
        _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        InitializeCommands();

        // Load transaction history asynchronously with proper error handling
        _ = Task.Run(async () =>
        {
            try
            {
                await LoadTransactionHistoryAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load transaction history during initialization");

                // Update UI on main thread
                Application.Current.Dispatcher.Invoke(() =>
                {
                    IsLoading = false;
                    ErrorMessage = "Failed to load transaction history. Please try refreshing.";
                });
            }
        });
    }

    #region Properties

    public string RecipientAddress
    {
        get => _recipientAddress;
        set
        {
            if (SetProperty(ref _recipientAddress, value))
            {
                RefreshCommandStates();
            }
        }
    }

    // Alias for XAML binding compatibility
    public string ToAddress
    {
        get => _recipientAddress;
        set
        {
            if (SetProperty(ref _recipientAddress, value))
            {
                RefreshCommandStates();
            }
        }
    }

    public decimal Amount
    {
        get => _amount;
        set
        {
            if (SetProperty(ref _amount, value))
            {
                RefreshCommandStates();
            }
        }
    }

    public decimal FeeLimit
    {
        get => _feeLimit;
        set => SetProperty(ref _feeLimit, value);
    }

    public string Memo
    {
        get => _memo;
        set => SetProperty(ref _memo, value);
    }

    public UITransactionType TransactionType
    {
        get => _transactionType;
        set
        {
            if (SetProperty(ref _transactionType, value))
            {
                // Update default fee limit based on transaction type
                FeeLimit = value == UITransactionType.USDT ? 100m : 1m;
                OnPropertyChanged(nameof(SelectedTransactionType));
            }
        }
    }

    // For XAML ComboBox binding
    public UITransactionType SelectedTransactionType
    {
        get => _transactionType;
        set => TransactionType = value;
    }

    // Available transaction types for ComboBox
    public List<UITransactionType> TransactionTypes { get; } = new()
    {
        UITransactionType.TRX,
        UITransactionType.USDT
    };

    public bool IsCreating
    {
        get => _isCreating;
        set
        {
            if (SetProperty(ref _isCreating, value))
            {
                RefreshCommandStates();
            }
        }
    }

    public bool IsLoading
    {
        get => _isLoading;
        set => SetProperty(ref _isLoading, value);
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        set => SetProperty(ref _errorMessage, value);
    }

    public TronTransaction? CurrentTransaction
    {
        get => _currentTransaction;
        set
        {
            if (SetProperty(ref _currentTransaction, value))
            {
                OnPropertyChanged(nameof(CurrentTransactionDetails));
                RefreshCommandStates();
            }
        }
    }

    public string CurrentTransactionDetails
    {
        get
        {
            if (CurrentTransaction == null)
                return "No transaction selected";

            var typeText = CurrentTransaction.Type == CoreTransactionType.TriggerSmartContract ? "USDT" : "TRX";
            var amountDisplay = CurrentTransaction.Type == CoreTransactionType.TriggerSmartContract
                ? $"{(decimal)CurrentTransaction.Amount / 1_000_000m:F6}"
                : $"{(decimal)CurrentTransaction.Amount / 1_000_000m:F6}";
            var feeLimitDisplay = $"{(decimal)CurrentTransaction.FeeLimit / 1_000_000m:F6}";
            var timestampDisplay = DateTimeOffset.FromUnixTimeMilliseconds(CurrentTransaction.Timestamp).ToString("yyyy-MM-dd HH:mm");

            return $"To: {CurrentTransaction.ToAddress}\n" +
                   $"Amount: {amountDisplay} {typeText}\n" +
                   $"Fee Limit: {feeLimitDisplay} TRX\n" +
                   $"Status: {CurrentTransaction.Status}\n" +
                   $"Created: {timestampDisplay}";
        }
    }

    public List<TronTransaction> TransactionHistory
    {
        get => _transactionHistory;
        set => SetProperty(ref _transactionHistory, value);
    }

    #endregion

    #region Commands

    public ICommand CreateTransactionCommand { get; private set; } = null!;
    public ICommand SignTransactionCommand { get; private set; } = null!;
    public ICommand ExportTransactionCommand { get; private set; } = null!;
    public ICommand ImportTransactionCommand { get; private set; } = null!;
    public ICommand ImportTransactionHistoryCommand { get; private set; } = null!;
    public ICommand ExportTransactionHistoryCommand { get; private set; } = null!;
    public ICommand AddManualTransactionCommand { get; private set; } = null!;
    public ICommand ClearFormCommand { get; private set; } = null!;
    public ICommand RefreshHistoryCommand { get; private set; } = null!;

    #endregion

    #region Initialization

    private void InitializeCommands()
    {
        CreateTransactionCommand = new AsyncRelayCommand(CreateTransaction, CanCreateTransaction);
        SignTransactionCommand = new AsyncRelayCommand(SignTransaction, CanSignTransaction);
        ExportTransactionCommand = new AsyncRelayCommand(ExportTransaction, CanExportTransaction);
        ImportTransactionCommand = new AsyncRelayCommand(ImportTransaction);
        ImportTransactionHistoryCommand = new AsyncRelayCommand(ImportTransactionHistory);
        ExportTransactionHistoryCommand = new AsyncRelayCommand(ExportTransactionHistory);
        AddManualTransactionCommand = new AsyncRelayCommand(AddManualTransaction);
        ClearFormCommand = new RelayCommand(ClearForm);
        RefreshHistoryCommand = new AsyncRelayCommand(RefreshHistory);
    }

    private async Task LoadTransactionHistoryAsync()
    {
        try
        {
            IsLoading = true;
            ErrorMessage = "";

            var history = await _transactionService.GetTransactionHistoryAsync();
            TransactionHistory = history.OrderByDescending(t => t.Timestamp).ToList();

            _logger.LogInformation("Loaded {Count} transactions", TransactionHistory.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load transaction history");
            ErrorMessage = "Failed to load transaction history. Please try refreshing.";
        }
        finally
        {
            IsLoading = false;
        }
    }

    #endregion

    #region Command Implementations

    private bool CanCreateTransaction()
    {
        return !IsCreating &&
               !string.IsNullOrWhiteSpace(RecipientAddress) &&
               Amount > 0;
    }

    private async Task CreateTransaction()
    {
        try
        {
            IsCreating = true;
            _logger.LogInformation("Creating {Type} transaction for {Amount}", TransactionType, Amount);

            var wallet = await _walletService.GetCurrentWalletAsync();
            if (wallet == null)
            {
                await _dialogService.ShowErrorAsync("Wallet Required", "No wallet is currently unlocked. Please unlock a wallet first.");
                return;
            }

            TronTransaction transaction;
            if (TransactionType == UITransactionType.USDT)
            {
                transaction = await _transactionService.CreateUsdtTransactionAsync(
                    wallet, RecipientAddress, Amount, FeeLimit, string.IsNullOrWhiteSpace(Memo) ? null : Memo);
            }
            else
            {
                transaction = await _transactionService.CreateTrxTransactionAsync(
                    wallet, RecipientAddress, Amount, string.IsNullOrWhiteSpace(Memo) ? null : Memo);
            }

            CurrentTransaction = transaction;
            await LoadTransactionHistoryAsync();

            await _dialogService.ShowSuccessAsync("Transaction Created", 
                $"Transaction created successfully!\n\nTransaction ID: {transaction.TxId}\n\n" +
                "You can now sign this transaction.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create transaction");
            await _dialogService.ShowErrorAsync("Transaction Creation Failed", 
                $"Failed to create transaction: {ex.Message}");
        }
        finally
        {
            IsCreating = false;
        }
    }

    private bool CanSignTransaction()
    {
        return CurrentTransaction != null && !CurrentTransaction.IsSigned && !IsCreating;
    }

    private async Task SignTransaction()
    {
        try
        {
            if (CurrentTransaction == null) return;

            var confirm = await _dialogService.ShowConfirmationAsync(
                "Sign Transaction", 
                $"Are you sure you want to sign this transaction?\n\n" +
                $"To: {CurrentTransaction.ToAddress}\n" +
                $"Amount: {CurrentTransaction.Amount} {(TransactionType == UITransactionType.USDT ? "USDT" : "TRX")}\n" +
                $"Fee Limit: {CurrentTransaction.FeeLimit} TRX");

            if (confirm)
            {
                IsCreating = true;

                var wallet = await _walletService.GetCurrentWalletAsync();
                if (wallet == null)
                {
                    await _dialogService.ShowErrorAsync("Wallet Required", "No wallet is currently unlocked. Please unlock a wallet first.");
                    return;
                }

                var signedTransaction = await _transactionService.SignTransactionAsync(wallet, CurrentTransaction);
                CurrentTransaction = signedTransaction;
                await LoadTransactionHistoryAsync();

                await _dialogService.ShowSuccessAsync("Transaction Signed",
                    "Transaction has been signed successfully!\n\n" +
                    "You can now export it for broadcasting on an online device.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to sign transaction");
            await _dialogService.ShowErrorAsync("Transaction Signing Failed", 
                $"Failed to sign transaction: {ex.Message}");
        }
        finally
        {
            IsCreating = false;
        }
    }

    private bool CanExportTransaction()
    {
        return CurrentTransaction?.IsSigned == true && !IsCreating;
    }

    private async Task ExportTransaction()
    {
        try
        {
            if (CurrentTransaction == null) return;

            var filePath = await _dialogService.ShowSaveFileDialogAsync(
                "Export Signed Transaction", 
                "JSON files (*.json)|*.json|All files (*.*)|*.*", 
                $"transaction-{CurrentTransaction?.TxId?[..8] ?? "unknown"}.json");

            if (!string.IsNullOrEmpty(filePath))
            {
                var exportData = await _transactionService.ExportTransactionAsync(CurrentTransaction!, filePath);
                
                await _dialogService.ShowSuccessAsync("Transaction Exported", 
                    $"Signed transaction exported to:\n{filePath}\n\n" +
                    "Transfer this file to an online device to broadcast the transaction.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export transaction");
            await _dialogService.ShowErrorAsync("Export Failed", 
                $"Failed to export transaction: {ex.Message}");
        }
    }

    private async Task ImportTransaction()
    {
        try
        {
            var filePath = await _dialogService.ShowOpenFileDialogAsync(
                "Import Transaction", 
                "JSON files (*.json)|*.json|All files (*.*)|*.*");

            if (!string.IsNullOrEmpty(filePath))
            {
                var transaction = await _transactionService.ImportTransactionAsync(filePath);
                CurrentTransaction = transaction;
                await LoadTransactionHistoryAsync();

                await _dialogService.ShowSuccessAsync("Transaction Imported", 
                    $"Transaction imported successfully!\n\nTransaction ID: {transaction.TxId}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import transaction");
            await _dialogService.ShowErrorAsync("Import Failed", 
                $"Failed to import transaction: {ex.Message}");
        }
    }

    private void ClearForm()
    {
        RecipientAddress = "";
        Amount = 0;
        Memo = "";
        CurrentTransaction = null;
        FeeLimit = TransactionType == UITransactionType.USDT ? 100m : 1m;
    }

    private async Task RefreshHistory()
    {
        await LoadTransactionHistoryAsync();
    }

    private void RefreshCommandStates()
    {
        try
        {
            // Refresh command states for all commands that have CanExecute logic
            if (CreateTransactionCommand is AsyncRelayCommand createCmd)
                createCmd.RaiseCanExecuteChanged();
            if (SignTransactionCommand is AsyncRelayCommand signCmd)
                signCmd.RaiseCanExecuteChanged();
            if (ExportTransactionCommand is AsyncRelayCommand exportCmd)
                exportCmd.RaiseCanExecuteChanged();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to refresh command states");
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

    #region Enhanced Transaction Management

    private async Task ImportTransactionHistory()
    {
        try
        {
            IsCreating = true;

            var result = await _dialogService.ShowFileDialogAsync("Import Transaction History",
                "JSON files (*.json)|*.json|All files (*.*)|*.*", false);

            if (result.Success && !string.IsNullOrEmpty(result.FilePath))
            {
                // This would require ITransactionImportService to be injected
                // For now, we'll implement basic file reading
                var transactionData = await File.ReadAllTextAsync(result.FilePath);

                // Basic JSON parsing - in production, use ITransactionImportService
                var transactions = System.Text.Json.JsonSerializer.Deserialize<List<TronTransaction>>(transactionData);

                if (transactions != null)
                {
                    foreach (var transaction in transactions)
                    {
                        await _transactionService.SaveTransactionAsync(transaction);
                    }

                    await LoadTransactionHistoryAsync();

                    await _dialogService.ShowSuccessAsync("Import Complete",
                        $"Successfully imported {transactions.Count} transactions.");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import transaction history");
            await _dialogService.ShowErrorAsync("Import Failed",
                $"Failed to import transaction history: {ex.Message}");
        }
        finally
        {
            IsCreating = false;
        }
    }

    private async Task ExportTransactionHistory()
    {
        try
        {
            IsCreating = true;

            var result = await _dialogService.ShowFileDialogAsync("Export Transaction History",
                "JSON files (*.json)|*.json", true);

            if (result.Success && !string.IsNullOrEmpty(result.FilePath))
            {
                var transactions = await _transactionService.GetTransactionHistoryAsync();
                var json = System.Text.Json.JsonSerializer.Serialize(transactions,
                    new System.Text.Json.JsonSerializerOptions { WriteIndented = true });

                await File.WriteAllTextAsync(result.FilePath, json);

                await _dialogService.ShowSuccessAsync("Export Complete",
                    $"Transaction history exported to:\n{result.FilePath}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export transaction history");
            await _dialogService.ShowErrorAsync("Export Failed",
                $"Failed to export transaction history: {ex.Message}");
        }
        finally
        {
            IsCreating = false;
        }
    }

    private async Task AddManualTransaction()
    {
        try
        {
            IsCreating = true;

            // Show dialog to collect manual transaction details
            var result = await _dialogService.ShowInputDialogAsync("Add Manual Transaction",
                "Enter transaction details (JSON format):");

            if (result.Success && !string.IsNullOrEmpty(result.Input))
            {
                var transaction = System.Text.Json.JsonSerializer.Deserialize<TronTransaction>(result.Input);

                if (transaction != null && !string.IsNullOrEmpty(transaction.TxId))
                {
                    transaction.Status = TransactionStatus.Confirmed;
                    await _transactionService.SaveTransactionAsync(transaction);
                    await LoadTransactionHistoryAsync();

                    await _dialogService.ShowSuccessAsync("Transaction Added",
                        $"Manual transaction {transaction.TxId} has been added to history.");
                }
                else
                {
                    await _dialogService.ShowErrorAsync("Invalid Data",
                        "Please provide valid transaction data in JSON format.");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to add manual transaction");
            await _dialogService.ShowErrorAsync("Add Failed",
                $"Failed to add manual transaction: {ex.Message}");
        }
        finally
        {
            IsCreating = false;
        }
    }

    #endregion
}
