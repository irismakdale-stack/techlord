#nullable enable
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TronColdWallet.Core.Models;

namespace TronColdWallet.Services;

/// <summary>
/// Service interface for wallet management operations.
/// </summary>
public interface IWalletService
{
    /// <summary>
    /// Checks if a wallet exists.
    /// </summary>
    /// <returns>True if wallet exists, false otherwise</returns>
    Task<bool> HasWalletAsync();

    /// <summary>
    /// Checks if the current wallet is unlocked.
    /// </summary>
    /// <returns>True if wallet is unlocked, false otherwise</returns>
    Task<bool> IsWalletUnlockedAsync();

    /// <summary>
    /// Gets the current wallet if unlocked.
    /// </summary>
    /// <returns>Current wallet or null if locked/not exists</returns>
    Task<Wallet?> GetCurrentWalletAsync();

    /// <summary>
    /// Creates a new wallet with the specified parameters.
    /// </summary>
    /// <param name="name">Wallet name</param>
    /// <param name="password">Wallet password</param>
    /// <param name="useHdWallet">Whether to create HD wallet with mnemonic</param>
    /// <param name="description">Optional description</param>
    /// <returns>Created wallet</returns>
    Task<Wallet> CreateWalletAsync(string name, string password, bool useHdWallet = true, string? description = null);

    /// <summary>
    /// Imports a wallet from private key.
    /// </summary>
    /// <param name="name">Wallet name</param>
    /// <param name="privateKey">Private key bytes</param>
    /// <param name="password">Wallet password</param>
    /// <param name="description">Optional description</param>
    /// <returns>Imported wallet</returns>
    Task<Wallet> ImportWalletFromPrivateKeyAsync(string name, byte[] privateKey, string password, string? description = null);

    /// <summary>
    /// Imports a wallet from mnemonic phrase.
    /// </summary>
    /// <param name="name">Wallet name</param>
    /// <param name="mnemonic">Mnemonic phrase</param>
    /// <param name="password">Wallet password</param>
    /// <param name="description">Optional description</param>
    /// <returns>Imported wallet</returns>
    Task<Wallet> ImportWalletFromMnemonicAsync(string name, string mnemonic, string password, string? description = null);

    /// <summary>
    /// Unlocks the wallet with the provided password.
    /// </summary>
    /// <param name="password">Wallet password</param>
    /// <returns>True if unlock successful, false otherwise</returns>
    Task<bool> UnlockWalletAsync(string password);

    /// <summary>
    /// Locks the current wallet.
    /// </summary>
    Task LockWalletAsync();

    /// <summary>
    /// Changes the wallet password.
    /// </summary>
    /// <param name="currentPassword">Current password</param>
    /// <param name="newPassword">New password</param>
    /// <returns>True if password changed successfully</returns>
    Task<bool> ChangePasswordAsync(string currentPassword, string newPassword);

    /// <summary>
    /// Exports the wallet to a file.
    /// </summary>
    /// <param name="filePath">Export file path</param>
    /// <param name="password">Export password</param>
    Task ExportWalletAsync(string filePath, string password);

    /// <summary>
    /// Imports a wallet from a file.
    /// </summary>
    /// <param name="filePath">Import file path</param>
    /// <param name="password">Import password</param>
    /// <returns>Imported wallet</returns>
    Task<Wallet> ImportWalletFromFileAsync(string filePath, string password);

    /// <summary>
    /// Gets the wallet's mnemonic phrase (if available and wallet is unlocked).
    /// </summary>
    /// <returns>Mnemonic phrase or null</returns>
    Task<string?> GetMnemonicPhraseAsync();

    /// <summary>
    /// Gets the wallet's private key (if wallet is unlocked).
    /// WARNING: Handle with extreme care.
    /// </summary>
    /// <returns>Private key bytes or null</returns>
    Task<byte[]?> GetPrivateKeyAsync();

    /// <summary>
    /// Gets the wallet address.
    /// </summary>
    /// <returns>Wallet address or null if no wallet</returns>
    Task<string?> GetWalletAddressAsync();

    /// <summary>
    /// Gets the wallet creation date.
    /// </summary>
    /// <returns>The wallet creation date or null if not available.</returns>
    Task<DateTime?> GetWalletCreationDateAsync();



    /// <summary>
    /// Validates a wallet password.
    /// </summary>
    /// <param name="password">Password to validate</param>
    /// <returns>True if password is valid</returns>
    Task<bool> ValidatePasswordAsync(string password);

    /// <summary>
    /// Deletes the current wallet permanently.
    /// </summary>
    /// <param name="password">Wallet password for confirmation</param>
    /// <returns>True if deletion successful</returns>
    Task<bool> DeleteWalletAsync(string password);

    /// <summary>
    /// Event raised when wallet status changes.
    /// </summary>
    event EventHandler<WalletStatusChangedEventArgs>? WalletStatusChanged;
}

/// <summary>
/// Event arguments for wallet status changes.
/// </summary>
public class WalletStatusChangedEventArgs : EventArgs
{
    public bool HasWallet { get; set; }
    public bool IsUnlocked { get; set; }
    public string? WalletAddress { get; set; }
}
