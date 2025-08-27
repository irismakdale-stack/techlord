using System.Windows;
using TronColdWallet.ViewModels;

namespace TronColdWallet.Views;

/// <summary>
/// Interaction logic for TransactionWindow.xaml
/// </summary>
public partial class TransactionWindow : Window
{
    public TransactionWindow(TransactionViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
