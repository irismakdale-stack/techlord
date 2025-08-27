using CommunityToolkit.Mvvm.ComponentModel;
using TronColdWalletSync.Core.Models;

namespace TronColdWalletSync.App.ViewModels;

/// <summary>
/// View model for a wallet in the sync application.
/// </summary>
public partial class WalletViewModel : ObservableObject
{
    [ObservableProperty]
    private string _address = string.Empty;

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private decimal _trxBalance = 0;

    [ObservableProperty]
    private int _tokenCount = 0;

    [ObservableProperty]
    private int _transactionCount = 0;

    [ObservableProperty]
    private DateTime? _lastSync;

    [ObservableProperty]
    private string _status = "Not synced";

    [ObservableProperty]
    private WalletTransactionHistory? _lastSyncData;

    /// <summary>
    /// Short display address for UI.
    /// </summary>
    public string ShortAddress => Address.Length > 20 ? $"{Address[..10]}...{Address[^6..]}" : Address;

    /// <summary>
    /// Formatted last sync time.
    /// </summary>
    public string LastSyncFormatted => LastSync?.ToString("yyyy-MM-dd HH:mm") ?? "Never";

    /// <summary>
    /// Status color for UI binding.
    /// </summary>
    public string StatusColor => Status switch
    {
        "Synced" => "Green",
        "Error" => "Red",
        "Syncing..." => "Orange",
        _ => "Gray"
    };

    /// <summary>
    /// Whether this wallet has been synced.
    /// </summary>
    public bool IsSynced => LastSyncData != null;

    /// <summary>
    /// Summary text for display.
    /// </summary>
    public string Summary
    {
        get
        {
            if (!IsSynced)
                return "Not synced";

            var parts = new List<string>();
            
            if (TrxBalance > 0)
                parts.Add($"{TrxBalance:N2} TRX");
            
            if (TokenCount > 0)
                parts.Add($"{TokenCount} tokens");
            
            if (TransactionCount > 0)
                parts.Add($"{TransactionCount} txns");

            return parts.Any() ? string.Join(", ", parts) : "Empty wallet";
        }
    }
}
