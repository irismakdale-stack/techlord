using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using NBitcoin;
using TronColdWallet.Core.Models;
using TronColdWallet.Core.Protobuf;
using TronColdWallet.Crypto;

namespace TronColdWallet.Core.Services;

/// <summary>
/// Builds and serializes TRON transactions for offline signing.
/// Implements TRON's protobuf-based transaction format.
/// </summary>
public class TronTransactionBuilder
{
    private const string USDT_CONTRACT_ADDRESS = "TR7NHqjeKQxGTCi8q8ZY4pL8otSzgjLj6t";
    private const string TRANSFER_METHOD_SIGNATURE = "a9059cbb"; // transfer(address,uint256)

    /// <summary>
    /// Builds a TRC20 USDT transfer transaction.
    /// </summary>
    /// <param name="fromAddress">Sender address</param>
    /// <param name="toAddress">Recipient address</param>
    /// <param name="amount">Amount in micro-USDT (6 decimals)</param>
    /// <param name="refBlockHash">Reference block hash</param>
    /// <param name="refBlockNum">Reference block number</param>
    /// <param name="feeLimit">Fee limit in SUN</param>
    /// <returns>Built transaction ready for signing</returns>
    public TronTransaction BuildUsdtTransfer(
        string fromAddress,
        string toAddress,
        BigInteger amount,
        string refBlockHash,
        long refBlockNum,
        long feeLimit = 100_000_000)
    {
        if (string.IsNullOrEmpty(fromAddress))
            throw new ArgumentException("From address cannot be null or empty", nameof(fromAddress));
        if (string.IsNullOrEmpty(toAddress))
            throw new ArgumentException("To address cannot be null or empty", nameof(toAddress));
        if (amount <= 0)
            throw new ArgumentException("Amount must be positive", nameof(amount));

        var transaction = TronTransaction.CreateUsdtTransfer(
            fromAddress, toAddress, amount, USDT_CONTRACT_ADDRESS, feeLimit);

        transaction.RefBlockHash = refBlockHash;
        transaction.RefBlockNum = refBlockNum;

        // Ensure transaction ID is set
        if (string.IsNullOrEmpty(transaction.TxId))
        {
            transaction.TxId = GenerateTransactionId();
        }

        // Build the smart contract call data
        var contractData = TronProtobufSerializer.BuildTrc20TransferData(toAddress, amount);

        // Serialize the transaction using proper protobuf format
        transaction.RawData = TronProtobufSerializer.SerializeTransaction(transaction, contractData);

        return transaction;
    }

    /// <summary>
    /// Builds a TRX transfer transaction.
    /// </summary>
    /// <param name="fromAddress">Sender address</param>
    /// <param name="toAddress">Recipient address</param>
    /// <param name="amount">Amount in SUN</param>
    /// <param name="refBlockHash">Reference block hash</param>
    /// <param name="refBlockNum">Reference block number</param>
    /// <returns>Built transaction ready for signing</returns>
    public TronTransaction BuildTrxTransfer(
        string fromAddress,
        string toAddress,
        BigInteger amount,
        string refBlockHash,
        long refBlockNum)
    {
        if (string.IsNullOrEmpty(fromAddress))
            throw new ArgumentException("From address cannot be null or empty", nameof(fromAddress));
        if (string.IsNullOrEmpty(toAddress))
            throw new ArgumentException("To address cannot be null or empty", nameof(toAddress));
        if (amount <= 0)
            throw new ArgumentException("Amount must be positive", nameof(amount));

        var transaction = TronTransaction.CreateTrxTransfer(fromAddress, toAddress, amount);
        transaction.RefBlockHash = refBlockHash;
        transaction.RefBlockNum = refBlockNum;

        // Ensure transaction ID is set
        if (string.IsNullOrEmpty(transaction.TxId))
        {
            transaction.TxId = GenerateTransactionId();
        }

        // Serialize the transaction using proper protobuf format
        transaction.RawData = TronProtobufSerializer.SerializeTransaction(transaction, null);

        return transaction;
    }

    /// <summary>
    /// Signs a transaction with the provided private key.
    /// </summary>
    /// <param name="transaction">Transaction to sign</param>
    /// <param name="privateKey">32-byte private key</param>
    /// <returns>Signed transaction</returns>
    public TronTransaction SignTransaction(TronTransaction transaction, byte[] privateKey)
    {
        if (transaction == null)
            throw new ArgumentNullException(nameof(transaction));
        if (privateKey == null)
            throw new ArgumentNullException(nameof(privateKey));
        if (privateKey.Length != 32)
            throw new ArgumentException("Private key must be 32 bytes", nameof(privateKey));
        if (transaction.RawData == null)
            throw new ArgumentException("Transaction must have raw data", nameof(transaction));

        // Calculate transaction hash
        var txHash = CalculateTransactionHash(transaction.RawData);

        // Sign the hash using TronCryptography
        var key = new Key(privateKey);
        var signature = TronCryptography.SignWithRecovery(txHash, key);

        // Convert to TRON signature format (65 bytes: r + s + v)
        transaction.Signature = signature.ToBytes();

        return transaction;
    }

