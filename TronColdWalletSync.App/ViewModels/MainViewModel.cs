using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using TronColdWalletSync.Core.Models;
using TronColdWalletSync.Services;

namespace TronColdWalletSync.App.ViewModels;

/// <summary>
/// Main view model for the TRON Cold Wallet Sync application.
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private readonly WalletSyncService _walletSyncService;
    private readonly DataExportService _dataExportService;
    private readonly ILogger<MainViewModel> _logger;

    [ObservableProperty]
    private string _newWalletAddress = string.Empty;

    [ObservableProperty]
    private string _apiKey = string.Empty;

    [ObservableProperty]
    private bool _isSyncing = false;

    [ObservableProperty]
    private string _statusMessage = "Ready";

    [ObservableProperty]
    private int _syncProgress = 0;

    [ObservableProperty]
    private WalletViewModel? _selectedWallet;

    [ObservableProperty]
    private string _exportPath = string.Empty;

    public ObservableCollection<WalletViewModel> Wallets { get; } = new();
    public ObservableCollection<string> RecentMessages { get; } = new();

    public MainViewModel(
        WalletSyncService walletSyncService, 
        DataExportService dataExportService,
        ILogger<MainViewModel> logger)
    {
        _walletSyncService = walletSyncService;
        _dataExportService = dataExportService;
        _logger = logger;

        // Subscribe to sync events
        _walletSyncService.SyncProgressChanged += OnSyncProgressChanged;
        _walletSyncService.SyncCompleted += OnSyncCompleted;

        // Set default export path
        ExportPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "TronWalletExports");
    }

    [RelayCommand]
    private async Task AddWalletAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(NewWalletAddress))
            {
                AddMessage("Please enter a wallet address");
                return;
            }

            if (!_walletSyncService.ValidateAddress(NewWalletAddress.Trim()))
            {
                AddMessage("Invalid TRON address format");
                return;
            }

            var address = NewWalletAddress.Trim();

            // Check if wallet already exists
            if (Wallets.Any(w => w.Address.Equals(address, StringComparison.OrdinalIgnoreCase)))
            {
                AddMessage("Wallet already added");
                return;
            }

            StatusMessage = "Adding wallet...";

            // Get quick balance to verify address exists
            var balances = await _walletSyncService.GetQuickBalanceAsync(address);

            var walletViewModel = new WalletViewModel
            {
                Address = address,
                Name = $"Wallet {Wallets.Count + 1}",
                TrxBalance = balances.TrxBalanceFormatted,
                TokenCount = balances.TokenBalances.Count,
                LastSync = null,
                Status = "Added"
            };

            Wallets.Add(walletViewModel);
            NewWalletAddress = string.Empty;
            
            AddMessage($"Added wallet: {address[..10]}...");
            StatusMessage = "Ready";

            _logger.LogInformation("Added wallet {Address}", address);
        }
        catch (Exception ex)
        {
            AddMessage($"Failed to add wallet: {ex.Message}");
            StatusMessage = "Error adding wallet";
            _logger.LogError(ex, "Failed to add wallet {Address}", NewWalletAddress);
        }
    }

    [RelayCommand]
    private void RemoveWallet()
    {
        if (SelectedWallet == null) return;

        Wallets.Remove(SelectedWallet);
        AddMessage($"Removed wallet: {SelectedWallet.Address[..10]}...");
        SelectedWallet = null;
    }

    [RelayCommand]
    private async Task SyncSelectedWalletAsync()
    {
        if (SelectedWallet == null || IsSyncing) return;

        try
        {
            IsSyncing = true;
            SelectedWallet.Status = "Syncing...";
            
            var data = await _walletSyncService.SyncWalletAsync(SelectedWallet.Address);
            SelectedWallet.LastSyncData = data;
            SelectedWallet.LastSync = DateTime.Now;
            SelectedWallet.TrxBalance = data.Balances.TrxBalanceFormatted;
            SelectedWallet.TokenCount = data.Balances.TokenBalances.Count;
            SelectedWallet.TransactionCount = data.TotalTransactions;
            SelectedWallet.Status = "Synced";

            AddMessage($"Synced wallet: {SelectedWallet.Address[..10]}... ({data.TotalTransactions} transactions)");
        }
        catch (Exception ex)
        {
            if (SelectedWallet != null)
                SelectedWallet.Status = "Error";
            AddMessage($"Sync failed: {ex.Message}");
            _logger.LogError(ex, "Failed to sync wallet {Address}", SelectedWallet?.Address);
        }
        finally
        {
            IsSyncing = false;
            SyncProgress = 0;
        }
    }

    [RelayCommand]
    private async Task SyncAllWalletsAsync()
    {
        if (!Wallets.Any() || IsSyncing) return;

        try
        {
            IsSyncing = true;
            StatusMessage = "Syncing all wallets...";

            var addresses = Wallets.Select(w => w.Address).ToList();
            var results = await _walletSyncService.SyncMultipleWalletsAsync(addresses, maxConcurrency: 2);

            // Update wallet view models with results
            foreach (var result in results)
            {
                var wallet = Wallets.FirstOrDefault(w => w.Address == result.WalletAddress);
                if (wallet != null)
                {
                    wallet.LastSyncData = result;
                    wallet.LastSync = DateTime.Now;
                    wallet.TrxBalance = result.Balances.TrxBalanceFormatted;
                    wallet.TokenCount = result.Balances.TokenBalances.Count;
                    wallet.TransactionCount = result.TotalTransactions;
                    wallet.Status = "Synced";
                }
            }

            AddMessage($"Synced {results.Count} wallets successfully");
            StatusMessage = "All wallets synced";
        }
        catch (Exception ex)
        {
            AddMessage($"Sync all failed: {ex.Message}");
            StatusMessage = "Sync failed";
            _logger.LogError(ex, "Failed to sync all wallets");
        }
        finally
        {
            IsSyncing = false;
            SyncProgress = 0;
        }
    }

    [RelayCommand]
    private async Task ExportSelectedWalletAsync()
    {
        if (SelectedWallet?.LastSyncData == null)
        {
            AddMessage("Please sync the wallet first");
            return;
        }

        try
        {
            // Ensure export directory exists
            if (!Directory.Exists(ExportPath))
                Directory.CreateDirectory(ExportPath);

            var fileName = _dataExportService.GetSuggestedFileName(SelectedWallet.Address);
            var filePath = Path.Combine(ExportPath, fileName);

            await _dataExportService.ExportToFileAsync(SelectedWallet.LastSyncData, filePath);

            AddMessage($"Exported to: {fileName}");
            StatusMessage = "Export completed";

            _logger.LogInformation("Exported wallet {Address} to {FilePath}", SelectedWallet.Address, filePath);
        }
        catch (Exception ex)
        {
            AddMessage($"Export failed: {ex.Message}");
            StatusMessage = "Export failed";
            _logger.LogError(ex, "Failed to export wallet {Address}", SelectedWallet?.Address);
        }
    }

    [RelayCommand]
    private async Task ExportAllWalletsAsync()
    {
        var syncedWallets = Wallets.Where(w => w.LastSyncData != null).ToList();
        if (!syncedWallets.Any())
        {
            AddMessage("No synced wallets to export");
            return;
        }

        try
        {
            // Ensure export directory exists
            if (!Directory.Exists(ExportPath))
                Directory.CreateDirectory(ExportPath);

            var fileName = $"tron_wallets_combined_{DateTime.UtcNow:yyyyMMdd_HHmmss}.json";
            var filePath = Path.Combine(ExportPath, fileName);

            var walletData = syncedWallets.Select(w => w.LastSyncData!).ToList();
            await _dataExportService.ExportMultipleWalletsAsync(walletData, filePath);

            AddMessage($"Exported {syncedWallets.Count} wallets to: {fileName}");
            StatusMessage = "Export completed";

            _logger.LogInformation("Exported {WalletCount} wallets to {FilePath}", syncedWallets.Count, filePath);
        }
        catch (Exception ex)
        {
            AddMessage($"Export all failed: {ex.Message}");
            StatusMessage = "Export failed";
            _logger.LogError(ex, "Failed to export all wallets");
        }
    }

    [RelayCommand]
    private void BrowseExportPath()
    {
        // This would open a folder browser dialog in the actual implementation
        // For now, just use a default path
        var desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        ExportPath = Path.Combine(desktopPath, "TronWalletExports");
        AddMessage($"Export path set to: {ExportPath}");
    }

    private void OnSyncProgressChanged(object? sender, SyncProgressEventArgs e)
    {
        SyncProgress = e.ProgressPercentage;
        StatusMessage = e.Message;

        var wallet = Wallets.FirstOrDefault(w => w.Address == e.Address);
        if (wallet != null)
        {
            wallet.Status = e.Message;
        }
    }

    private void OnSyncCompleted(object? sender, SyncCompletedEventArgs e)
    {
        var wallet = Wallets.FirstOrDefault(w => w.Address == e.Address);
        if (wallet != null)
        {
            wallet.Status = e.Success ? "Synced" : "Error";
            if (e.Success && e.Data != null)
            {
                wallet.LastSyncData = e.Data;
                wallet.LastSync = DateTime.Now;
                wallet.TrxBalance = e.Data.Balances.TrxBalanceFormatted;
                wallet.TokenCount = e.Data.Balances.TokenBalances.Count;
                wallet.TransactionCount = e.Data.TotalTransactions;
            }
        }
    }

    private void AddMessage(string message)
    {
        var timestampedMessage = $"[{DateTime.Now:HH:mm:ss}] {message}";
        RecentMessages.Insert(0, timestampedMessage);
        
        // Keep only last 50 messages
        while (RecentMessages.Count > 50)
        {
            RecentMessages.RemoveAt(RecentMessages.Count - 1);
        }
    }
}
