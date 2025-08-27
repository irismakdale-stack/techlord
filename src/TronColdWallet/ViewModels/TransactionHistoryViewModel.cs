using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using TronColdWallet.Core.Models;
using TronColdWallet.Core.Services;
using TronColdWallet.Extensions;
using TronColdWallet.Helpers;
using TronColdWallet.Services;

namespace TronColdWallet.ViewModels;

/// <summary>
/// ViewModel for the comprehensive transaction history management interface.
/// </summary>
public class TransactionHistoryViewModel : INotifyPropertyChanged
{
    private readonly ILogger<TransactionHistoryViewModel> _logger;
    private readonly ITransactionHistoryManager _transactionHistoryManager;
    private readonly ISecureDataBridgeService _secureDataBridgeService;
    private readonly IWalletService _walletService;
    private readonly IDialogService _dialogService;

    private ObservableCollection<TransactionDisplayModel> _transactions = new();
    private TransactionDisplayModel? _selectedTransaction;
    private DateTime? _startDate;
    private DateTime? _endDate;
    private string? _selectedTransactionType;
    private string? _selectedStatus;
    private string _searchText = string.Empty;
    private string _transactionSummary = string.Empty;
    private string _pageInfo = string.Empty;
    private int _currentPage = 1;
    private int _totalPages = 1;
    private int _pageSize = 50;

    public TransactionHistoryViewModel(
        ILogger<TransactionHistoryViewModel> logger,
        ITransactionHistoryManager transactionHistoryManager,
        ISecureDataBridgeService secureDataBridgeService,
        IWalletService walletService,
        IDialogService dialogService)
    {
        _logger = logger;
        _transactionHistoryManager = transactionHistoryManager;
        _secureDataBridgeService = secureDataBridgeService;
        _walletService = walletService;
        _dialogService = dialogService;

        InitializeCommands();
        InitializeData();
    }

    #region Properties

    public ObservableCollection<TransactionDisplayModel> Transactions
    {
        get => _transactions;
        set => SetProperty(ref _transactions, value);
    }

    public TransactionDisplayModel? SelectedTransaction
    {
        get => _selectedTransaction;
        set => SetProperty(ref _selectedTransaction, value);
    }

    public DateTime? StartDate
    {
        get => _startDate;
        set => SetProperty(ref _startDate, value);
    }

    public DateTime? EndDate
    {
        get => _endDate;
        set => SetProperty(ref _endDate, value);
    }

    public string? SelectedTransactionType
    {
        get => _selectedTransactionType;
        set => SetProperty(ref _selectedTransactionType, value);
    }

    public string? SelectedStatus
    {
        get => _selectedStatus;
        set => SetProperty(ref _selectedStatus, value);
    }

    public string SearchText
    {
        get => _searchText;
        set => SetProperty(ref _searchText, value);
    }

    public string TransactionSummary
    {
        get => _transactionSummary;
        set => SetProperty(ref _transactionSummary, value);
    }

    public string PageInfo
    {
        get => _pageInfo;
        set => SetProperty(ref _pageInfo, value);
    }

    public List<string> TransactionTypes { get; } = new()
    {
        "All Types",
        "TransferContract",
        "TriggerSmartContract",
        "FreezeBalanceContract",
        "UnfreezeBalanceContract"
    };

    public List<string> TransactionStatuses { get; } = new()
    {
        "All Statuses",
        "Confirmed",
        "Failed",
        "Pending"
    };

    #endregion

    #region Commands