    /// <summary>
    /// Verifies a transaction signature.
    /// </summary>
    /// <param name="transaction">Signed transaction</param>
    /// <param name="publicKey">Public key to verify against</param>
    /// <returns>True if signature is valid</returns>
    public bool VerifyTransaction(TronTransaction transaction, byte[] publicKey)
    {
        if (transaction?.RawData == null || transaction.Signature == null)
            return false;

        try
        {
            var txHash = CalculateTransactionHash(transaction.RawData);
            
            // Extract r, s, v from signature
            if (transaction.Signature.Length != 65)
                return false;

            var r = new BigInteger(transaction.Signature.AsSpan(0, 32), isUnsigned: true, isBigEndian: true);
            var s = new BigInteger(transaction.Signature.AsSpan(32, 32), isUnsigned: true, isBigEndian: true);
            var v = transaction.Signature[64];

            // Use TronCryptography for signature verification
            var tronSignature = TronSignature.FromBytes(transaction.Signature);
            var recoveredKey = TronCryptography.RecoverPublicKey(txHash, tronSignature.Signature, tronSignature.RecoveryId);
            return recoveredKey != null && recoveredKey.ToBytes().SequenceEqual(publicKey);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Exports a signed transaction for broadcasting in proper TRON protobuf format.
    /// </summary>
    /// <param name="transaction">Signed transaction</param>
    /// <returns>Transaction data ready for broadcast (starts with '0A' prefix)</returns>
    public byte[] ExportForBroadcast(TronTransaction transaction)
    {
        if (transaction?.RawData == null || transaction.Signature == null)
            throw new ArgumentException("Transaction must be signed", nameof(transaction));

        // Create complete signed transaction using the existing RawData
        var result = new List<byte>();

        // Field 1: raw_data (use the already serialized RawData)
        result.AddRange(ProtobufEncoder.EncodeLengthDelimited(1, transaction.RawData));

        // Field 2: signature (repeated)
        result.AddRange(ProtobufEncoder.EncodeLengthDelimited(2, transaction.Signature));

        var broadcastData = result.ToArray();

        // Validate that the transaction starts with '0A' prefix (TRON protobuf requirement)
        ValidateTransactionFormat(broadcastData);

        return broadcastData;
    }

    /// <summary>
    /// Validates that the transaction data is in proper TRON protobuf format.
    /// </summary>
    /// <param name="transactionData">Transaction data to validate</param>
    /// <exception cref="InvalidOperationException">Thrown if transaction format is invalid</exception>
    private static void ValidateTransactionFormat(byte[] transactionData)
    {
        if (transactionData == null || transactionData.Length == 0)
            throw new InvalidOperationException("Transaction data cannot be null or empty");

        // TRON transactions must start with 0x0A (field 1, length-delimited for raw_data)
        if (transactionData[0] != 0x0A)
        {
            var hexData = Convert.ToHexString(transactionData);
            var prefix = hexData.Length >= 4 ? hexData.Substring(0, 4) : hexData;
            throw new InvalidOperationException(
                $"Invalid TRON transaction format. Expected transaction to start with '0A' but got '{prefix}'. " +
                $"This indicates a protobuf serialization error. The transaction is not compatible with TronGrid API.");
        }

        // Additional validation: minimum length check
        if (transactionData.Length < 10)
        {
            throw new InvalidOperationException(
                $"Transaction data too short ({transactionData.Length} bytes). " +
                "Valid TRON transactions must be at least 10 bytes long.");
        }
    }





    private byte[] CalculateTransactionHash(byte[] rawData)
    {
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        return sha256.ComputeHash(rawData);
    }

    /// <summary>
    /// Generates a unique transaction ID for offline tracking.
    /// </summary>
    /// <returns>Unique transaction ID</returns>
    private static string GenerateTransactionId()
    {
        // Generate a unique ID based on timestamp and random bytes
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var random = new Random();
        var randomBytes = new byte[16];
        random.NextBytes(randomBytes);

        var combined = BitConverter.GetBytes(timestamp).Concat(randomBytes).ToArray();
        var hash = System.Security.Cryptography.SHA256.HashData(combined);

        return Convert.ToHexString(hash)[..32].ToLowerInvariant();
    }
}
