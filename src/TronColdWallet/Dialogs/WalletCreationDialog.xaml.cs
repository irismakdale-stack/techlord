#nullable enable
using System.Windows;
using TronColdWallet.Models;

namespace TronColdWallet.Dialogs;

/// <summary>
/// Interaction logic for WalletCreationDialog.xaml
/// </summary>
public partial class WalletCreationDialog : Window
{
    public WalletCreationResult Result { get; private set; } = new();

    public WalletCreationDialog()
    {
        InitializeComponent();
        WalletNameTextBox.Focus();
    }

    private void CreateButton_Click(object sender, RoutedEventArgs e)
    {
        // Validate inputs
        if (string.IsNullOrWhiteSpace(WalletNameTextBox.Text))
        {
            MessageBox.Show("Please enter a wallet name.", "Validation Error", 
                MessageBoxButton.OK, MessageBoxImage.Warning);
            WalletNameTextBox.Focus();
            return;
        }

        if (string.IsNullOrEmpty(PasswordBox.Password))
        {
            MessageBox.Show("Please enter a password.", "Validation Error", 
                MessageBoxButton.OK, MessageBoxImage.Warning);
            PasswordBox.Focus();
            return;
        }

        if (PasswordBox.Password.Length < 8)
        {
            MessageBox.Show("Password must be at least 8 characters long.", "Validation Error", 
                MessageBoxButton.OK, MessageBoxImage.Warning);
            PasswordBox.Focus();
            return;
        }

        if (PasswordBox.Password != ConfirmPasswordBox.Password)
        {
            MessageBox.Show("Passwords do not match.", "Validation Error", 
                MessageBoxButton.OK, MessageBoxImage.Warning);
            ConfirmPasswordBox.Focus();
            return;
        }

        // Create result
        Result = new WalletCreationResult
        {
            Success = true,
            WalletName = WalletNameTextBox.Text.Trim(),
            Password = PasswordBox.Password,
            Description = string.IsNullOrWhiteSpace(DescriptionTextBox.Text) ? null : DescriptionTextBox.Text.Trim(),
            UseHdWallet = UseHdWalletCheckBox.IsChecked ?? true
        };

        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Result = new WalletCreationResult { Success = false };
        DialogResult = false;
        Close();
    }
}
