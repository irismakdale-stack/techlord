using System.Windows;
using TronColdWallet.ViewModels;

namespace TronColdWallet.Views;

/// <summary>
/// Interaction logic for WalletCreationWindow.xaml
/// </summary>
public partial class WalletCreationWindow : Window
{
    public WalletCreationWindow(WalletCreationViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        
        viewModel.OnWalletCreated += () => DialogResult = true;
        viewModel.OnCancelled += () => DialogResult = false;
    }

    private void CreateButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is WalletCreationViewModel viewModel)
        {
            viewModel.Password = PasswordBox.Password;
            viewModel.ConfirmPassword = ConfirmPasswordBox.Password;
            viewModel.CreateWalletCommand.Execute(null);
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
