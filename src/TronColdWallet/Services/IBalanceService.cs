#nullable enable
using System;
using System.Threading.Tasks;
using TronColdWallet.Models;
using TronColdWallet.Core.Models;

namespace TronColdWallet.Services;

/// <summary>
/// Service for managing wallet balance data in offline mode.
/// Provides comprehensive balance tracking, caching, and synchronization capabilities.
/// </summary>
public interface IBalanceService
{
    /// <summary>
    /// Gets the current TRX balance for the wallet.
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    /// <returns>TRX balance</returns>
    Task<decimal> GetTrxBalanceAsync(string walletAddress);

    /// <summary>
    /// Gets the current USDT balance for the wallet.
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    /// <returns>USDT balance</returns>
    Task<decimal> GetUsdtBalanceAsync(string walletAddress);

    /// <summary>
    /// Updates the TRX balance for the wallet.
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    /// <param name="balance">New TRX balance</param>
    /// <param name="isManual">Whether this is a manual update</param>
    /// <param name="blockNumber">Block number when balance was verified</param>
    Task UpdateTrxBalanceAsync(string walletAddress, decimal balance, bool isManual = false, long? blockNumber = null);

    /// <summary>
    /// Updates the USDT balance for the wallet.
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    /// <param name="balance">New USDT balance</param>
    /// <param name="isManual">Whether this is a manual update</param>
    /// <param name="blockNumber">Block number when balance was verified</param>
    Task UpdateUsdtBalanceAsync(string walletAddress, decimal balance, bool isManual = false, long? blockNumber = null);

    /// <summary>
    /// Updates both TRX and USDT balances atomically.
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    /// <param name="trxBalance">New TRX balance</param>
    /// <param name="usdtBalance">New USDT balance</param>
    /// <param name="isManual">Whether this is a manual update</param>
    /// <param name="blockNumber">Block number when balances were verified</param>
    Task UpdateBalancesAsync(string walletAddress, decimal trxBalance, decimal usdtBalance, bool isManual = false, long? blockNumber = null);

    /// <summary>
    /// Imports balance data from external source (e.g., from online device).
    /// </summary>
    /// <param name="balanceData">Balance data JSON</param>
    Task ImportBalanceDataAsync(string balanceData);

    /// <summary>
    /// Exports current balance data for external use.
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    /// <returns>Balance data JSON</returns>
    Task<string> ExportBalanceDataAsync(string walletAddress);

    /// <summary>
    /// Gets the last balance update timestamp.
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    /// <returns>Last update timestamp</returns>
    Task<DateTime?> GetLastBalanceUpdateAsync(string walletAddress);

    /// <summary>
    /// Gets the complete balance information including metadata.
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    /// <returns>Complete wallet balance information</returns>
    Task<WalletBalance> GetWalletBalanceAsync(string walletAddress);

    /// <summary>
    /// Calculates balance based on transaction history.
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    /// <param name="initialTrxBalance">Initial TRX balance</param>
    /// <param name="initialUsdtBalance">Initial USDT balance</param>
    /// <returns>Calculated balances</returns>
    Task<(decimal TrxBalance, decimal UsdtBalance)> CalculateBalanceFromTransactionsAsync(
        string walletAddress, decimal initialTrxBalance = 0, decimal initialUsdtBalance = 0);

    /// <summary>
    /// Updates balance based on a new transaction.
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    /// <param name="transaction">Transaction to process</param>
    Task UpdateBalanceFromTransactionAsync(string walletAddress, TronTransaction transaction);

    /// <summary>
    /// Validates balance data integrity.
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    /// <returns>True if balance data is valid</returns>
    Task<bool> ValidateBalanceIntegrityAsync(string walletAddress);

    /// <summary>
    /// Clears all cached balance data.
    /// </summary>
    Task ClearBalanceCacheAsync();

    /// <summary>
    /// Backs up balance data to a secure location.
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    /// <param name="backupPath">Optional backup path</param>
    /// <returns>Backup file path</returns>
    Task<string> BackupBalanceDataAsync(string walletAddress, string? backupPath = null);

    /// <summary>
    /// Restores balance data from backup.
    /// </summary>
    /// <param name="walletAddress">Wallet address</param>
    /// <param name="backupPath">Backup file path</param>
    Task RestoreBalanceDataAsync(string walletAddress, string backupPath);

    /// <summary>
    /// Event fired when balance is updated.
    /// </summary>
    event EventHandler<BalanceUpdatedEventArgs>? BalanceUpdated;
}

/// <summary>
/// Event arguments for balance update events.
/// </summary>
public class BalanceUpdatedEventArgs : EventArgs
{
    /// <summary>
    /// Wallet address that was updated.
    /// </summary>
    public string WalletAddress { get; set; } = "";

    /// <summary>
    /// Previous TRX balance.
    /// </summary>
    public decimal PreviousTrxBalance { get; set; }

    /// <summary>
    /// New TRX balance.
    /// </summary>
    public decimal NewTrxBalance { get; set; }

    /// <summary>
    /// Previous USDT balance.
    /// </summary>
    public decimal PreviousUsdtBalance { get; set; }

    /// <summary>
    /// New USDT balance.
    /// </summary>
    public decimal NewUsdtBalance { get; set; }

    /// <summary>
    /// Timestamp of the update.
    /// </summary>
    public DateTime UpdateTimestamp { get; set; }

    /// <summary>
    /// Whether this was a manual update.
    /// </summary>
    public bool IsManualUpdate { get; set; }
}
