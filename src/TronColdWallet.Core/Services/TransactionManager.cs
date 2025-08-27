using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using TronColdWallet.Core.Models;
using TronColdWallet.Core.Protobuf;
using TronColdWallet.Crypto;

namespace TronColdWallet.Core.Services;

/// <summary>
/// Manages transaction creation, signing, and export/import operations for offline cold wallet functionality.
/// </summary>
public class TransactionManager
{
    private readonly TronTransactionBuilder _transactionBuilder;
    private readonly ILogger<TransactionManager> _logger;
    private readonly List<TronTransaction> _pendingTransactions;

    public TransactionManager(ILogger<TransactionManager> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _transactionBuilder = new TronTransactionBuilder();
        _pendingTransactions = new List<TronTransaction>();
    }

    /// <summary>
    /// Creates a new USDT transfer transaction.
    /// </summary>
    /// <param name="fromAddress">Sender address</param>
    /// <param name="toAddress">Recipient address</param>
    /// <param name="amount">Amount in USDT (will be converted to micro-USDT)</param>
    /// <param name="refBlockHash">Reference block hash from online device</param>
    /// <param name="refBlockNum">Reference block number from online device</param>
    /// <param name="feeLimit">Fee limit in TRX (will be converted to SUN)</param>
    /// <returns>Created transaction</returns>
    public TronTransaction CreateUsdtTransaction(
        string fromAddress,
        string toAddress,
        decimal amount,
        string refBlockHash,
        long refBlockNum,
        decimal feeLimit = 100m)
    {
        try
        {
            _logger.LogInformation("Creating USDT transaction from {From} to {To} for {Amount} USDT", 
                fromAddress, toAddress, amount);

            // Validate inputs
            if (!TronAddress.IsValidAddress(fromAddress))
                throw new ArgumentException("Invalid sender address", nameof(fromAddress));
            
            if (!TronAddress.IsValidAddress(toAddress))
                throw new ArgumentException("Invalid recipient address", nameof(toAddress));

            if (amount <= 0)
                throw new ArgumentException("Amount must be positive", nameof(amount));

            if (string.IsNullOrEmpty(refBlockHash))
                throw new ArgumentException("Reference block hash is required", nameof(refBlockHash));

            // Convert USDT to micro-USDT (6 decimals)
            var microUsdtAmount = new BigInteger(amount * 1_000_000m);
            
            // Convert TRX to SUN (6 decimals)
            var feeLimitSun = (long)(feeLimit * 1_000_000m);

            var transaction = _transactionBuilder.BuildUsdtTransfer(
                fromAddress, toAddress, microUsdtAmount, refBlockHash, refBlockNum, feeLimitSun);

            _pendingTransactions.Add(transaction);

            _logger.LogInformation("USDT transaction created successfully. Amount: {Amount} micro-USDT, Fee limit: {FeeLimit} SUN", 
                microUsdtAmount, feeLimitSun);

            return transaction;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create USDT transaction");
            throw;
        }
    }

    /// <summary>
    /// Creates a new TRX transfer transaction.
    /// </summary>
    /// <param name="fromAddress">Sender address</param>
    /// <param name="toAddress">Recipient address</param>
    /// <param name="amount">Amount in TRX</param>
    /// <param name="refBlockHash">Reference block hash from online device</param>
    /// <param name="refBlockNum">Reference block number from online device</param>
    /// <returns>Created transaction</returns>
    public TronTransaction CreateTrxTransaction(
        string fromAddress,
        string toAddress,
        decimal amount,
        string refBlockHash,
        long refBlockNum)
    {
        try
        {
            _logger.LogInformation("Creating TRX transaction from {From} to {To} for {Amount} TRX", 
                fromAddress, toAddress, amount);

            // Validate inputs
            if (!TronAddress.IsValidAddress(fromAddress))
                throw new ArgumentException("Invalid sender address", nameof(fromAddress));
            
            if (!TronAddress.IsValidAddress(toAddress))
                throw new ArgumentException("Invalid recipient address", nameof(toAddress));

            if (amount <= 0)
                throw new ArgumentException("Amount must be positive", nameof(amount));

            if (string.IsNullOrEmpty(refBlockHash))
                throw new ArgumentException("Reference block hash is required", nameof(refBlockHash));

            // Convert TRX to SUN (6 decimals)
            var sunAmount = new BigInteger(amount * 1_000_000m);

            var transaction = _transactionBuilder.BuildTrxTransfer(
                fromAddress, toAddress, sunAmount, refBlockHash, refBlockNum);

            _pendingTransactions.Add(transaction);

            _logger.LogInformation("TRX transaction created successfully. Amount: {Amount} SUN", sunAmount);

            return transaction;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create TRX transaction");
            throw;
        }
    }

