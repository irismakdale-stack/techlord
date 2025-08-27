using System.Security.Cryptography;
using NBitcoin;

namespace TronColdWallet.Crypto;

/// <summary>
/// Provides cryptographically secure random number generation for key generation and other security-critical operations.
/// Uses NBitcoin's secure random implementation.
/// </summary>
public static class SecureRandom
{
    /// <summary>
    /// Generates cryptographically secure random bytes.
    /// </summary>
    /// <param name="length">The number of bytes to generate</param>
    /// <returns>Array of random bytes</returns>
    public static byte[] GenerateBytes(int length)
    {
        if (length <= 0)
            throw new ArgumentException("Length must be positive", nameof(length));

        return RandomUtils.GetBytes(length);
    }

    /// <summary>
    /// Generates a cryptographically secure random 32-byte private key.
    /// </summary>
    /// <returns>32-byte private key</returns>
    public static byte[] GeneratePrivateKey()
    {
        return GenerateBytes(32);
    }

    /// <summary>
    /// Generates a cryptographically secure random salt for key derivation.
    /// </summary>
    /// <param name="length">Salt length in bytes (default: 32)</param>
    /// <returns>Random salt bytes</returns>
    public static byte[] GenerateSalt(int length = 32)
    {
        return GenerateBytes(length);
    }

    /// <summary>
    /// Generates a cryptographically secure random initialization vector.
    /// </summary>
    /// <param name="length">IV length in bytes (default: 16 for AES)</param>
    /// <returns>Random IV bytes</returns>
    public static byte[] GenerateIV(int length = 16)
    {
        return GenerateBytes(length);
    }

    /// <summary>
    /// Generates a random integer within the specified range.
    /// </summary>
    /// <param name="minValue">Minimum value (inclusive)</param>
    /// <param name="maxValue">Maximum value (exclusive)</param>
    /// <returns>Random integer in range</returns>
    public static int GenerateInt32(int minValue, int maxValue)
    {
        if (minValue >= maxValue)
            throw new ArgumentException("minValue must be less than maxValue");

        using var rng = RandomNumberGenerator.Create();
        var range = (uint)(maxValue - minValue);
        var bytes = new byte[4];
        uint result;

        do
        {
            rng.GetBytes(bytes);
            result = BitConverter.ToUInt32(bytes, 0);
        } while (result >= uint.MaxValue - (uint.MaxValue % range));

        return (int)(minValue + (result % range));
    }

    /// <summary>
    /// Generates a secure random uint256 for use with NBitcoin.
    /// </summary>
    /// <returns>Random uint256</returns>
    public static uint256 GenerateUInt256()
    {
        return new uint256(GenerateBytes(32));
    }
}