    public ICommand ImportDataCommand { get; private set; } = null!;
    public ICommand ExportHistoryCommand { get; private set; } = null!;
    public ICommand AnalyzePatternsCommand { get; private set; } = null!;
    public ICommand ApplyFiltersCommand { get; private set; } = null!;
    public ICommand RefreshCommand { get; private set; } = null!;
    public ICommand ViewTransactionDetailsCommand { get; private set; } = null!;
    public ICommand CopyTransactionIdCommand { get; private set; } = null!;
    public ICommand CopyAddressCommand { get; private set; } = null!;
    public ICommand ExportTransactionCommand { get; private set; } = null!;
    public ICommand CategorizeTransactionCommand { get; private set; } = null!;
    public ICommand FirstPageCommand { get; private set; } = null!;
    public ICommand PreviousPageCommand { get; private set; } = null!;
    public ICommand NextPageCommand { get; private set; } = null!;
    public ICommand LastPageCommand { get; private set; } = null!;

    #endregion

    private void InitializeCommands()
    {
        ImportDataCommand = new AsyncRelayCommand(ImportDataAsync);
        ExportHistoryCommand = new AsyncRelayCommand(ExportHistoryAsync);
        AnalyzePatternsCommand = new AsyncRelayCommand(AnalyzePatternsAsync);
        ApplyFiltersCommand = new AsyncRelayCommand(ApplyFiltersAsync);
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        ViewTransactionDetailsCommand = new RelayCommand(ViewTransactionDetails, () => SelectedTransaction != null);
        CopyTransactionIdCommand = new RelayCommand(CopyTransactionId, () => SelectedTransaction != null);
        CopyAddressCommand = new RelayCommand(CopyAddress, () => SelectedTransaction != null);
        ExportTransactionCommand = new AsyncRelayCommand(ExportTransactionAsync, () => SelectedTransaction != null);
        CategorizeTransactionCommand = new AsyncRelayCommand(CategorizeTransactionAsync, () => SelectedTransaction != null);
        FirstPageCommand = new RelayCommand(GoToFirstPage, () => _currentPage > 1);
        PreviousPageCommand = new RelayCommand(GoToPreviousPage, () => _currentPage > 1);
        NextPageCommand = new RelayCommand(GoToNextPage, () => _currentPage < _totalPages);
        LastPageCommand = new RelayCommand(GoToLastPage, () => _currentPage < _totalPages);
    }

    private async void InitializeData()
    {
        try
        {
            await LoadTransactionsAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize transaction history data");
            await _dialogService.ShowErrorAsync("Failed to load transaction history", ex.Message);
        }
    }

    private async Task LoadTransactionsAsync()
    {
        try
        {
            var wallet = await _walletService.GetCurrentWalletAsync();
            if (wallet == null)
            {
                TransactionSummary = "No wallet selected";
                return;
            }

            var options = new TransactionQueryOptions
            {
                StartDate = StartDate,
                EndDate = EndDate,
                Limit = _pageSize,
                Offset = (_currentPage - 1) * _pageSize
            };

            // Apply type filter
            if (!string.IsNullOrEmpty(SelectedTransactionType) && SelectedTransactionType != "All Types")
            {
                if (Enum.TryParse<TransactionType>(SelectedTransactionType, out var type))
                {
                    options.TransactionType = type;
                }
            }

            // Apply status filter
            if (!string.IsNullOrEmpty(SelectedStatus) && SelectedStatus != "All Statuses")
            {
                if (Enum.TryParse<TransactionStatus>(SelectedStatus, out var status))
                {
                    options.Status = status;
                }
            }

            var result = await _transactionHistoryManager.GetTransactionHistoryAsync(wallet.Address, options);

            // Convert to ViewModels
            var transactionVMs = result.Transactions.Select(t => new TransactionDisplayModel(t)).ToList();

            // Apply search filter if specified
            if (!string.IsNullOrEmpty(SearchText))
            {
                transactionVMs = transactionVMs.Where(t =>
                    t.TxId.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                    t.FromAddress.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                    t.ToAddress.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                    (t.Memo?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false)
                ).ToList();
            }

            Transactions = new ObservableCollection<TransactionDisplayModel>(transactionVMs);

            // Update summary
            UpdateTransactionSummary(result.Summary, result.FilteredCount, result.TotalCount);

            // Update pagination
            _totalPages = Math.Max(1, (int)Math.Ceiling((double)result.FilteredCount / _pageSize));
            UpdatePageInfo();

            _logger.LogInformation("Loaded {Count} transactions for page {Page}", Transactions.Count, _currentPage);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load transactions");
            await _dialogService.ShowErrorAsync("Failed to load transactions", ex.Message);
        }
    }

