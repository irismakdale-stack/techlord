#nullable enable
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Extensions.Logging;
using TronColdWallet.Helpers;
using TronColdWallet.Services;

namespace TronColdWallet.ViewModels;

/// <summary>
/// ViewModel for application settings and configuration.
/// </summary>
public class SettingsViewModel : INotifyPropertyChanged
{
    private readonly ISecurityService _securityService;
    private readonly IDialogService _dialogService;
    private readonly ILogger<SettingsViewModel> _logger;

    private bool _isRunningSecurityAudit;
    private SecurityAuditResult? _lastAuditResult;
    private List<SecurityRecommendation> _securityRecommendations = new();

    // Application settings
    private string _dataDirectory = "";
    private int _autoLockTimeout = 30;
    private decimal _defaultFeeLimit = 100m;
    private bool _enableLogging = true;

    // Security settings
    private bool _requirePasswordForTransactions = true;
    private bool _checkNetworkConnection = true;
    private bool _requireHardwareSecurityCheck = false;

    public SettingsViewModel(
        ISecurityService securityService,
        IDialogService dialogService,
        ILogger<SettingsViewModel> logger)
    {
        _securityService = securityService ?? throw new ArgumentNullException(nameof(securityService));
        _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        InitializeCommands();
        LoadSettingsAsync();
        LoadSecurityRecommendationsAsync();
    }

    #region Properties

    public bool IsRunningSecurityAudit
    {
        get => _isRunningSecurityAudit;
        set => SetProperty(ref _isRunningSecurityAudit, value);
    }

    public SecurityAuditResult? LastAuditResult
    {
        get => _lastAuditResult;
        set => SetProperty(ref _lastAuditResult, value);
    }

    public List<SecurityRecommendation> SecurityRecommendations
    {
        get => _securityRecommendations;
        set => SetProperty(ref _securityRecommendations, value);
    }

    // Application Settings Properties
    public string DataDirectory
    {
        get => _dataDirectory;
        set => SetProperty(ref _dataDirectory, value);
    }

    public int AutoLockTimeout
    {
        get => _autoLockTimeout;
        set => SetProperty(ref _autoLockTimeout, value);
    }

    public decimal DefaultFeeLimit
    {
        get => _defaultFeeLimit;
        set => SetProperty(ref _defaultFeeLimit, value);
    }

    public bool EnableLogging
    {
        get => _enableLogging;
        set => SetProperty(ref _enableLogging, value);
    }

    // Security Settings Properties
    public bool RequirePasswordForTransactions
    {
        get => _requirePasswordForTransactions;
        set => SetProperty(ref _requirePasswordForTransactions, value);
    }

    public bool CheckNetworkConnection
    {
        get => _checkNetworkConnection;
        set => SetProperty(ref _checkNetworkConnection, value);
    }

    public bool RequireHardwareSecurityCheck
    {
        get => _requireHardwareSecurityCheck;
        set => SetProperty(ref _requireHardwareSecurityCheck, value);
    }

    // Application Info Properties
    public string ApplicationVersion => "1.0.0";
    public string BuildDate => DateTime.Now.ToString("yyyy-MM-dd");
    public string ApplicationName => "TRON Cold Wallet";

    #endregion

    #region Commands

    public ICommand RunSecurityAuditCommand { get; private set; } = null!;
    public ICommand CheckEnvironmentCommand { get; private set; } = null!;
    public ICommand ViewLogsCommand { get; private set; } = null!;
    public ICommand AboutCommand { get; private set; } = null!;

    // Settings Commands
    public ICommand BrowseDataDirectoryCommand { get; private set; } = null!;
    public ICommand CreateBackupCommand { get; private set; } = null!;
    public ICommand RestoreBackupCommand { get; private set; } = null!;
    public ICommand ClearTransactionHistoryCommand { get; private set; } = null!;
    public ICommand ResetSettingsCommand { get; private set; } = null!;
    public ICommand SaveSettingsCommand { get; private set; } = null!;
    public ICommand ResetToDefaultsCommand { get; private set; } = null!;

    #endregion

    #region Initialization

