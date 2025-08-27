using System.Numerics;
#nullable enable
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TronColdWallet.Core.Models;
using TronColdWallet.Models;
using UITransactionType = TronColdWallet.Models.TransactionType;

namespace TronColdWallet.Services;

/// <summary>
/// Service interface for transaction management operations.
/// </summary>
public interface ITransactionService
{
    /// <summary>
    /// Creates a new USDT transfer transaction.
    /// </summary>
    /// <param name="wallet">Wallet to create transaction from</param>
    /// <param name="toAddress">Recipient address</param>
    /// <param name="amount">Amount in USDT</param>
    /// <param name="feeLimit">Fee limit in TRX</param>
    /// <param name="memo">Optional memo</param>
    /// <returns>Created transaction</returns>
    Task<TronTransaction> CreateUsdtTransactionAsync(Wallet wallet, string toAddress, decimal amount, decimal feeLimit = 100m, string? memo = null);

    /// <summary>
    /// Creates a new TRX transfer transaction.
    /// </summary>
    /// <param name="wallet">Wallet to create transaction from</param>
    /// <param name="toAddress">Recipient address</param>
    /// <param name="amount">Amount in TRX</param>
    /// <param name="memo">Optional memo</param>
    /// <returns>Created transaction</returns>
    Task<TronTransaction> CreateTrxTransactionAsync(Wallet wallet, string toAddress, decimal amount, string? memo = null);

    /// <summary>
    /// Signs a transaction with the specified wallet.
    /// </summary>
    /// <param name="wallet">Wallet to sign transaction with</param>
    /// <param name="transaction">Transaction to sign</param>
    /// <returns>Signed transaction</returns>
    Task<TronTransaction> SignTransactionAsync(Wallet wallet, TronTransaction transaction);

    /// <summary>
    /// Verifies a transaction signature.
    /// </summary>
    /// <param name="wallet">Wallet to verify transaction against</param>
    /// <param name="transaction">Transaction to verify</param>
    /// <returns>True if signature is valid</returns>
    Task<bool> VerifyTransactionAsync(Wallet wallet, TronTransaction transaction);

    /// <summary>
    /// Exports a signed transaction for broadcasting.
    /// </summary>
    /// <param name="transaction">Signed transaction</param>
    /// <param name="filePath">Export file path</param>
    /// <returns>Export data as JSON string</returns>
    Task<string> ExportTransactionAsync(TronTransaction transaction, string? filePath = null);

    /// <summary>
    /// Imports transaction data from a file or JSON string.
    /// </summary>
    /// <param name="data">JSON data or file path</param>
    /// <returns>Imported transaction</returns>
    Task<TronTransaction> ImportTransactionAsync(string data);

    /// <summary>
    /// Estimates the fee for a transaction.
    /// </summary>
    /// <param name="transactionType">Type of transaction</param>
    /// <param name="isUrgent">Whether the transaction should be processed urgently</param>
    /// <returns>Estimated fee in TRX</returns>
    Task<decimal> EstimateFeeAsync(UITransactionType transactionType, bool isUrgent = false);

    /// <summary>
    /// Validates a TRON address.
    /// </summary>
    /// <param name="address">Address to validate</param>
    /// <returns>True if address is valid</returns>
    Task<bool> ValidateAddressAsync(string address);

    /// <summary>
    /// Gets the current wallet's transaction history (if available offline).
    /// </summary>
    /// <returns>List of transactions</returns>
    Task<IEnumerable<TronTransaction>> GetTransactionHistoryAsync();

    /// <summary>
    /// Saves a transaction to local history.
    /// </summary>
    /// <param name="transaction">Transaction to save</param>
    Task SaveTransactionAsync(TronTransaction transaction);

    /// <summary>
    /// Deletes a transaction from local history.
    /// </summary>
    /// <param name="transactionId">Transaction ID to delete</param>
    Task DeleteTransactionAsync(string transactionId);

    /// <summary>
    /// Gets pending (unsigned) transactions.
    /// </summary>
    /// <returns>List of pending transactions</returns>
    Task<IEnumerable<TronTransaction>> GetPendingTransactionsAsync();

    /// <summary>
    /// Clears all pending transactions.
    /// </summary>
    Task ClearPendingTransactionsAsync();

    /// <summary>
    /// Gets the USDT contract address for the current network.
    /// </summary>
    /// <returns>USDT contract address</returns>
    Task<string> GetUsdtContractAddressAsync();

    /// <summary>
    /// Validates transaction parameters before creation.
    /// </summary>
    /// <param name="toAddress">Recipient address</param>
    /// <param name="amount">Transaction amount</param>
    /// <param name="transactionType">Type of transaction</param>
    /// <returns>Validation result with error message if invalid</returns>
    Task<ValidationResult> ValidateTransactionParametersAsync(string toAddress, decimal amount, UITransactionType transactionType);

    /// <summary>
    /// Event raised when a transaction is created.
    /// </summary>
    event EventHandler<TransactionCreatedEventArgs>? TransactionCreated;

    /// <summary>
    /// Event raised when a transaction is signed.
    /// </summary>
    event EventHandler<TransactionSignedEventArgs>? TransactionSigned;
}

/// <summary>
/// Validation result for transaction parameters.
/// </summary>
public class ValidationResult
{
    public bool IsValid { get; set; }
    public string? ErrorMessage { get; set; }

    public static ValidationResult Success() => new() { IsValid = true };
    public static ValidationResult Failure(string errorMessage) => new() { IsValid = false, ErrorMessage = errorMessage };
}

/// <summary>
/// Event arguments for transaction created event.
/// </summary>
public class TransactionCreatedEventArgs : EventArgs
{
    public TronTransaction Transaction { get; set; } = null!;
}

/// <summary>
/// Event arguments for transaction signed event.
/// </summary>
public class TransactionSignedEventArgs : EventArgs
{
    public TronTransaction Transaction { get; set; } = null!;
}
