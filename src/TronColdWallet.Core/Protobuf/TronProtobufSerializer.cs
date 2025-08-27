using System;
using System.Collections.Generic;
using System.Numerics;
using TronColdWallet.Core.Models;
using TronColdWallet.Crypto;

namespace TronColdWallet.Core.Protobuf;

/// <summary>
/// Serializes TRON transactions to proper protobuf format compatible with TronGrid API.
/// Generates transactions that start with '0A' prefix as required by TRON protocol.
/// </summary>
public static class TronProtobufSerializer
{
    private const string USDT_CONTRACT_ADDRESS = "TR7NHqjeKQxGTCi8q8ZY4pL8otSzgjLj6t";
    private const string TRANSFER_METHOD_SIGNATURE = "a9059cbb"; // transfer(address,uint256)

    /// <summary>
    /// Serializes a TRON transaction to proper protobuf format.
    /// </summary>
    /// <param name="transaction">Transaction to serialize</param>
    /// <param name="contractData">Contract data for smart contract calls</param>
    /// <returns>Protobuf-serialized transaction data</returns>
    public static byte[] SerializeTransaction(TronTransaction transaction, byte[]? contractData = null)
    {
        if (transaction == null)
            throw new ArgumentNullException(nameof(transaction));

        // Create the raw transaction data
        var rawData = CreateTransactionRaw(transaction, contractData);
        
        // Serialize the raw data using proper protobuf encoding
        return SerializeTransactionRaw(rawData);
    }

    /// <summary>
    /// Serializes a complete signed transaction for broadcasting.
    /// </summary>
    /// <param name="transaction">Signed transaction</param>
    /// <param name="contractData">Contract data for smart contract calls</param>
    /// <returns>Complete transaction ready for broadcast</returns>
    public static byte[] SerializeSignedTransaction(TronTransaction transaction, byte[]? contractData = null)
    {
        if (transaction?.Signature == null)
            throw new ArgumentException("Transaction must be signed", nameof(transaction));

        var result = new List<byte>();

        // Field 1: raw_data (required)
        var rawData = CreateTransactionRaw(transaction, contractData);
        var rawDataBytes = SerializeTransactionRaw(rawData);

        result.AddRange(ProtobufEncoder.EncodeLengthDelimited(1, rawDataBytes));

        // Field 2: signature (repeated)
        result.AddRange(ProtobufEncoder.EncodeLengthDelimited(2, transaction.Signature));

        return result.ToArray();
    }

    /// <summary>
    /// Creates the raw transaction data structure.
    /// </summary>
    private static TransactionRawData CreateTransactionRaw(TronTransaction transaction, byte[]? contractData)
    {
        var rawData = new TransactionRawData
        {
            Timestamp = transaction.Timestamp,
            Expiration = transaction.Expiration,
            FeeLimit = transaction.FeeLimit,
            RefBlockNum = transaction.RefBlockNum
        };

        // Set reference block data
        if (!string.IsNullOrEmpty(transaction.RefBlockHash))
        {
            var refBlockHashBytes = Convert.FromHexString(transaction.RefBlockHash);
            rawData.RefBlockHash = refBlockHashBytes.AsSpan().Slice(8, 8).ToArray(); // Take bytes 8-15
            rawData.RefBlockBytes = refBlockHashBytes.AsSpan().Slice(6, 2).ToArray(); // Take bytes 6-7
        }

        // Add contract based on transaction type
        if (transaction.Type == TransactionType.TransferContract)
        {
            rawData.Contracts.Add(CreateTrxTransferContract(transaction));
        }
        else if (transaction.Type == TransactionType.TriggerSmartContract)
        {
            rawData.Contracts.Add(CreateTrc20TransferContract(transaction, contractData));
        }

        return rawData;
    }

