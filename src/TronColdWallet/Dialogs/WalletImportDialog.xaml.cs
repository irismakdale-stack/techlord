#nullable enable
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using TronColdWallet.Models;

namespace TronColdWallet.Dialogs;

/// <summary>
/// Interaction logic for WalletImportDialog.xaml
/// </summary>
public partial class WalletImportDialog : Window
{
    public WalletImportResult Result { get; private set; } = new();

    public WalletImportDialog()
    {
        InitializeComponent();
        WalletNameTextBox.Focus();
    }

    private void ImportTypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ImportDataLabel == null) return; // Not fully initialized yet

        var selectedIndex = ImportTypeComboBox.SelectedIndex;
        
        switch (selectedIndex)
        {
            case 0: // Private Key
                ImportDataLabel.Text = "Private Key *";
                ImportDataHint.Text = "Enter your private key (64 hexadecimal characters)";
                ImportDataTextBox.Visibility = Visibility.Visible;
                FilePathPanel.Visibility = Visibility.Collapsed;
                break;
                
            case 1: // Mnemonic Phrase
                ImportDataLabel.Text = "Mnemonic Phrase *";
                ImportDataHint.Text = "Enter your 12 or 24 word mnemonic phrase";
                ImportDataTextBox.Visibility = Visibility.Visible;
                FilePathPanel.Visibility = Visibility.Collapsed;
                break;
                
            case 2: // Wallet File
                ImportDataLabel.Text = "Import Data";
                ImportDataHint.Text = "Select a wallet file to import";
                ImportDataTextBox.Visibility = Visibility.Collapsed;
                FilePathPanel.Visibility = Visibility.Visible;
                break;
        }
    }

    private void BrowseFileButton_Click(object sender, RoutedEventArgs e)
    {
        var openFileDialog = new OpenFileDialog
        {
            Title = "Select Wallet File",
            Filter = "Wallet Files (*.dat;*.json)|*.dat;*.json|All Files (*.*)|*.*",
            CheckFileExists = true
        };

        if (openFileDialog.ShowDialog() == true)
        {
            FilePathTextBox.Text = openFileDialog.FileName;
        }
    }

    private void ImportButton_Click(object sender, RoutedEventArgs e)
    {
        // Validate inputs
        if (string.IsNullOrWhiteSpace(WalletNameTextBox.Text))
        {
            MessageBox.Show("Please enter a wallet name.", "Validation Error", 
                MessageBoxButton.OK, MessageBoxImage.Warning);
            WalletNameTextBox.Focus();
            return;
        }

        var importType = (WalletImportType)ImportTypeComboBox.SelectedIndex;
        string? importData = null;

        // Validate import data based on type
        switch (importType)
        {
            case WalletImportType.PrivateKey:
            case WalletImportType.Mnemonic:
                if (string.IsNullOrWhiteSpace(ImportDataTextBox.Text))
                {
                    MessageBox.Show($"Please enter the {ImportDataLabel.Text.Replace(" *", "")}.", "Validation Error", 
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    ImportDataTextBox.Focus();
                    return;
                }
                importData = ImportDataTextBox.Text.Trim();
                break;
                
            case WalletImportType.File:
                if (string.IsNullOrWhiteSpace(FilePathTextBox.Text))
                {
                    MessageBox.Show("Please select a wallet file.", "Validation Error", 
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                importData = FilePathTextBox.Text;
                break;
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
        Result = new WalletImportResult
        {
            Success = true,
            WalletName = WalletNameTextBox.Text.Trim(),
            Password = PasswordBox.Password,
            Description = string.IsNullOrWhiteSpace(DescriptionTextBox.Text) ? null : DescriptionTextBox.Text.Trim(),
            ImportData = importData,
            ImportType = importType
        };

        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Result = new WalletImportResult { Success = false };
        DialogResult = false;
        Close();
    }
}
