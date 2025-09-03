#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Extensions.Logging;
using TronColdWallet.Dialogs;
using TronColdWallet.Models;

namespace TronColdWallet.Services;

/// <summary>
/// Production-ready dialog service implementation for user interactions.
/// </summary>
public class DialogService : IDialogService
{
    private readonly ILogger<DialogService> _logger;

    public DialogService(ILogger<DialogService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task ShowInfoAsync(string title, string message)
    {
        await Task.Run(() =>
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
            });
        });
        _logger.LogDebug("Info dialog shown: {Title}", title);
    }

    public async Task ShowSuccessAsync(string title, string message)
    {
        await Task.Run(() =>
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
            });
        });
        _logger.LogDebug("Success dialog shown: {Title}", title);
    }

    public async Task ShowErrorAsync(string title, string message)
    {
        await Task.Run(() =>
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
            });
        });
        _logger.LogWarning("Error dialog shown: {Title} - {Message}", title, message);
    }

    public async Task ShowWarningAsync(string title, string message)
    {
        await Task.Run(() =>
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
            });
        });
        _logger.LogDebug("Warning dialog shown: {Title}", title);
    }

    public async Task<bool> ShowConfirmationAsync(string title, string message)
    {
        return await ShowConfirmationAsync(title, message, "Yes", "No");
    }

    public async Task<bool> ShowConfirmationAsync(string title, string message, string confirmText, string cancelText)
    {
        var result = await Task.Run(() =>
        {
            return Application.Current.Dispatcher.Invoke(() =>
            {
                var messageBoxResult = MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question);
                return messageBoxResult == MessageBoxResult.Yes;
            });
        });

        _logger.LogDebug("Confirmation dialog shown: {Title}, Result: {Result}", title, result);
        return result;
    }

    public async Task<PasswordInputResult> ShowPasswordInputAsync(string title, string message, bool isConfirmation = false)
    {
        var result = new PasswordInputResult();
        
        await Task.Run(() =>
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                var dialog = new PasswordInputDialog(title, message, isConfirmation);
                dialog.Owner = Application.Current.MainWindow;
                
                var dialogResult = dialog.ShowDialog();
                
                if (dialogResult == true && dialog.Success)
                {
                    result.Success = true;
                    result.Password = dialog.Password;
                    
                    if (isConfirmation)
                    {
                        result.ConfirmPassword = dialog.ConfirmPassword;
                    }
                }
            });
        });

        _logger.LogDebug("Password input dialog shown: {Title}, Success: {Success}", title, result.Success);
        return result;
    }

    public async Task<TextInputResult> ShowTextInputAsync(string title, string message, string? defaultValue = null, bool isMultiline = false)
    {
        var result = new TextInputResult();
        
        await Task.Run(() =>
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                var dialog = new TextInputDialog(title, message, defaultValue ?? "");
                dialog.Owner = Application.Current.MainWindow;
                
                var dialogResult = dialog.ShowDialog();
                
                if (dialogResult == true && dialog.Success)
                {
                    result.Success = true;
                    result.Text = dialog.InputText;
                }
            });
        });

        _logger.LogDebug("Text input dialog shown: {Title}, Success: {Success}", title, result.Success);
        return result;
    }

    public async Task<string?> ShowOpenFileDialogAsync(string title, string filter, string? initialDirectory = null)
    {
        return await Task.Run(() =>
        {
            return Application.Current.Dispatcher.Invoke(() =>
            {
                var dialog = new Microsoft.Win32.OpenFileDialog
                {
                    Title = title,
                    Filter = filter,
                    InitialDirectory = initialDirectory ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
                };

                var result = dialog.ShowDialog();
                var filePath = result == true ? dialog.FileName : null;
                
                _logger.LogDebug("Open file dialog shown: {Title}, Selected: {FilePath}", title, filePath);
                return filePath;
            });
        });
    }

    public async Task<string?> ShowSaveFileDialogAsync(string title, string filter, string? defaultFileName = null, string? initialDirectory = null)
    {
        return await Task.Run(() =>
        {
            return Application.Current.Dispatcher.Invoke(() =>
            {
                var dialog = new Microsoft.Win32.SaveFileDialog
                {
                    Title = title,
                    Filter = filter,
                    FileName = defaultFileName ?? "",
                    InitialDirectory = initialDirectory ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
                };

                var result = dialog.ShowDialog();
                var filePath = result == true ? dialog.FileName : null;
                
                _logger.LogDebug("Save file dialog shown: {Title}, Selected: {FilePath}", title, filePath);
                return filePath;
            });
        });
    }

    public async Task<string?> ShowFolderBrowserDialogAsync(string title, string? initialDirectory = null)
    {
        return await Task.Run(() =>
        {
            return Application.Current.Dispatcher.Invoke(() =>
            {
                // Use WPF-compatible folder browser dialog
                var dialog = new Microsoft.Win32.OpenFolderDialog
                {
                    Title = title,
                    InitialDirectory = initialDirectory ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
                };

                var result = dialog.ShowDialog();
                var folderPath = result == true ? dialog.FolderName : null;

                _logger.LogDebug("Folder browser dialog shown: {Title}, Selected: {FolderPath}", title, folderPath);
                return folderPath;
            });
        });
    }

    public async Task<WalletCreationResult> ShowWalletCreationDialogAsync()
    {
        var result = new WalletCreationResult();

        await Task.Run(() =>
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                try
                {
                    var dialog = new WalletCreationDialog();

                    // Ensure proper resource inheritance
                    EnsureDialogResources(dialog);

                    if (Application.Current.MainWindow != null)
                    {
                        dialog.Owner = Application.Current.MainWindow;
                    }

                    if (dialog.ShowDialog() == true)
                    {
                        result = dialog.Result;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to show wallet creation dialog");
                    result = new WalletCreationResult { Success = false };
                }
            });
        });

        _logger.LogDebug("Wallet creation dialog shown, Success: {Success}", result.Success);
        return result;
    }

    public async Task<WalletImportResult> ShowWalletImportDialogAsync()
    {
        var result = new WalletImportResult();

        await Task.Run(() =>
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                try
                {
                    var dialog = new WalletImportDialog();

                    // Ensure proper resource inheritance
                    EnsureDialogResources(dialog);

                    if (Application.Current.MainWindow != null)
                    {
                        dialog.Owner = Application.Current.MainWindow;
                    }

                    if (dialog.ShowDialog() == true)
                    {
                        result = dialog.Result;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to show wallet import dialog");
                    result = new WalletImportResult { Success = false };
                }
            });
        });

        _logger.LogDebug("Wallet import dialog shown, Success: {Success}", result.Success);
        return result;
    }

    public async Task<string?> ShowFolderBrowserAsync(string description = "Select Folder")
    {
        return await ShowFolderBrowserDialogAsync(description);
    }

    /// <summary>
    /// Ensures that a dialog window has access to the application's resource dictionaries.
    /// </summary>
    /// <param name="dialog">The dialog window to configure.</param>
    private static void EnsureDialogResources(Window dialog)
    {
        try
        {
            // If the dialog already has resources configured, don't override them
            if (dialog.Resources?.MergedDictionaries?.Count > 0)
            {
                return;
            }

            // Create a new resource dictionary for the dialog
            var resourceDictionary = new ResourceDictionary();

            // Merge application resources if available
            if (Application.Current?.Resources != null)
            {
                resourceDictionary.MergedDictionaries.Add(Application.Current.Resources);
            }

            // Merge specific style dictionaries using pack URIs
            try
            {
                var styleUris = new[]
                {
                    "pack://application:,,,/Styles/Colors.xaml",
                    "pack://application:,,,/Styles/Typography.xaml",
                    "pack://application:,,,/Styles/Buttons.xaml",
                    "pack://application:,,,/Styles/TextBoxes.xaml",
                    "pack://application:,,,/Styles/Controls.xaml"
                };

                foreach (var uri in styleUris)
                {
                    try
                    {
                        var styleResource = new ResourceDictionary { Source = new Uri(uri) };
                        resourceDictionary.MergedDictionaries.Add(styleResource);
                    }
                    catch (Exception ex)
                    {
                        // Log individual resource loading failures but continue
                        System.Diagnostics.Debug.WriteLine($"Failed to load resource {uri}: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to load style resources: {ex.Message}");
            }

            // Set the dialog's resources
            dialog.Resources = resourceDictionary;
        }
        catch (Exception ex)
        {
            // Fallback: Set basic styling if resource loading completely fails
            System.Diagnostics.Debug.WriteLine($"Failed to configure dialog resources: {ex.Message}");

            dialog.Background = System.Windows.Media.Brushes.White;
            dialog.FontFamily = new System.Windows.Media.FontFamily("Segoe UI");
            dialog.FontSize = 14;
        }
    }

    public async Task<TransactionCreationResult> ShowTransactionCreationDialogAsync()
    {
        var result = new TransactionCreationResult();
        
        await Task.Run(() =>
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                // Simple implementation
                var txType = MessageBox.Show(
                    "Choose transaction type:\nYes = USDT\nNo = TRX", 
                    "Create Transaction", MessageBoxButton.YesNo, MessageBoxImage.Question);
                
                var addressDialog = new TextInputDialog("Create Transaction", "Enter recipient address:");
                addressDialog.Owner = Application.Current.MainWindow;
                var addressResult = addressDialog.ShowDialog();
                
                if (addressResult == true && addressDialog.Success && !string.IsNullOrEmpty(addressDialog.InputText))
                {
                    var amountDialog = new TextInputDialog("Create Transaction", 
                        $"Enter amount ({(txType == MessageBoxResult.Yes ? "USDT" : "TRX")}):");
                    amountDialog.Owner = Application.Current.MainWindow;
                    var amountResult = amountDialog.ShowDialog();
                    
                    if (amountResult == true && amountDialog.Success && 
                        decimal.TryParse(amountDialog.InputText, out var amount) && amount > 0)
                    {
                        result.Success = true;
                        result.ToAddress = addressDialog.InputText;
                        result.Amount = amount;
                        result.TransactionType = txType == MessageBoxResult.Yes ? TransactionType.USDT : TransactionType.TRX;
                        result.FeeLimit = txType == MessageBoxResult.Yes ? 100m : 1m;
                    }
                }
            });
        });

        _logger.LogDebug("Transaction creation dialog shown, Success: {Success}", result.Success);
        return result;
    }

    public async Task<IProgressDialog> ShowProgressDialogAsync(string title, string message, CancellationToken cancellationToken = default)
    {
        // Simple implementation - in a full app, you'd create a proper progress dialog
        await ShowInfoAsync(title, message);
        return new SimpleProgressDialog();
    }

    public async Task<FileDialogResult> ShowFileDialogAsync(string title, string filter, bool isSaveDialog = false)
    {
        try
        {
            string? filePath;
            if (isSaveDialog)
            {
                filePath = await ShowSaveFileDialogAsync(title, filter);
            }
            else
            {
                filePath = await ShowOpenFileDialogAsync(title, filter);
            }

            return new FileDialogResult
            {
                Success = !string.IsNullOrEmpty(filePath),
                FilePath = filePath
            };
        }
        catch (Exception ex)
        {
            return new FileDialogResult
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task<InputDialogResult> ShowInputDialogAsync(string title, string message, string defaultValue = "")
    {
        try
        {
            var result = await ShowTextInputAsync(title, message, defaultValue);
            return new InputDialogResult
            {
                Success = result.Success,
                Input = result.Text ?? "",
                ErrorMessage = result.Success ? null : "Input was cancelled"
            };
        }
        catch (Exception ex)
        {
            return new InputDialogResult
            {
                Success = false,
                Input = "",
                ErrorMessage = ex.Message
            };
        }
    }

    private class SimpleProgressDialog : IProgressDialog
    {
        public Task UpdateMessageAsync(string message) => Task.CompletedTask;
        public Task UpdateProgressAsync(int percentage) => Task.CompletedTask;
        public Task CloseAsync() => Task.CompletedTask;
        public void Dispose() { }
    }
}