    /// <summary>
    /// Creates a TRX transfer contract.
    /// </summary>
    private static ContractData CreateTrxTransferContract(TronTransaction transaction)
    {
        var result = new List<byte>();

        // Serialize TransferContract
        var ownerAddress = TronAddress.ToBytes(transaction.FromAddress);
        var toAddress = TronAddress.ToBytes(transaction.ToAddress);

        // Field 1: owner_address
        result.AddRange(ProtobufEncoder.EncodeLengthDelimited(1, ownerAddress));

        // Field 2: to_address
        result.AddRange(ProtobufEncoder.EncodeLengthDelimited(2, toAddress));

        // Field 3: amount
        result.AddRange(ProtobufEncoder.EncodeVarintField(3, (ulong)transaction.Amount));

        return new ContractData
        {
            Type = (int)ContractType.TransferContract,
            Parameter = result.ToArray()
        };
    }

    /// <summary>
    /// Creates a TRC20 token transfer contract.
    /// </summary>
    private static ContractData CreateTrc20TransferContract(TronTransaction transaction, byte[]? contractData)
    {
        var result = new List<byte>();

        // Serialize TriggerSmartContract
        var ownerAddress = TronAddress.ToBytes(transaction.FromAddress);
        var contractAddress = TronAddress.ToBytes(transaction.TokenContract ?? USDT_CONTRACT_ADDRESS);

        // Field 1: owner_address
        result.AddRange(ProtobufEncoder.EncodeLengthDelimited(1, ownerAddress));

        // Field 2: contract_address
        result.AddRange(ProtobufEncoder.EncodeLengthDelimited(2, contractAddress));

        // Field 3: call_value (0 for token transfers)
        result.AddRange(ProtobufEncoder.EncodeVarintField(3, 0));

        // Field 4: data (contract call data)
        if (contractData != null && contractData.Length > 0)
        {
            result.AddRange(ProtobufEncoder.EncodeLengthDelimited(4, contractData));
        }
        else
        {
            // If no contract data provided, generate it from transaction
            var generatedData = BuildTrc20TransferData(transaction.ToAddress, transaction.Amount);
            result.AddRange(ProtobufEncoder.EncodeLengthDelimited(4, generatedData));
        }

        // Field 5: call_token_value (0 for TRC20 transfers)
        result.AddRange(ProtobufEncoder.EncodeVarintField(5, 0));

        // Field 6: token_id (0 for TRC20 transfers)
        result.AddRange(ProtobufEncoder.EncodeVarintField(6, 0));

        return new ContractData
        {
            Type = (int)ContractType.TriggerSmartContract,
            Parameter = result.ToArray()
        };
    }

    /// <summary>
    /// Serializes the raw transaction data to protobuf format.
    /// </summary>
    private static byte[] SerializeTransactionRaw(TransactionRawData rawData)
    {
        var result = new List<byte>();

        // Field 1: ref_block_bytes
        if (rawData.RefBlockBytes != null && rawData.RefBlockBytes.Length > 0)
        {
            result.AddRange(ProtobufEncoder.EncodeLengthDelimited(1, rawData.RefBlockBytes));
        }

        // Field 2: ref_block_num
        if (rawData.RefBlockNum > 0)
        {
            result.AddRange(ProtobufEncoder.EncodeVarintField(2, (ulong)rawData.RefBlockNum));
        }

        // Field 3: ref_block_hash
        if (rawData.RefBlockHash != null && rawData.RefBlockHash.Length > 0)
        {
            result.AddRange(ProtobufEncoder.EncodeLengthDelimited(3, rawData.RefBlockHash));
        }

        // Field 4: expiration
        result.AddRange(ProtobufEncoder.EncodeVarintField(4, (ulong)rawData.Expiration));

        // Field 5: contract (repeated)
        foreach (var contract in rawData.Contracts)
        {
            var contractBytes = SerializeContract(contract);
            result.AddRange(ProtobufEncoder.EncodeLengthDelimited(5, contractBytes));
        }

        // Field 8: timestamp
        result.AddRange(ProtobufEncoder.EncodeVarintField(8, (ulong)rawData.Timestamp));

        // Field 9: fee_limit
        if (rawData.FeeLimit > 0)
        {
            result.AddRange(ProtobufEncoder.EncodeVarintField(9, (ulong)rawData.FeeLimit));
        }

        return result.ToArray();
    }

