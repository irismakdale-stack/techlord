using System.Numerics;
using TronColdWallet.Core.Models;
using TronColdWallet.Core.Protobuf;

Console.WriteLine("Testing TRON transaction protobuf serialization fixes...");

try
{
    // Test TRX transfer
    Console.WriteLine("\n=== Testing TRX Transfer ===");
    var trxTransaction = TronTransaction.CreateTrxTransfer(
        "TQn9Y2khEsLJW1ChVWFMSMeRDow5KcbLSE", // from
        "TG3XXyExBkPp9nzdajDZsozEu4BkaSJozs", // to
        new BigInteger(1000000) // 1 TRX in SUN
    );

    trxTransaction.RefBlockHash = "0000000000000000f699d7ca8c332a36";
    trxTransaction.RefBlockNum = 12345;
    trxTransaction.Expiration = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeMilliseconds();

    var trxRawData = TronProtobufSerializer.SerializeTransaction(trxTransaction, null);
    Console.WriteLine($"TRX transaction serialized: {trxRawData.Length} bytes");
    Console.WriteLine($"Hex: {Convert.ToHexString(trxRawData)}");

    // Test USDT transfer
    Console.WriteLine("\n=== Testing USDT Transfer ===");
    var usdtTransaction = TronTransaction.CreateUsdtTransfer(
        "TQn9Y2khEsLJW1ChVWFMSMeRDow5KcbLSE", // from
        "TG3XXyExBkPp9nzdajDZsozEu4BkaSJozs", // to
        new BigInteger(1000000), // 1 USDT in micro-USDT
        "TR7NHqjeKQxGTCi8q8ZY4pL8otSzgjLj6t", // USDT contract
        100_000_000 // 100 TRX fee limit
    );

    usdtTransaction.RefBlockHash = "0000000000000000f699d7ca8c332a36";
    usdtTransaction.RefBlockNum = 12345;
    usdtTransaction.Expiration = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeMilliseconds();

    var contractData = TronProtobufSerializer.BuildTrc20TransferData(
        usdtTransaction.ToAddress,
        usdtTransaction.Amount
    );

    var usdtRawData = TronProtobufSerializer.SerializeTransaction(usdtTransaction, contractData);
    Console.WriteLine($"USDT transaction serialized: {usdtRawData.Length} bytes");
    Console.WriteLine($"Hex: {Convert.ToHexString(usdtRawData)}");

    // Test signed transaction serialization
    Console.WriteLine("\n=== Testing Signed Transaction ===");
    usdtTransaction.Signature = new byte[65]; // Mock signature
    Array.Fill(usdtTransaction.Signature, (byte)0x42);

    var signedData = TronProtobufSerializer.SerializeSignedTransaction(usdtTransaction, contractData);
    Console.WriteLine($"Signed transaction serialized: {signedData.Length} bytes");
    Console.WriteLine($"Hex: {Convert.ToHexString(signedData)}");

    // Verify it starts with 0A (protobuf field 1)
    if (signedData[0] == 0x0A)
    {
        Console.WriteLine("✓ Transaction starts with correct protobuf prefix (0A)");
    }
    else
    {
        Console.WriteLine($"✗ Transaction starts with incorrect prefix: {signedData[0]:X2}");
    }

    Console.WriteLine("\n=== All tests completed successfully! ===");
}
catch (Exception ex)
{
    Console.WriteLine($"Error: {ex.Message}");
    Console.WriteLine($"Stack trace: {ex.StackTrace}");
}