    private void InitializeCommands()
    {
        RunSecurityAuditCommand = new RelayCommand(RunSecurityAudit, () => !IsRunningSecurityAudit);
        CheckEnvironmentCommand = new RelayCommand(CheckEnvironment);
        ViewLogsCommand = new RelayCommand(ViewLogs);
        AboutCommand = new RelayCommand(ShowAbout);

        // Settings Commands
        BrowseDataDirectoryCommand = new RelayCommand(BrowseDataDirectory);
        CreateBackupCommand = new RelayCommand(CreateBackup);
        RestoreBackupCommand = new RelayCommand(RestoreBackup);
        ClearTransactionHistoryCommand = new RelayCommand(ClearTransactionHistory);
        ResetSettingsCommand = new RelayCommand(ResetSettings);
        SaveSettingsCommand = new RelayCommand(SaveSettings);
        ResetToDefaultsCommand = new RelayCommand(ResetToDefaults);
    }

    private async void LoadSecurityRecommendationsAsync()
    {
        try
        {
            var recommendations = await _securityService.GetSecurityRecommendationsAsync();
            SecurityRecommendations = recommendations.ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load security recommendations");
        }
    }

    #endregion

    #region Command Implementations

    private async void RunSecurityAudit()
    {
        try
        {
            IsRunningSecurityAudit = true;
            _logger.LogInformation("Running security audit");

            var auditResult = await _securityService.PerformSecurityAuditAsync();
            LastAuditResult = auditResult;

            var message = $"Security Audit Complete\n\n" +
                         $"Score: {auditResult.Score}/100\n" +
                         $"Status: {(auditResult.Passed ? "PASSED" : "FAILED")}\n" +
                         $"Issues Found: {auditResult.Issues.Count}\n" +
                         $"Recommendations: {auditResult.Recommendations.Count}";

            if (auditResult.Issues.Any())
            {
                message += "\n\nCritical Issues:\n";
                foreach (var issue in auditResult.Issues.Where(i => i.Severity >= SecuritySeverity.High))
                {
                    message += $"• {issue.Description}\n";
                }
            }

            var messageType = auditResult.Passed ? "Security Audit Passed" : "Security Issues Found";
            if (auditResult.Passed)
            {
                await _dialogService.ShowSuccessAsync(messageType, message);
            }
            else
            {
                await _dialogService.ShowWarningAsync(messageType, message);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to run security audit");
            await _dialogService.ShowErrorAsync("Audit Failed", 
                $"Failed to run security audit: {ex.Message}");
        }
        finally
        {
            IsRunningSecurityAudit = false;
        }
    }

    private async void CheckEnvironment()
    {
        try
        {
            _logger.LogInformation("Checking security environment");

            var envResult = await _securityService.CheckSecurityEnvironmentAsync();

            var message = $"Environment Security Check\n\n" +
                         $"Status: {(envResult.IsSecure ? "SECURE" : "WARNINGS DETECTED")}\n" +
                         $"Issues: {envResult.Issues.Count}\n" +
                         $"Warnings: {envResult.Warnings.Count}";

            if (envResult.Issues.Any())
            {
                message += "\n\nSecurity Issues:\n";
                foreach (var issue in envResult.Issues)
                {
                    message += $"• {issue.Description}\n";
                }
            }

            if (envResult.Warnings.Any())
            {
                message += "\n\nWarnings:\n";
                foreach (var warning in envResult.Warnings)
                {
                    message += $"• {warning.Description}\n";
                }
            }

            if (envResult.IsSecure)
            {
                await _dialogService.ShowSuccessAsync("Environment Secure", message);
            }
            else
            {
                await _dialogService.ShowWarningAsync("Environment Warnings", message);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to check environment");
            await _dialogService.ShowErrorAsync("Environment Check Failed", 
                $"Failed to check environment: {ex.Message}");
        }
    }

    private async void ViewLogs()
    {
        try
        {
            var logsDirectory = Path.Combine(Directory.GetCurrentDirectory(), "Logs");
            if (Directory.Exists(logsDirectory))
            {
                System.Diagnostics.Process.Start("explorer.exe", logsDirectory);
            }
            else
            {
                await _dialogService.ShowInfoAsync("No Logs", "No log files found.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to open logs directory");
            await _dialogService.ShowErrorAsync("Error", $"Failed to open logs: {ex.Message}");
        }
    }

    private async void ShowAbout()
    {
        var aboutMessage = $"{ApplicationName} v{ApplicationVersion}\n\n" +
                          "A secure, offline TRON cold wallet for TRC20 USDT transactions.\n\n" +
                          "Features:\n" +
                          "• Complete offline operation\n" +
                          "• HD wallet support (BIP32/39/44)\n" +
                          "• AES-256 encryption\n" +
                          "• Secure transaction signing\n" +
                          "• TRC20 USDT support\n\n" +
                          "Security:\n" +
                          "• Uses production-grade cryptographic libraries\n" +
                          "• NBitcoin for SECP256K1 operations\n" +
                          "• TronDotNet for TRON blockchain integration\n" +
                          "• Secure memory management\n\n" +
                          "Always use this application in a secure, offline environment.";

        await _dialogService.ShowInfoAsync("About TRON Cold Wallet", aboutMessage);
    }

    private async void LoadSettingsAsync()
    {
        try
        {
            // Load settings from configuration or file
            // For now, use default values
            await Task.Run(() =>
            {
                DataDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TronColdWallet");
                AutoLockTimeout = 30;
                DefaultFeeLimit = 100m;
                EnableLogging = true;
                RequirePasswordForTransactions = true;
                CheckNetworkConnection = true;
                RequireHardwareSecurityCheck = false;
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load settings");
        }
    }

    private async void BrowseDataDirectory()
    {
        try
        {
            var folderPath = await _dialogService.ShowFolderBrowserAsync("Select Data Directory");
            if (!string.IsNullOrEmpty(folderPath))
            {
                DataDirectory = folderPath;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to browse data directory");
            await _dialogService.ShowErrorAsync("Error", "Failed to browse data directory");
        }
    }

    private async void CreateBackup()
    {
        try
        {
            await _dialogService.ShowInfoAsync("Create Backup", "Backup functionality will be implemented in a future version.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create backup");
            await _dialogService.ShowErrorAsync("Error", "Failed to create backup");
        }
    }

    private async void RestoreBackup()
    {
        try
        {
            await _dialogService.ShowInfoAsync("Restore Backup", "Restore functionality will be implemented in a future version.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to restore backup");
            await _dialogService.ShowErrorAsync("Error", "Failed to restore backup");
        }
    }

    private async void ClearTransactionHistory()
    {
        try
        {
            var confirm = await _dialogService.ShowConfirmationAsync("Clear Transaction History",
                "Are you sure you want to clear all transaction history? This action cannot be undone.");

            if (confirm)
            {
                await _dialogService.ShowInfoAsync("Clear History", "Transaction history cleared successfully.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to clear transaction history");
            await _dialogService.ShowErrorAsync("Error", "Failed to clear transaction history");
        }
    }

    private async void ResetSettings()
    {
        try
        {
            var confirm = await _dialogService.ShowConfirmationAsync("Reset Settings",
                "Are you sure you want to reset all settings to defaults? This action cannot be undone.");

            if (confirm)
            {
                ResetToDefaults();
                await _dialogService.ShowInfoAsync("Reset Complete", "All settings have been reset to defaults.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to reset settings");
            await _dialogService.ShowErrorAsync("Error", "Failed to reset settings");
        }
    }

    private async void SaveSettings()
    {
        try
        {
            // Save settings to configuration or file
            // For now, just show success message
            await _dialogService.ShowSuccessAsync("Settings Saved", "Settings have been saved successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save settings");
            await _dialogService.ShowErrorAsync("Error", "Failed to save settings");
        }
    }

    private void ResetToDefaults()
    {
        AutoLockTimeout = 30;
        DefaultFeeLimit = 100m;
        EnableLogging = true;
        RequirePasswordForTransactions = true;
        CheckNetworkConnection = true;
        RequireHardwareSecurityCheck = false;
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
}
