using System;
using NBitcoin;
using TronColdWallet.Crypto;

class Program
{
    static void Main()
    {
        try
        {
            Console.WriteLine("Testing TRON Cryptography Fix...");

            // Create a test private key
            var privateKey = new Key();
            var publicKey = privateKey.PubKey;

            Console.WriteLine($"Private Key: {privateKey.ToHex()}");
            Console.WriteLine($"Public Key: {publicKey.ToHex()}");

            // Create a test message hash (32 bytes)
            var messageHash = new byte[32];
            for (int i = 0; i < 32; i++)
            {
                messageHash[i] = (byte)(i % 256);
            }

            Console.WriteLine($"Message Hash: {Convert.ToHexString(messageHash)}");

            // Test basic NBitcoin signing first
            var hash = new uint256(messageHash);
            var basicSignature = privateKey.Sign(hash);

            Console.WriteLine($"Basic NBitcoin signature created successfully");
            Console.WriteLine($"DER: {Convert.ToHexString(basicSignature.ToDER())}");

            // Test the signing with recovery
            var signature = TronCryptography.SignWithRecovery(messageHash, privateKey);

            var derBytes = signature.Signature.ToDER();
            Console.WriteLine($"Signature DER: {Convert.ToHexString(derBytes)}");
            Console.WriteLine($"Recovery ID: {signature.RecoveryId}");

            // Test recovery
            var recoveredKey = TronCryptography.RecoverPublicKey(messageHash, signature.Signature, signature.RecoveryId);

            if (recoveredKey != null)
            {
                Console.WriteLine($"Recovered Key: {recoveredKey.ToHex()}");
                Console.WriteLine($"Keys Match: {recoveredKey.ToHex() == publicKey.ToHex()}");

                if (recoveredKey.ToHex() == publicKey.ToHex())
                {
                    Console.WriteLine("✅ SUCCESS: TRON signature and recovery working correctly!");
                }
                else
                {
                    Console.WriteLine("❌ FAILED: Recovered key doesn't match original");
                }
            }
            else
            {
                Console.WriteLine("❌ FAILED: Could not recover public key");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ ERROR: {ex.Message}");
            Console.WriteLine($"Stack Trace: {ex.StackTrace}");
        }

        Console.WriteLine("Press any key to exit...");
        Console.ReadKey();
    }
}
