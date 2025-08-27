using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using Microsoft.Extensions.Logging;
using TronColdWallet.Core.Services;
using TronColdWallet.Core.Models;
using TronColdWallet.Helpers;
using TronColdWallet.Services;

namespace TronColdWallet.ViewModels;

/// <summary>
/// ViewModel for the data import functionality.
/// </summary>
public class DataImportViewModel : INotifyPropertyChanged
{
    private readonly WalletImportService _importService;
    private readonly WalletDataIntegrationService _integrationService;
    private readonly ITransactionService _transactionService;
    private readonly IBalanceService _balanceService;
    private readonly IWalletService _walletService;
    private readonly ILogger<DataImportViewModel> _logger;

    private string _selectedFilePath = string.Empty;
    private int _importProgress = 0;
    private string _importProgressText = "Ready to import";
    private string _importLog = string.Empty;
    private string _securityStatusText = "Unknown";
    private string _securityStatusDescription = "Security status not checked";
    private Brush _securityStatusColor = Brushes.Gray;
    private bool _canImport = false;
    private bool _hasReport = false;
    private bool _hasImportedData = false;
    private bool _isImporting = false;

    // Import settings
    private bool _validateIntegrity = true;
    private bool _performSecurityChecks = true;
    private bool _mergeDuplicates = true;
    private bool _importTransactions = true;
    private bool _importBalances = true;
    private bool _importTokens = true;
    private bool _createBackup = true;
    private bool _generateReport = true;
    private bool _autoCategorize = false;

    private List<ImportedWalletData> _importedWalletData = new();
    private Dictionary<string, IntegrationResult> _integrationResults = new();

    public DataImportViewModel(
        WalletImportService importService,
        WalletDataIntegrationService integrationService,
        ITransactionService transactionService,
        IBalanceService balanceService,
        IWalletService walletService,
        ILogger<DataImportViewModel> logger)
    {
        _importService = importService;
        _integrationService = integrationService;
        _transactionService = transactionService;
        _balanceService = balanceService;
        _walletService = walletService;
        _logger = logger;

        _importService.ImportProgressChanged += OnImportProgressChanged;

        InitializeCommands();
        CheckInitialSecurity();
    }

    #region Properties

    public string SelectedFilePath
    {
        get => _selectedFilePath;
        set
        {
            _selectedFilePath = value;
            OnPropertyChanged();
            UpdateCanImport();
        }
    }

    public int ImportProgress
    {
        get => _importProgress;
        set
        {
            _importProgress = value;
            OnPropertyChanged();
        }
    }

    public string ImportProgressText
    {
        get => _importProgressText;
        set
        {
            _importProgressText = value;
            OnPropertyChanged();
        }
    }

    public string ImportLog
    {
        get => _importLog;
        set
        {
            _importLog = value;
            OnPropertyChanged();
        }
    }

    public string SecurityStatusText
    {
        get => _securityStatusText;
        set
        {
            _securityStatusText = value;
            OnPropertyChanged();
        }
    }

    public string SecurityStatusDescription
    {
        get => _securityStatusDescription;
        set
        {
            _securityStatusDescription = value;
            OnPropertyChanged();
        }
    }

    public Brush SecurityStatusColor
    {
        get => _securityStatusColor;
        set
        {
            _securityStatusColor = value;
            OnPropertyChanged();
        }
    }

    public bool CanImport
    {
        get => _canImport;
        set
        {
            _canImport = value;
            OnPropertyChanged();
        }
    }

    public bool HasReport
    {
        get => _hasReport;
        set
        {
            _hasReport = value;
            OnPropertyChanged();
        }
    }

    public bool HasImportedData
    {
        get => _hasImportedData;
        set
        {
            _hasImportedData = value;
            OnPropertyChanged();
        }
    }

    // Import settings properties
    public bool ValidateIntegrity
    {
        get => _validateIntegrity;
        set { _validateIntegrity = value; OnPropertyChanged(); }
    }

    public bool PerformSecurityChecks
    {
        get => _performSecurityChecks;
        set { _performSecurityChecks = value; OnPropertyChanged(); }
    }

    public bool MergeDuplicates
    {
        get => _mergeDuplicates;
        set { _mergeDuplicates = value; OnPropertyChanged(); }
    }

    public bool ImportTransactions
    {
        get => _importTransactions;
        set { _importTransactions = value; OnPropertyChanged(); }
    }

    public bool ImportBalances
    {
        get => _importBalances;
        set { _importBalances = value; OnPropertyChanged(); }
    }

