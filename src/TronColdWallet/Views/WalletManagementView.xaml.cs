#nullable enable
using System.Windows.Controls;
using TronColdWallet.ViewModels;

namespace TronColdWallet.Views;

/// <summary>
/// Interaction logic for WalletManagementView.xaml
/// </summary>
public partial class WalletManagementView : UserControl
{
    public WalletManagementView()
    {
        InitializeComponent();
    }
    
    public WalletManagementView(WalletManagementViewModel viewModel) : this()
    {
        DataContext = viewModel;
    }
}
