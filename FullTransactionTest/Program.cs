using System;
using System.Numerics;
using NBitcoin;
using TronColdWallet.Core.Models;
using TronColdWallet.Core.Services;
using TronColdWallet.Crypto;

Console.WriteLine("Testing complete transaction creation and export process...");

try
{
    // Generate a test wallet
    var privateKey = TronCryptography.GeneratePrivateKey();
    var privateKeyBytes = privateKey.ToBytes();
    var fromAddress = TronAddress.GenerateAddressFromPrivateKey(privateKeyBytes);
    var toAddress = "TG3XXyExBkPp9nzdajDZsozEu4BkaSJozs";

    Console.WriteLine($"From address: {fromAddress}");
    Console.WriteLine($"To address: {toAddress}");

    // Create transaction builder
    var builder = new TronTransactionBuilder();

    // Test USDT transaction
    Console.WriteLine("\n=== Creating USDT Transaction ===");
    var usdtAmount = new BigInteger(1_000_000); // 1 USDT
    var refBlockHash = "0000000000000000f699d7ca8c332a36";
    var refBlockNum = 12345L;
    var feeLimit = 100_000_000L; // 100 TRX

    var transaction = builder.BuildUsdtTransfer(
        fromAddress, toAddress, usdtAmount, refBlockHash, refBlockNum, feeLimit);

    Console.WriteLine($"Transaction created: {transaction.TxId}");
    Console.WriteLine($"Raw data length: {transaction.RawData?.Length ?? 0} bytes");
    Console.WriteLine($"Transaction type: {transaction.Type}");
    Console.WriteLine($"Fee limit: {transaction.FeeLimit}");

    // Sign the transaction
    Console.WriteLine("\n=== Signing Transaction ===");
    var signedTransaction = builder.SignTransaction(transaction, privateKeyBytes);

    Console.WriteLine($"Signature length: {signedTransaction.Signature?.Length ?? 0} bytes");
    Console.WriteLine($"Is signed: {signedTransaction.IsSigned}");

    // Export for broadcast
    Console.WriteLine("\n=== Exporting for Broadcast ===");
    var broadcastData = builder.ExportForBroadcast(signedTransaction);

    Console.WriteLine($"Broadcast data length: {broadcastData.Length} bytes");
    Console.WriteLine($"Broadcast hex: {Convert.ToHexString(broadcastData)}");

    // Verify format
    if (broadcastData[0] == 0x0A)
    {
        Console.WriteLine("✓ Transaction starts with correct protobuf prefix (0A)");
    }
    else
    {
        Console.WriteLine($"✗ Transaction starts with incorrect prefix: {broadcastData[0]:X2}");
    }

    Console.WriteLine("\n=== Test completed successfully! ===");
}
catch (Exception ex)
{
    Console.WriteLine($"Error: {ex.Message}");
    Console.WriteLine($"Stack trace: {ex.StackTrace}");
}
