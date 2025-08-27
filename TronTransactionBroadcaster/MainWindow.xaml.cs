using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Newtonsoft.Json;
using TronTransactionBroadcaster.Models;
using TronTransactionBroadcaster.Services;

namespace TronTransactionBroadcaster
{
    /// <summary>
    /// Main window for the TRON Transaction Broadcaster application
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly TronBroadcastService _broadcastService;
        private TransactionFile? _currentTransaction;

        public MainWindow()
        {
            InitializeComponent();
            _broadcastService = new TronBroadcastService();
            UpdateStatus("Ready to broadcast TRON transactions");
            UpdateApiKeyStatus();
        }

        /// <summary>
        /// Updates the API key status in the status bar
        /// </summary>
        private void UpdateApiKeyStatus()
        {
            try
            {
                var apiStatus = _broadcastService.GetApiKeyStatus();
                // Update the right side of the status bar
                Dispatcher.Invoke(() =>
                {
                    // Find the status bar item and update it
                    if (FindName("ApiStatusTextBlock") is TextBlock apiStatusTextBlock)
                    {
                        apiStatusTextBlock.Text = apiStatus;
                    }
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error updating API status: {ex.Message}");
            }
        }

        /// <summary>
        /// Handles the Browse button click to select a transaction file
        /// </summary>
        private void BrowseButton_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Title = "Select TRON Transaction File",
                Filter = "JSON Files (*.json)|*.json|All Files (*.*)|*.*",
                DefaultExt = "json",
                CheckFileExists = true,
                CheckPathExists = true
            };

            if (openFileDialog.ShowDialog() == true)
            {
                LoadTransactionFile(openFileDialog.FileName);
            }
        }

        /// <summary>
        /// Loads and parses a transaction file
        /// </summary>
        private void LoadTransactionFile(string filePath)
        {
            try
            {
                UpdateStatus("Loading transaction file...");

                var jsonContent = File.ReadAllText(filePath);
                _currentTransaction = JsonConvert.DeserializeObject<TransactionFile>(jsonContent);

                if (_currentTransaction == null)
                {
                    ShowError("Failed to parse transaction file. The file format may be invalid.");
                    return;
                }

                if (string.IsNullOrWhiteSpace(_currentTransaction.BroadcastData))
                {
                    ShowError("Transaction file does not contain broadcast data. Please ensure you exported a signed transaction.");
                    return;
                }

                // Update UI with transaction details
                FilePathTextBox.Text = filePath;
                DisplayTransactionDetails();
                UpdateStatus("Transaction file loaded successfully");
            }
            catch (JsonException ex)
            {
                ShowError($"Invalid JSON format: {ex.Message}");
            }
            catch (Exception ex)
            {
                ShowError($"Error loading file: {ex.Message}");
            }
        }

        /// <summary>
        /// Displays transaction details in the UI
        /// </summary>
        private void DisplayTransactionDetails()
        {
            if (_currentTransaction == null)
                return;

            // Show transaction details panel
            TransactionDetailsPanel.Visibility = Visibility.Visible;
            NoFileSelectedText.Visibility = Visibility.Collapsed;

            // Populate transaction details - handle both new and legacy formats
            string txId = "N/A";
            if (_currentTransaction.Transaction?.TxId != null)
            {
                // New cold wallet format
                txId = _currentTransaction.Transaction.TxId;
            }

            TxIdTextBlock.Text = txId;
            ExportedAtTextBlock.Text = _currentTransaction.ExportedAt.ToString("yyyy-MM-dd HH:mm:ss UTC");

            // Show truncated broadcast data for display
            var broadcastData = _currentTransaction.BroadcastData ?? "";
            if (broadcastData.Length > 100)
            {
                BroadcastDataTextBlock.Text = $"{broadcastData.Substring(0, 100)}... ({broadcastData.Length} characters total)";
            }
            else
            {
                BroadcastDataTextBlock.Text = broadcastData;
            }

            // Enable broadcast button
            BroadcastButton.IsEnabled = true;
        }

        /// <summary>
        /// Handles the Broadcast button click to broadcast the transaction
        /// </summary>
        private async void BroadcastButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentTransaction?.BroadcastData == null)
            {
                ShowError("No transaction data to broadcast.");
                return;
            }

            try
            {
                // Disable button during broadcast
                BroadcastButton.IsEnabled = false;
                UpdateStatus("Broadcasting transaction to TRON mainnet...");
                
                // Clear previous results
                ResultsTextBlock.Text = "Broadcasting transaction...\n\n";

                // Broadcast the transaction
                var response = await _broadcastService.BroadcastTransactionAsync(_currentTransaction.BroadcastData);

                // Display results
                DisplayBroadcastResults(response);

                if (response.IsSuccess)
                {
                    UpdateStatus("Transaction broadcast successful!");
                }
                else
                {
                    UpdateStatus("Transaction broadcast failed");
                }
            }
            catch (Exception ex)
            {
                ShowError($"Broadcast error: {ex.Message}");
                UpdateStatus("Broadcast failed due to error");
            }
            finally
            {
                // Re-enable button
                BroadcastButton.IsEnabled = true;
            }
        }

        /// <summary>
        /// Displays the broadcast results in the UI
        /// </summary>
        private void DisplayBroadcastResults(BroadcastResponse response)
        {
            var results = new System.Text.StringBuilder();
            results.AppendLine("=== BROADCAST RESULTS ===");
            results.AppendLine($"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            results.AppendLine();

            if (response.IsSuccess)
            {
                results.AppendLine("✅ SUCCESS: Transaction broadcast successfully!");
                results.AppendLine();
                results.AppendLine($"Transaction ID: {response.TxId}");
                
                if (!string.IsNullOrEmpty(response.TxId))
                {
                    var explorerUrl = _broadcastService.GetTransactionExplorerUrl(response.TxId);
                    results.AppendLine($"Explorer URL: {explorerUrl}");
                    results.AppendLine();
                    results.AppendLine("You can view your transaction on TronScan by copying the URL above.");
                }
            }
            else
            {
                results.AppendLine("❌ FAILED: Transaction broadcast failed");
                results.AppendLine();
                results.AppendLine($"Error Code: {response.Code ?? "Unknown"}");
                results.AppendLine($"Error Message: {response.GetErrorMessage()}");
                
                if (!string.IsNullOrEmpty(response.Message))
                {
                    results.AppendLine($"Additional Info: {response.Message}");
                }
            }

            results.AppendLine();
            results.AppendLine("=== TECHNICAL DETAILS ===");
            results.AppendLine($"API Response: {JsonConvert.SerializeObject(response, Formatting.Indented)}");

            ResultsTextBlock.Text = results.ToString();
        }

        /// <summary>
        /// Updates the status bar text
        /// </summary>
        private void UpdateStatus(string message)
        {
            StatusTextBlock.Text = message;
        }

        /// <summary>
        /// Shows an error message to the user
        /// </summary>
        private void ShowError(string message)
        {
            MessageBox.Show(message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            UpdateStatus($"Error: {message}");
        }

        /// <summary>
        /// Cleanup when window is closing
        /// </summary>
        protected override void OnClosed(EventArgs e)
        {
            _broadcastService?.Dispose();
            base.OnClosed(e);
        }
    }
}
