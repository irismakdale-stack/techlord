#nullable enable
using System;
using System.Numerics;
using TronColdWallet.Core.Models;

namespace TronColdWallet.Extensions;

/// <summary>
/// Extension methods for TronTransaction to provide additional properties and conversions.
/// </summary>
public static class TronTransactionExtensions
{
    /// <summary>
    /// Gets the transaction fee in TRX units.
    /// </summary>
    /// <param name="transaction">Transaction</param>
    /// <returns>Fee in TRX</returns>
    public static decimal GetFeeInTrx(this TronTransaction transaction)
    {
        return ConvertFromSun(transaction.FeeLimit);
    }

    /// <summary>
    /// Gets the transaction fee in display units (TRX).
    /// </summary>
    /// <param name="transaction">Transaction</param>
    /// <returns>Fee in TRX</returns>
    public static decimal GetFeeInDisplayUnits(this TronTransaction transaction)
    {
        return ConvertFromSun(transaction.FeeLimit);
    }

    /// <summary>
    /// Gets the transaction amount in display units (TRX or USDT).
    /// </summary>
    /// <param name="transaction">Transaction</param>
    /// <returns>Amount in display units</returns>
    public static decimal GetAmountInDisplayUnits(this TronTransaction transaction)
    {
        if (transaction.Type == TransactionType.TriggerSmartContract)
        {
            // USDT has 6 decimals
            return ConvertFromMicroUsdt(transaction.Amount);
        }
        else
        {
            // TRX has 6 decimals (SUN)
            return ConvertFromSun(transaction.Amount);
        }
    }

    /// <summary>
    /// Gets the transaction timestamp as DateTime.
    /// </summary>
    /// <param name="transaction">Transaction</param>
    /// <returns>DateTime representation of timestamp</returns>
    public static DateTime GetTimestampAsDateTime(this TronTransaction transaction)
    {
        return DateTimeOffset.FromUnixTimeMilliseconds(transaction.Timestamp).DateTime;
    }

    /// <summary>
    /// Sets the transaction timestamp from DateTime.
    /// </summary>
    /// <param name="transaction">Transaction</param>
    /// <param name="dateTime">DateTime to set</param>
    public static void SetTimestampFromDateTime(this TronTransaction transaction, DateTime dateTime)
    {
        transaction.Timestamp = new DateTimeOffset(dateTime).ToUnixTimeMilliseconds();
    }

    /// <summary>
    /// Gets a simulated block number based on timestamp (for offline use).
    /// </summary>
    /// <param name="transaction">Transaction</param>
    /// <returns>Estimated block number</returns>
    public static long GetEstimatedBlockNumber(this TronTransaction transaction)
    {
        // Estimate block number based on timestamp
        // TRON produces blocks every 3 seconds approximately
        // Genesis block was around January 1, 2018
        var genesisTime = new DateTime(2018, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var transactionTime = GetTimestampAsDateTime(transaction);
        
        if (transactionTime < genesisTime)
            return 0;

        var timeDiff = transactionTime - genesisTime;
        var estimatedBlockNumber = (long)(timeDiff.TotalSeconds / 3);
        
        return Math.Max(0, estimatedBlockNumber);
    }

    /// <summary>
    /// Creates a transaction for balance tracking purposes.
    /// </summary>
    /// <param name="txId">Transaction ID</param>
    /// <param name="fromAddress">From address</param>
    /// <param name="toAddress">To address</param>
    /// <param name="amount">Amount in display units</param>
    /// <param name="fee">Fee in TRX</param>
    /// <param name="type">Transaction type</param>
    /// <param name="timestamp">Transaction timestamp</param>
    /// <returns>TronTransaction for balance tracking</returns>
    public static TronTransaction CreateForBalanceTracking(
        string txId,
        string fromAddress,
        string toAddress,
        decimal amount,
        decimal fee,
        TransactionType type,
        DateTime timestamp)
    {
        var transaction = new TronTransaction
        {
            TxId = txId,
            FromAddress = fromAddress,
            ToAddress = toAddress,
            Type = type,
            Status = TransactionStatus.Confirmed,
            FeeLimit = (long)ConvertToSun(fee)
        };

        if (type == TransactionType.TriggerSmartContract)
        {
            transaction.Amount = ConvertToMicroUsdt(amount);
            transaction.TokenContract = "TR7NHqjeKQxGTCi8q8ZY4pL8otSzgjLj6t"; // USDT contract
        }
        else
        {
            transaction.Amount = ConvertToSun(amount);
        }

        transaction.SetTimestampFromDateTime(timestamp);
        return transaction;
    }

    /// <summary>
    /// Checks if this transaction affects the given wallet address.
    /// </summary>
    /// <param name="transaction">Transaction</param>
    /// <param name="walletAddress">Wallet address to check</param>
    /// <returns>True if transaction affects the wallet</returns>
    public static bool AffectsWallet(this TronTransaction transaction, string walletAddress)
    {
        return string.Equals(transaction.FromAddress, walletAddress, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(transaction.ToAddress, walletAddress, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Determines if this is an incoming transaction for the given wallet.
    /// </summary>
    /// <param name="transaction">Transaction</param>
    /// <param name="walletAddress">Wallet address</param>
    /// <returns>True if incoming transaction</returns>
    public static bool IsIncomingFor(this TronTransaction transaction, string walletAddress)
    {
        return string.Equals(transaction.ToAddress, walletAddress, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Determines if this is an outgoing transaction for the given wallet.
    /// </summary>
    /// <param name="transaction">Transaction</param>
    /// <param name="walletAddress">Wallet address</param>
    /// <returns>True if outgoing transaction</returns>
    public static bool IsOutgoingFor(this TronTransaction transaction, string walletAddress)
    {
        return string.Equals(transaction.FromAddress, walletAddress, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Gets a human-readable description of the transaction.
    /// </summary>
    /// <param name="transaction">Transaction</param>
    /// <param name="walletAddress">Reference wallet address</param>
    /// <returns>Transaction description</returns>
    public static string GetDescription(this TronTransaction transaction, string walletAddress)
    {
        var amount = transaction.GetAmountInDisplayUnits();
        var currency = transaction.Type == TransactionType.TriggerSmartContract ? "USDT" : "TRX";
        
        if (transaction.IsIncomingFor(walletAddress))
        {
            return $"Received {amount:F6} {currency} from {transaction.FromAddress}";
        }
        else if (transaction.IsOutgoingFor(walletAddress))
        {
            return $"Sent {amount:F6} {currency} to {transaction.ToAddress}";
        }
        else
        {
            return $"Transfer {amount:F6} {currency} from {transaction.FromAddress} to {transaction.ToAddress}";
        }
    }

    private static decimal ConvertFromSun(BigInteger sun)
    {
        return (decimal)sun / 1_000_000m;
    }

    private static decimal ConvertFromMicroUsdt(BigInteger microUsdt)
    {
        return (decimal)microUsdt / 1_000_000m;
    }

    private static BigInteger ConvertToSun(decimal trx)
    {
        return new BigInteger(trx * 1_000_000m);
    }

    private static BigInteger ConvertToMicroUsdt(decimal usdt)
    {
        return new BigInteger(usdt * 1_000_000m);
    }
}