    /// <summary>
    /// Serializes a contract to protobuf format.
    /// </summary>
    private static byte[] SerializeContract(ContractData contract)
    {
        var result = new List<byte>();

        // Field 1: type
        result.AddRange(ProtobufEncoder.EncodeVarintField(1, (ulong)contract.Type));

        // Field 2: parameter (wrapped in protobuf Any type)
        if (contract.Parameter != null && contract.Parameter.Length > 0)
        {
            var anyWrappedParameter = WrapInProtobufAny(contract.Parameter, contract.Type);
            result.AddRange(ProtobufEncoder.EncodeLengthDelimited(2, anyWrappedParameter));
        }

        return result.ToArray();
    }

    /// <summary>
    /// Wraps contract parameter data in protobuf Any type format as required by TRON.
    /// </summary>
    private static byte[] WrapInProtobufAny(byte[] parameterData, int contractType)
    {
        var result = new List<byte>();

        // Field 1: type_url (string)
        var typeUrl = GetContractTypeUrl(contractType);
        var typeUrlBytes = System.Text.Encoding.UTF8.GetBytes(typeUrl);
        result.AddRange(ProtobufEncoder.EncodeLengthDelimited(1, typeUrlBytes));

        // Field 2: value (bytes)
        result.AddRange(ProtobufEncoder.EncodeLengthDelimited(2, parameterData));

        return result.ToArray();
    }

    /// <summary>
    /// Gets the type URL for a contract type as required by TRON protobuf Any wrapper.
    /// </summary>
    private static string GetContractTypeUrl(int contractType)
    {
        return contractType switch
        {
            (int)ContractType.TransferContract => "type.googleapis.com/protocol.TransferContract",
            (int)ContractType.TriggerSmartContract => "type.googleapis.com/protocol.TriggerSmartContract",
            (int)ContractType.AccountCreateContract => "type.googleapis.com/protocol.AccountCreateContract",
            (int)ContractType.FreezeBalanceContract => "type.googleapis.com/protocol.FreezeBalanceContract",
            (int)ContractType.UnfreezeBalanceContract => "type.googleapis.com/protocol.UnfreezeBalanceContract",
            _ => $"type.googleapis.com/protocol.Contract{contractType}"
        };
    }

    /// <summary>
    /// Builds TRC20 transfer contract data.
    /// </summary>
    public static byte[] BuildTrc20TransferData(string toAddress, BigInteger amount)
    {
        var data = new List<byte>();

        // Method signature: transfer(address,uint256)
        data.AddRange(Convert.FromHexString(TRANSFER_METHOD_SIGNATURE));

        // Convert TRON address to hex and pad to 32 bytes
        var toAddressHex = TronAddress.ToHex(toAddress);
        var toAddressBytes = Convert.FromHexString(toAddressHex); // No 0x prefix in ToHex output
        var paddedAddress = new byte[32];
        // Skip TRON prefix (first byte), copy remaining 20 bytes to the end of 32-byte array
        Array.Copy(toAddressBytes, 1, paddedAddress, 12, 20);
        data.AddRange(paddedAddress);

        // Convert amount to 32-byte big-endian format
        var amountBytes = amount.ToByteArray(isUnsigned: true, isBigEndian: true);
        var paddedAmount = new byte[32];
        Array.Copy(amountBytes, 0, paddedAmount, 32 - amountBytes.Length, amountBytes.Length);
        data.AddRange(paddedAmount);

        return data.ToArray();
    }

    /// <summary>
    /// Internal data structure for raw transaction data.
    /// </summary>
    private class TransactionRawData
    {
        public byte[]? RefBlockBytes { get; set; }
        public long RefBlockNum { get; set; }
        public byte[]? RefBlockHash { get; set; }
        public long Expiration { get; set; }
        public List<ContractData> Contracts { get; set; } = new List<ContractData>();
        public long Timestamp { get; set; }
        public long FeeLimit { get; set; }
    }

    /// <summary>
    /// Internal data structure for contract data.
    /// </summary>
    private class ContractData
    {
        public int Type { get; set; }
        public byte[]? Parameter { get; set; }
    }
}
