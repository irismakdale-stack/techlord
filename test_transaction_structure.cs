using System;
using System.Numerics;
using TronColdWallet.Core.Models;
using TronColdWallet.Core.Services;
using TronColdWallet.Core.Protobuf;

class Program
{
    static void Main()
    {
        Console.WriteLine("Testing TRON Transaction Structure...");
        
        // Create a test TRX transaction
        var transaction = TronTransaction.CreateTrxTransfer(
            "TDCGvypU1eM8PWurwLoYnpKfTTAkFVnqZH",
            "TLqhZWWPtBKGNhMJgHAq8rASEj7e14DsGU", 
            new BigInteger(1000000) // 1 TRX in SUN
        );
        
        // Set reference block data
        transaction.RefBlockHash = "0000000000000000000000000000000000000000000000000000000000000000";
        transaction.RefBlockNum = 12345;
        
        // Serialize the transaction
        var rawData = TronProtobufSerializer.SerializeTransaction(transaction, null);
        
        Console.WriteLine($"Transaction ID: {transaction.TxId}");
        Console.WriteLine($"From: {transaction.FromAddress}");
        Console.WriteLine($"To: {transaction.ToAddress}");
        Console.WriteLine($"Amount: {transaction.Amount} SUN");
        Console.WriteLine($"Type: {transaction.Type}");
        Console.WriteLine($"Raw Data Length: {rawData?.Length ?? 0} bytes");
        Console.WriteLine($"Raw Data (hex): {(rawData != null ? Convert.ToHexString(rawData) : "null")}");
        
        // Test USDT transaction
        Console.WriteLine("\n--- Testing USDT Transaction ---");
        
        var usdtTransaction = new TronTransaction
        {
            TxId = Guid.NewGuid().ToString("N")[..32],
            FromAddress = "TDCGvypU1eM8PWurwLoYnpKfTTAkFVnqZH",
            ToAddress = "TLqhZWWPtBKGNhMJgHAq8rASEj7e14DsGU",
            Amount = new BigInteger(1000000), // 1 USDT in micro-USDT
            Type = TransactionType.TriggerSmartContract,
            TokenContract = "TR7NHqjeKQxGTCi8q8ZY4pL8otSzgjLj6t",
            FeeLimit = 10_000_000,
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            Expiration = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeMilliseconds(),
            RefBlockHash = "0000000000000000000000000000000000000000000000000000000000000000",
            RefBlockNum = 12345
        };
        
        // Build contract data for USDT transfer
        var contractData = TronProtobufSerializer.BuildTrc20TransferData(
            usdtTransaction.ToAddress, 
            usdtTransaction.Amount
        );
        
        // Serialize USDT transaction
        var usdtRawData = TronProtobufSerializer.SerializeTransaction(usdtTransaction, contractData);
        
        Console.WriteLine($"USDT Transaction ID: {usdtTransaction.TxId}");
        Console.WriteLine($"Contract Data Length: {contractData?.Length ?? 0} bytes");
        Console.WriteLine($"Contract Data (hex): {(contractData != null ? Convert.ToHexString(contractData) : "null")}");
        Console.WriteLine($"USDT Raw Data Length: {usdtRawData?.Length ?? 0} bytes");
        Console.WriteLine($"USDT Raw Data (hex): {(usdtRawData != null ? Convert.ToHexString(usdtRawData) : "null")}");
        
        Console.WriteLine("\nTransaction structure test completed!");
    }
}