    private void UpdateTransactionSummary(TransactionSummary summary, int filteredCount, int totalCount)
    {
        TransactionSummary = $"Showing {filteredCount} of {totalCount} transactions | " +
                           $"Incoming: {summary.IncomingCount} ({summary.TotalIncoming:F2} TRX) | " +
                           $"Outgoing: {summary.OutgoingCount} ({summary.TotalOutgoing:F2} TRX) | " +
                           $"Net: {summary.NetAmount:F2} TRX | " +
                           $"Total Fees: {summary.TotalFees:F2} TRX";
    }

    private void UpdatePageInfo()
    {
        PageInfo = $"Page {_currentPage} of {_totalPages}";
    }

    private async Task ImportDataAsync()
    {
        try
        {
            // Open data import dialog/view
            await _dialogService.ShowInfoAsync("Data Import", "Opening data import interface...");
            // This would typically open a separate dialog or navigate to the import view
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to open data import");
            await _dialogService.ShowErrorAsync("Import Error", ex.Message);
        }
    }

    private async Task ExportHistoryAsync()
    {
        try
        {
            var wallet = await _walletService.GetCurrentWalletAsync();
            if (wallet == null) return;

            var exportOptions = new TransactionExportOptions
            {
                Format = TransactionExportFormat.Csv,
                IncludeHeaders = true,
                StartDate = StartDate,
                EndDate = EndDate
            };

            // This would be implemented in the transaction history manager
            // var result = await _transactionHistoryManager.ExportTransactionHistoryAsync(wallet.Address, exportOptions);
            
            await _dialogService.ShowInfoAsync("Export", "Transaction history export functionality will be available in the next version.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export transaction history");
            await _dialogService.ShowErrorAsync("Export Error", ex.Message);
        }
    }

