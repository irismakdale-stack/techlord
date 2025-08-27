#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;
using TronColdWallet.Models;

namespace TronColdWallet.Services;

/// <summary>
/// Service interface for showing dialogs and user interactions.
/// </summary>
public interface IDialogService
{
    /// <summary>
    /// Shows an information message dialog.
    /// </summary>
    /// <param name="title">Dialog title</param>
    /// <param name="message">Message to display</param>
    Task ShowInfoAsync(string title, string message);

    /// <summary>
    /// Shows a success message dialog.
    /// </summary>
    /// <param name="title">Dialog title</param>
    /// <param name="message">Message to display</param>
    Task ShowSuccessAsync(string title, string message);

    /// <summary>
    /// Shows an error message dialog.
    /// </summary>
    /// <param name="title">Dialog title</param>
    /// <param name="message">Error message to display</param>
    Task ShowErrorAsync(string title, string message);

    /// <summary>
    /// Shows a warning message dialog.
    /// </summary>
    /// <param name="title">Dialog title</param>
    /// <param name="message">Warning message to display</param>
    Task ShowWarningAsync(string title, string message);

    /// <summary>
    /// Shows a confirmation dialog with Yes/No options.
    /// </summary>
    /// <param name="title">Dialog title</param>
    /// <param name="message">Confirmation message</param>
    /// <returns>True if user clicked Yes, false otherwise</returns>
    Task<bool> ShowConfirmationAsync(string title, string message);

    /// <summary>
    /// Shows a confirmation dialog with custom button text.
    /// </summary>
    /// <param name="title">Dialog title</param>
    /// <param name="message">Confirmation message</param>
    /// <param name="confirmText">Confirm button text</param>
    /// <param name="cancelText">Cancel button text</param>
    /// <returns>True if user clicked confirm, false otherwise</returns>
    Task<bool> ShowConfirmationAsync(string title, string message, string confirmText, string cancelText);

    /// <summary>
    /// Shows a password input dialog.
    /// </summary>
    /// <param name="title">Dialog title</param>
    /// <param name="message">Prompt message</param>
    /// <param name="isConfirmation">Whether to show password confirmation field</param>
    /// <returns>Password input result</returns>
    Task<PasswordInputResult> ShowPasswordInputAsync(string title, string message, bool isConfirmation = false);

    /// <summary>
    /// Shows a text input dialog.
    /// </summary>
    /// <param name="title">Dialog title</param>
    /// <param name="message">Prompt message</param>
    /// <param name="defaultValue">Default input value</param>
    /// <param name="isMultiline">Whether to allow multiline input</param>
    /// <returns>Text input result</returns>
    Task<TextInputResult> ShowTextInputAsync(string title, string message, string? defaultValue = null, bool isMultiline = false);

    /// <summary>
    /// Shows a file open dialog.
    /// </summary>
    /// <param name="title">Dialog title</param>
    /// <param name="filter">File filter (e.g., "JSON files (*.json)|*.json")</param>
    /// <param name="initialDirectory">Initial directory</param>
    /// <returns>Selected file path or null if cancelled</returns>
    Task<string?> ShowOpenFileDialogAsync(string title, string filter, string? initialDirectory = null);

    /// <summary>
    /// Shows a file save dialog.
    /// </summary>
    /// <param name="title">Dialog title</param>
    /// <param name="filter">File filter</param>
    /// <param name="defaultFileName">Default file name</param>
    /// <param name="initialDirectory">Initial directory</param>
    /// <returns>Selected file path or null if cancelled</returns>
    Task<string?> ShowSaveFileDialogAsync(string title, string filter, string? defaultFileName = null, string? initialDirectory = null);

    /// <summary>
    /// Shows a folder browser dialog.
    /// </summary>
    /// <param name="title">Dialog title</param>
    /// <param name="initialDirectory">Initial directory</param>
    /// <returns>Selected folder path or null if cancelled</returns>
    Task<string?> ShowFolderBrowserDialogAsync(string title, string? initialDirectory = null);

    /// <summary>
    /// Shows a folder browser dialog (alias for compatibility).
    /// </summary>
    /// <param name="description">Dialog description</param>
    /// <returns>Selected folder path or null if cancelled</returns>
    Task<string?> ShowFolderBrowserAsync(string description = "Select Folder");

    /// <summary>
    /// Shows a file dialog with result object (for compatibility with new services).
    /// </summary>
    /// <param name="title">Dialog title</param>
    /// <param name="filter">File filter</param>
    /// <param name="isSaveDialog">True for save dialog, false for open dialog</param>
    /// <returns>File dialog result</returns>
    Task<FileDialogResult> ShowFileDialogAsync(string title, string filter, bool isSaveDialog = false);

    /// <summary>
    /// Shows an input dialog for text entry.
    /// </summary>
    /// <param name="title">Dialog title</param>
    /// <param name="message">Prompt message</param>
    /// <param name="defaultValue">Default input value</param>
    /// <returns>Input dialog result</returns>
    Task<InputDialogResult> ShowInputDialogAsync(string title, string message, string defaultValue = "");

    /// <summary>
    /// Shows the wallet creation dialog.
    /// </summary>
    /// <returns>Wallet creation result</returns>
    Task<WalletCreationResult> ShowWalletCreationDialogAsync();

    /// <summary>
    /// Shows the wallet import dialog.
    /// </summary>
    /// <returns>Wallet import result</returns>
    Task<WalletImportResult> ShowWalletImportDialogAsync();

    /// <summary>
    /// Shows the transaction creation dialog.
    /// </summary>
    /// <returns>Transaction creation result</returns>
    Task<TransactionCreationResult> ShowTransactionCreationDialogAsync();

    /// <summary>
    /// Shows a progress dialog for long-running operations.
    /// </summary>
    /// <param name="title">Dialog title</param>
    /// <param name="message">Initial message</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Progress dialog handle</returns>
    Task<IProgressDialog> ShowProgressDialogAsync(string title, string message, CancellationToken cancellationToken = default);
}

// All dialog result classes are now defined in TronColdWallet.Models namespace

/// <summary>
/// Interface for progress dialog operations.
/// </summary>
public interface IProgressDialog : IDisposable
{
    /// <summary>
    /// Updates the progress message.
    /// </summary>
    /// <param name="message">New message</param>
    Task UpdateMessageAsync(string message);

    /// <summary>
    /// Updates the progress percentage.
    /// </summary>
    /// <param name="percentage">Progress percentage (0-100)</param>
    Task UpdateProgressAsync(int percentage);

    /// <summary>
    /// Closes the progress dialog.
    /// </summary>
    Task CloseAsync();
}