    /// <summary>
    /// Signs a transaction with the provided private key.
    /// </summary>
    /// <param name="transaction">Transaction to sign</param>
    /// <param name="privateKey">Private key for signing</param>
    /// <returns>Signed transaction</returns>
    public TronTransaction SignTransaction(TronTransaction transaction, byte[] privateKey)
    {
        try
        {
            _logger.LogInformation("Signing transaction for address {Address}", transaction.FromAddress);

            if (transaction == null)
                throw new ArgumentNullException(nameof(transaction));

            if (privateKey == null || privateKey.Length != 32)
                throw new ArgumentException("Invalid private key", nameof(privateKey));

            // Verify the private key corresponds to the from address
            var expectedAddress = TronAddress.GenerateAddressFromPrivateKey(privateKey);
            if (expectedAddress != transaction.FromAddress)
            {
                throw new ArgumentException("Private key does not match transaction sender address");
            }

            var signedTransaction = _transactionBuilder.SignTransaction(transaction, privateKey);

            _logger.LogInformation("Transaction signed successfully");

            return signedTransaction;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to sign transaction");
            throw;
        }
        finally
        {
            // Clear private key from memory
            if (privateKey != null)
            {
                SecureMemory.Clear(privateKey);
            }
        }
    }

    /// <summary>
    /// Exports a signed transaction for broadcasting on an online device.
    /// </summary>
    /// <param name="transaction">Signed transaction</param>
    /// <param name="filePath">File path to save the transaction</param>
    /// <returns>Export data as JSON string</returns>
    public string ExportTransaction(TronTransaction transaction, string? filePath = null)
    {
        try
        {
            _logger.LogInformation("Exporting transaction for broadcasting");

            if (transaction == null)
                throw new ArgumentNullException(nameof(transaction));

            if (!transaction.IsSigned)
                throw new ArgumentException("Transaction must be signed before export", nameof(transaction));

            // Create export data structure
            var exportData = new
            {
                Transaction = transaction,
                BroadcastData = Convert.ToHexString(_transactionBuilder.ExportForBroadcast(transaction)),
                ExportedAt = DateTimeOffset.UtcNow,
                Version = "1.0"
            };

            var json = JsonSerializer.Serialize(exportData, new JsonSerializerOptions 
            { 
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            // Save to file if path provided
            if (!string.IsNullOrEmpty(filePath))
            {
                File.WriteAllText(filePath, json);
                _logger.LogInformation("Transaction exported to file: {FilePath}", filePath);
            }

            _logger.LogInformation("Transaction exported successfully");

            return json;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export transaction");
            throw;
        }
    }

    /// <summary>
    /// Creates a TRON protocol-compliant transaction structure for export.
    /// </summary>
    /// <param name="transaction">Internal transaction object</param>
    /// <returns>TRON protocol transaction structure</returns>
    private object CreateTronProtocolTransaction(TronTransaction transaction)
    {
        // Create the contract object based on transaction type
        var contract = CreateTronProtocolContract(transaction);

        // Create the raw_data structure
        var rawData = new
        {
            contract = new[] { contract },
            ref_block_bytes = GetRefBlockBytes(transaction.RefBlockHash),
            ref_block_hash = GetRefBlockHash(transaction.RefBlockHash),
            expiration = transaction.Expiration,
            timestamp = transaction.Timestamp,
            fee_limit = transaction.FeeLimit
        };

        // Create the complete transaction structure
        return new
        {
            txID = transaction.TxId,
            raw_data = rawData,
            signature = new[] { Convert.ToBase64String(transaction.Signature ?? Array.Empty<byte>()) }
        };
    }

    /// <summary>
    /// Creates a TRON protocol-compliant contract object.
    /// </summary>
    /// <param name="transaction">Transaction to create contract for</param>
    /// <returns>Contract object</returns>
    private object CreateTronProtocolContract(TronTransaction transaction)
    {
        if (transaction.Type == TransactionType.TransferContract)
        {
            // TRX transfer contract
            return new
            {
                parameter = new
                {
                    value = new
                    {
                        amount = (long)transaction.Amount,
                        owner_address = TronAddress.ToHex(transaction.FromAddress),
                        to_address = TronAddress.ToHex(transaction.ToAddress)
                    },
                    type_url = "type.googleapis.com/protocol.TransferContract"
                },
                type = "TransferContract"
            };
        }
        else if (transaction.Type == TransactionType.TriggerSmartContract)
        {
            // TRC20 token transfer contract
            var contractData = TronProtobufSerializer.BuildTrc20TransferData(
                transaction.ToAddress,
                transaction.Amount
            );

            return new
            {
                parameter = new
                {
                    value = new
                    {
                        owner_address = TronAddress.ToHex(transaction.FromAddress),
                        contract_address = TronAddress.ToHex(transaction.TokenContract ?? "TR7NHqjeKQxGTCi8q8ZY4pL8otSzgjLj6t"),
                        call_value = 0,
                        data = Convert.ToHexString(contractData).ToLowerInvariant(),
                        call_token_value = 0,
                        token_id = 0
                    },
                    type_url = "type.googleapis.com/protocol.TriggerSmartContract"
                },
                type = "TriggerSmartContract"
            };
        }

        throw new ArgumentException($"Unsupported transaction type: {transaction.Type}");
    }

    /// <summary>
    /// Extracts ref_block_bytes from reference block hash.
    /// </summary>
    /// <param name="refBlockHash">Reference block hash</param>
    /// <returns>ref_block_bytes as hex string</returns>
    private string GetRefBlockBytes(string? refBlockHash)
    {
        if (string.IsNullOrEmpty(refBlockHash))
            return "0000";

        try
        {
            var hashBytes = Convert.FromHexString(refBlockHash);
            if (hashBytes.Length >= 8)
            {
                // Take bytes 6-7 (2 bytes)
                return Convert.ToHexString(hashBytes.AsSpan().Slice(6, 2)).ToLowerInvariant();
            }
        }
        catch
        {
            // Fall back to default
        }

        return "0000";
    }

    /// <summary>
    /// Extracts ref_block_hash from reference block hash.
    /// </summary>
    /// <param name="refBlockHash">Reference block hash</param>
    /// <returns>ref_block_hash as hex string</returns>
    private string GetRefBlockHash(string? refBlockHash)
    {
        if (string.IsNullOrEmpty(refBlockHash))
            return "0000000000000000";

        try
        {
            var hashBytes = Convert.FromHexString(refBlockHash);
            if (hashBytes.Length >= 16)
            {
                // Take bytes 8-15 (8 bytes)
                return Convert.ToHexString(hashBytes.AsSpan().Slice(8, 8)).ToLowerInvariant();
            }
        }
        catch
        {
            // Fall back to default
        }

        return "0000000000000000";
    }

    /// <summary>
    /// Imports transaction data from an online device.
    /// </summary>
    /// <param name="json">JSON transaction data</param>
    /// <returns>Imported transaction</returns>
    public TronTransaction ImportTransaction(string json)
    {
        try
        {
            _logger.LogInformation("Importing transaction data");

            if (string.IsNullOrEmpty(json))
                throw new ArgumentException("JSON data cannot be null or empty", nameof(json));

            var transaction = TronTransaction.FromJson(json);

            if (!transaction.IsValid())
                throw new ArgumentException("Invalid transaction data", nameof(json));

            _logger.LogInformation("Transaction imported successfully");

            return transaction;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import transaction");
            throw;
        }
    }

    /// <summary>
    /// Imports transaction data from a file.
    /// </summary>
    /// <param name="filePath">Path to the transaction file</param>
    /// <returns>Imported transaction</returns>
    public TronTransaction ImportTransactionFromFile(string filePath)
    {
        try
        {
            _logger.LogInformation("Importing transaction from file: {FilePath}", filePath);

            if (string.IsNullOrEmpty(filePath))
                throw new ArgumentException("File path cannot be null or empty", nameof(filePath));

            if (!File.Exists(filePath))
                throw new FileNotFoundException("Transaction file not found", filePath);

            var json = File.ReadAllText(filePath);
            return ImportTransaction(json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import transaction from file");
            throw;
        }
    }

    /// <summary>
    /// Verifies a transaction signature.
    /// </summary>
    /// <param name="transaction">Transaction to verify</param>
    /// <param name="publicKey">Public key to verify against</param>
    /// <returns>True if signature is valid</returns>
    public bool VerifyTransaction(TronTransaction transaction, byte[] publicKey)
    {
        try
        {
            _logger.LogInformation("Verifying transaction signature");

            var isValid = _transactionBuilder.VerifyTransaction(transaction, publicKey);

            _logger.LogInformation("Transaction signature verification result: {IsValid}", isValid);

            return isValid;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to verify transaction");
            return false;
        }
    }

    /// <summary>
    /// Gets all pending transactions.
    /// </summary>
    /// <returns>List of pending transactions</returns>
    public IReadOnlyList<TronTransaction> GetPendingTransactions()
    {
        return _pendingTransactions.AsReadOnly();
    }

    /// <summary>
    /// Removes a transaction from the pending list.
    /// </summary>
    /// <param name="transaction">Transaction to remove</param>
    public void RemovePendingTransaction(TronTransaction transaction)
    {
        if (transaction != null)
        {
            _pendingTransactions.Remove(transaction);
            _logger.LogInformation("Removed transaction from pending list");
        }
    }

    /// <summary>
    /// Clears all pending transactions.
    /// </summary>
    public void ClearPendingTransactions()
    {
        _pendingTransactions.Clear();
        _logger.LogInformation("Cleared all pending transactions");
    }

    /// <summary>
    /// Estimates the fee for a transaction based on its type and complexity.
    /// </summary>
    /// <param name="transactionType">Type of transaction</param>
    /// <param name="isUrgent">Whether the transaction should be processed urgently</param>
    /// <returns>Estimated fee in TRX</returns>
    public decimal EstimateFee(TransactionType transactionType, bool isUrgent = false)
    {
        decimal baseFee = transactionType switch
        {
            TransactionType.TransferContract => 1.0m, // 1 TRX for TRX transfers
            TransactionType.TriggerSmartContract => 50.0m, // 50 TRX for TRC20 transfers
            _ => 10.0m
        };

        if (isUrgent)
        {
            baseFee *= 2; // Double fee for urgent transactions
        }

        return baseFee;
    }
}