    private async Task AnalyzePatternsAsync()
    {
        try
        {
            var wallet = await _walletService.GetCurrentWalletAsync();
            if (wallet == null) return;

            var analysisOptions = new TransactionAnalysisOptions
            {
                StartDate = StartDate,
                EndDate = EndDate,
                AnalyzePatterns = true,
                AnalyzeFrequency = true,
                AnalyzeAmounts = true,
                AnalyzeCounterparties = true
            };

            var result = await _transactionHistoryManager.AnalyzeTransactionPatternsAsync(wallet.Address, analysisOptions);

            // Show analysis results
            var insights = string.Join("\n", result.Insights);
            var recommendations = string.Join("\n", result.Recommendations);
            var message = $"Analysis Results:\n\nInsights:\n{insights}\n\nRecommendations:\n{recommendations}";

            await _dialogService.ShowInfoAsync("Transaction Pattern Analysis", message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to analyze transaction patterns");
            await _dialogService.ShowErrorAsync("Analysis Error", ex.Message);
        }
    }

    private async Task ApplyFiltersAsync()
    {
        _currentPage = 1; // Reset to first page when applying filters
        await LoadTransactionsAsync();
    }

    private async Task RefreshAsync()
    {
        await LoadTransactionsAsync();
    }

    private void ViewTransactionDetails()
    {
        if (SelectedTransaction == null) return;

        // Open transaction details dialog
        var details = $"Transaction Details:\n\n" +
                     $"ID: {SelectedTransaction.TxId}\n" +
                     $"Type: {SelectedTransaction.Type}\n" +
                     $"From: {SelectedTransaction.FromAddress}\n" +
                     $"To: {SelectedTransaction.ToAddress}\n" +
                     $"Amount: {SelectedTransaction.FormattedAmount}\n" +
                     $"Fee: {SelectedTransaction.FormattedFee}\n" +
                     $"Status: {SelectedTransaction.Status}\n" +
                     $"Date: {SelectedTransaction.FormattedTimestamp}\n" +
                     $"Memo: {SelectedTransaction.Memo ?? "None"}";

        _dialogService.ShowInfoAsync("Transaction Details", details);
    }

    private void CopyTransactionId()
    {
        if (SelectedTransaction == null) return;

        System.Windows.Clipboard.SetText(SelectedTransaction.TxId);
        _dialogService.ShowInfoAsync("Copied", "Transaction ID copied to clipboard");
    }

    private void CopyAddress()
    {
        if (SelectedTransaction == null) return;

        // Copy the "To" address by default, could be made configurable
        System.Windows.Clipboard.SetText(SelectedTransaction.ToAddress);
        _dialogService.ShowInfoAsync("Copied", "Address copied to clipboard");
    }

    private async Task ExportTransactionAsync()
    {
        if (SelectedTransaction == null) return;

        try
        {
            // Export single transaction
            await _dialogService.ShowInfoAsync("Export", "Single transaction export functionality will be available in the next version.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export transaction");
            await _dialogService.ShowErrorAsync("Export Error", ex.Message);
        }
    }

    private async Task CategorizeTransactionAsync()
    {
        if (SelectedTransaction == null) return;

        try
        {
            // Open categorization dialog
            await _dialogService.ShowInfoAsync("Categorize", "Transaction categorization functionality will be available in the next version.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to categorize transaction");
            await _dialogService.ShowErrorAsync("Categorization Error", ex.Message);
        }
    }

    private void GoToFirstPage()
    {
        _currentPage = 1;
        _ = LoadTransactionsAsync();
    }

    private void GoToPreviousPage()
    {
        if (_currentPage > 1)
        {
            _currentPage--;
            _ = LoadTransactionsAsync();
        }
    }

    private void GoToNextPage()
    {
        if (_currentPage < _totalPages)
        {
            _currentPage++;
            _ = LoadTransactionsAsync();
        }
    }

    private void GoToLastPage()
    {
        _currentPage = _totalPages;
        _ = LoadTransactionsAsync();
    }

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

/// <summary>
/// Display model wrapper for TronTransaction to provide UI-friendly properties.
/// </summary>
public class TransactionDisplayModel
{
    private readonly TronTransaction _transaction;

    public TransactionDisplayModel(TronTransaction transaction)
    {
        _transaction = transaction;
    }

    public string TxId => _transaction.TxId;
    public string TxIdShort => _transaction.TxId.Length > 16 ? $"{_transaction.TxId[..8]}...{_transaction.TxId[^8..]}" : _transaction.TxId;
    public TransactionType Type => _transaction.Type;
    public string FromAddress => _transaction.FromAddress;
    public string FromAddressShort => _transaction.FromAddress.Length > 16 ? $"{_transaction.FromAddress[..8]}...{_transaction.FromAddress[^8..]}" : _transaction.FromAddress;
    public string ToAddress => _transaction.ToAddress;
    public string ToAddressShort => _transaction.ToAddress.Length > 16 ? $"{_transaction.ToAddress[..8]}...{_transaction.ToAddress[^8..]}" : _transaction.ToAddress;
    public TransactionStatus Status => _transaction.Status;
    public string? Memo => _transaction.Memo;

    public string FormattedTimestamp => DateTimeOffset.FromUnixTimeMilliseconds(_transaction.Timestamp).ToString("yyyy-MM-dd HH:mm:ss");
    public string FormattedAmount => $"{_transaction.GetAmountInDisplayUnits():F6}";
    public string FormattedFee => $"{_transaction.GetFeeInDisplayUnits():F6}";

    public TronTransaction GetTransaction() => _transaction;
}