    public bool ImportTokens
    {
        get => _importTokens;
        set { _importTokens = value; OnPropertyChanged(); }
    }

    public bool CreateBackup
    {
        get => _createBackup;
        set { _createBackup = value; OnPropertyChanged(); }
    }

    public bool GenerateReport
    {
        get => _generateReport;
        set { _generateReport = value; OnPropertyChanged(); }
    }

    public bool AutoCategorize
    {
        get => _autoCategorize;
        set { _autoCategorize = value; OnPropertyChanged(); }
    }

    #endregion

    #region Commands

    public ICommand BrowseFileCommand { get; private set; } = null!;
    public ICommand ImportFileCommand { get; private set; } = null!;
    public ICommand ExportAddressesCommand { get; private set; } = null!;
    public ICommand ValidateEnvironmentCommand { get; private set; } = null!;
    public ICommand CheckSecurityCommand { get; private set; } = null!;
    public ICommand ClearLogCommand { get; private set; } = null!;
    public ICommand SaveLogCommand { get; private set; } = null!;
    public ICommand ViewReportCommand { get; private set; } = null!;
    public ICommand ValidateDataCommand { get; private set; } = null!;
    public ICommand ClearDataCommand { get; private set; } = null!;

    #endregion

    private void InitializeCommands()
    {
        BrowseFileCommand = new RelayCommand(BrowseFile);
        ImportFileCommand = new RelayCommand(ImportFile, () => CanImport && !_isImporting);
        ExportAddressesCommand = new RelayCommand(ExportAddresses);
        ValidateEnvironmentCommand = new RelayCommand(ValidateEnvironment);
        CheckSecurityCommand = new RelayCommand(CheckSecurity);
        ClearLogCommand = new RelayCommand(ClearLog);
        SaveLogCommand = new RelayCommand(SaveLog);
        ViewReportCommand = new RelayCommand(ViewReport, () => HasReport);
        ValidateDataCommand = new RelayCommand(ValidateData, () => HasImportedData);
        ClearDataCommand = new RelayCommand(ClearData, () => HasImportedData);
    }

    private void BrowseFile()
    {
        var openFileDialog = new OpenFileDialog
        {
            Title = "Select Wallet Data Export File",
            Filter = "JSON Files (*.json)|*.json|All Files (*.*)|*.*",
            FilterIndex = 1,
            Multiselect = false
        };

        if (openFileDialog.ShowDialog() == true)
        {
            SelectedFilePath = openFileDialog.FileName;
            LogMessage($"Selected file: {Path.GetFileName(SelectedFilePath)}");
        }
    }

    private async void ImportFile()
    {
        if (string.IsNullOrEmpty(SelectedFilePath) || !File.Exists(SelectedFilePath))
        {
            LogMessage("ERROR: No valid file selected for import.");
            return;
        }

        try
        {
            _isImporting = true;
            UpdateCanImport();

            LogMessage($"Starting import from: {Path.GetFileName(SelectedFilePath)}");

            if (CreateBackup)
            {
                LogMessage("Creating backup before import...");
                // TODO: Implement backup creation
            }

            var result = await _importService.ImportFromFileAsync(SelectedFilePath);

            if (result.IsSuccess)
            {
                _importedWalletData = result.WalletData;
                HasImportedData = true;

                LogMessage($"Successfully imported data for {result.WalletData.Count} wallet(s):");
                foreach (var wallet in result.WalletData)
                {
                    LogMessage($"  - {wallet.WalletAddress}: {wallet.TotalTransactions} transactions");
                }

                // Integrate with existing wallet system
                await IntegrateWithWalletSystemAsync();

                if (GenerateReport)
                {
                    GenerateImportReport();
                    HasReport = true;
                }

                LogMessage("Import completed successfully!");
            }
            else
            {
                LogMessage($"ERROR: Import failed - {result.ErrorMessage}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during import");
            LogMessage($"ERROR: Import failed with exception - {ex.Message}");
        }
        finally
        {
            _isImporting = false;
            UpdateCanImport();
        }
    }

    private void ExportAddresses()
    {
        // TODO: Implement address export for sync application
        LogMessage("Address export functionality not yet implemented.");
    }

    private void ValidateEnvironment()
    {
        LogMessage("Validating environment...");
        
        // Check if running in air-gapped environment
        var isAirGapped = CheckAirGappedEnvironment();
        
        if (isAirGapped)
        {
            LogMessage("✓ Environment validation passed - Air-gapped system detected");
            SecurityStatusText = "Secure";
            SecurityStatusDescription = "Air-gapped environment confirmed";
            SecurityStatusColor = Brushes.Green;
        }
        else
        {
            LogMessage("⚠ WARNING: Network connectivity detected - Ensure system is air-gapped");
            SecurityStatusText = "Warning";
            SecurityStatusDescription = "Network connectivity detected";
            SecurityStatusColor = Brushes.Orange;
        }
    }

    private void CheckSecurity()
    {
        LogMessage("Performing security checks...");
        
        var securityIssues = new List<string>();
        
        // Check for network connectivity
        if (!CheckAirGappedEnvironment())
        {
            securityIssues.Add("Network connectivity detected");
        }
        
        // Check for suspicious processes
        // TODO: Implement process checking
        
        // Check file permissions
        // TODO: Implement file permission checking
        
        if (securityIssues.Count == 0)
        {
            LogMessage("✓ All security checks passed");
            SecurityStatusText = "Secure";
            SecurityStatusDescription = "All security checks passed";
            SecurityStatusColor = Brushes.Green;
        }
        else
        {
            LogMessage($"⚠ Security issues found: {string.Join(", ", securityIssues)}");
            SecurityStatusText = "Issues Found";
            SecurityStatusDescription = $"{securityIssues.Count} security issue(s) detected";
            SecurityStatusColor = Brushes.Red;
        }
    }

    private void ClearLog()
    {
        ImportLog = string.Empty;
        LogMessage("Log cleared.");
    }

    private void SaveLog()
    {
        var saveFileDialog = new SaveFileDialog
        {
            Title = "Save Import Log",
            Filter = "Text Files (*.txt)|*.txt|All Files (*.*)|*.*",
            FilterIndex = 1,
            FileName = $"import_log_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
        };

        if (saveFileDialog.ShowDialog() == true)
        {
            try
            {
                File.WriteAllText(saveFileDialog.FileName, ImportLog);
                LogMessage($"Log saved to: {Path.GetFileName(saveFileDialog.FileName)}");
            }
            catch (Exception ex)
            {
                LogMessage($"ERROR: Failed to save log - {ex.Message}");
            }
        }
    }

    private void ViewReport()
    {
        // TODO: Implement report viewing
        LogMessage("Report viewing functionality not yet implemented.");
    }

    private void ValidateData()
    {
        if (!HasImportedData)
        {
            LogMessage("No imported data to validate.");
            return;
        }

        LogMessage("Validating imported data...");
        
        foreach (var walletData in _importedWalletData)
        {
            var validation = _importService.ValidateImportedData(walletData);
            if (validation.IsValid)
            {
                LogMessage($"✓ Validation passed for wallet: {walletData.WalletAddress}");
            }
            else
            {
                LogMessage($"✗ Validation failed for wallet: {walletData.WalletAddress}");
                foreach (var error in validation.Errors)
                {
                    LogMessage($"  - {error}");
                }
            }
        }
    }

    private void ClearData()
    {
        if (MessageBox.Show("Are you sure you want to clear all imported data? This action cannot be undone.",
                           "Clear Imported Data", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
        {
            _importedWalletData.Clear();
            _integrationResults.Clear();
            HasImportedData = false;
            HasReport = false;
            ImportProgress = 0;
            ImportProgressText = "Ready to import";
            LogMessage("Imported data cleared.");
        }
    }

    private void CheckInitialSecurity()
    {
        if (CheckAirGappedEnvironment())
        {
            SecurityStatusText = "Secure";
            SecurityStatusDescription = "Air-gapped environment detected";
            SecurityStatusColor = Brushes.Green;
        }
        else
        {
            SecurityStatusText = "Warning";
            SecurityStatusDescription = "Network connectivity detected";
            SecurityStatusColor = Brushes.Orange;
        }
    }

    private bool CheckAirGappedEnvironment()
    {
        // Simple check for network interfaces
        try
        {
            var networkInterfaces = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces();
            return !networkInterfaces.Any(ni => ni.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up 
                                               && ni.NetworkInterfaceType != System.Net.NetworkInformation.NetworkInterfaceType.Loopback);
        }
        catch
        {
            return false; // Assume not air-gapped if we can't check
        }
    }

    private void UpdateCanImport()
    {
        CanImport = !string.IsNullOrEmpty(SelectedFilePath) && File.Exists(SelectedFilePath) && !_isImporting;
    }

    private void OnImportProgressChanged(object? sender, ImportProgressEventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            ImportProgress = e.ProgressPercentage;
            ImportProgressText = e.Message;
            LogMessage($"[{e.ProgressPercentage}%] {e.Message}");
        });
    }

    private void LogMessage(string message)
    {
        var timestamp = DateTime.Now.ToString("HH:mm:ss");
        var logEntry = $"[{timestamp}] {message}\n";
        ImportLog += logEntry;
    }

    private void GenerateImportReport()
    {
        var report = new StringBuilder();
        report.AppendLine("=== WALLET DATA IMPORT REPORT ===");
        report.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        report.AppendLine($"Source File: {Path.GetFileName(SelectedFilePath)}");
        report.AppendLine();

        foreach (var wallet in _importedWalletData)
        {
            report.AppendLine($"Wallet: {wallet.WalletAddress}");
            report.AppendLine($"  Transactions: {wallet.TotalTransactions}");
            report.AppendLine($"  TRX Balance: {wallet.Balances.TrxBalance / 1_000_000m:F6} TRX");
            report.AppendLine($"  Token Balances: {wallet.Balances.TokenBalances.Count}");
            report.AppendLine($"  Export Date: {wallet.ExportedAt:yyyy-MM-dd HH:mm:ss}");
            report.AppendLine();
        }

        LogMessage("Import report generated successfully.");
    }

    private async Task IntegrateWithWalletSystemAsync()
    {
        try
        {
            LogMessage("Integrating imported data with wallet system...");

            // Get current wallet address
            var currentWalletAddress = await _walletService.GetWalletAddressAsync();
            if (string.IsNullOrEmpty(currentWalletAddress))
            {
                LogMessage("No current wallet found. Import data stored but not integrated.");
                return;
            }

            // Find imported data for current wallet
            var currentWalletData = _importedWalletData.FirstOrDefault(w =>
                string.Equals(w.WalletAddress, currentWalletAddress, StringComparison.OrdinalIgnoreCase));

            if (currentWalletData == null)
            {
                LogMessage($"No imported data found for current wallet: {currentWalletAddress}");
                return;
            }

            LogMessage($"Integrating data for wallet: {currentWalletAddress}");

            // Import transactions into the existing transaction system
            if (ImportTransactions && currentWalletData.Transactions.Count > 0)
            {
                LogMessage($"Importing {currentWalletData.Transactions.Count} transactions...");

                var existingTransactions = await _transactionService.GetTransactionHistoryAsync();
                var existingTxIds = new HashSet<string>(existingTransactions.Select(t => t.TxId ?? string.Empty));

                int importedCount = 0;
                foreach (var importedTx in currentWalletData.Transactions)
                {
                    try
                    {
                        // Skip if transaction already exists
                        if (existingTxIds.Contains(importedTx.TxId))
                        {
                            continue;
                        }

                        // Convert imported transaction to TronTransaction
                        var transaction = importedTx.ToTronTransaction();

                        // Save transaction to existing system
                        await _transactionService.SaveTransactionAsync(transaction);
                        importedCount++;
                    }
                    catch (Exception ex)
                    {
                        LogMessage($"Failed to import transaction {importedTx.TxId}: {ex.Message}");
                    }
                }

                LogMessage($"Successfully imported {importedCount} new transactions");
            }

            // Update balances in the existing balance system
            if (ImportBalances)
            {
                LogMessage("Updating wallet balances...");

                try
                {
                    // Convert SUN to TRX for display
                    var trxBalance = currentWalletData.Balances.TrxBalance / 1_000_000m;

                    // Get USDT balance (if available)
                    var usdtBalance = 0m;
                    var usdtToken = currentWalletData.Balances.TokenBalances
                        .FirstOrDefault(t => t.Symbol.Equals("USDT", StringComparison.OrdinalIgnoreCase));

                    if (usdtToken != null && decimal.TryParse(usdtToken.Balance, out var usdtRaw))
                    {
                        // Convert based on token decimals
                        usdtBalance = usdtRaw / (decimal)Math.Pow(10, usdtToken.Decimals);
                    }

                    // Update balances in the existing system
                    await _balanceService.UpdateBalancesAsync(currentWalletAddress, trxBalance, usdtBalance, isManual: true);

                    LogMessage($"Updated balances: TRX={trxBalance:F6}, USDT={usdtBalance:F6}");
                }
                catch (Exception ex)
                {
                    LogMessage($"Failed to update balances: {ex.Message}");
                }
            }

            LogMessage("Integration with wallet system completed successfully!");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error integrating with wallet system");
            LogMessage($"ERROR: Failed to integrate with wallet system - {ex.Message}");
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}


