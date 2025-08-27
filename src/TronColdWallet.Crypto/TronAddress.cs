using NBitcoin;
using NBitcoin.DataEncoders;

namespace TronColdWallet.Crypto;

/// <summary>
/// Provides TRON address generation and validation functionality.
/// Implements TRON's address format with Base58Check encoding using NBitcoin.
/// </summary>
public static class TronAddress
{
    private const byte TRON_ADDRESS_PREFIX = 0x41;
    private const int ADDRESS_LENGTH = 21;
    private const int CHECKSUM_LENGTH = 4;

    /// <summary>
    /// Generates a TRON address from a public key.
    /// </summary>
    /// <param name="publicKey">Public key (compressed or uncompressed)</param>
    /// <returns>TRON address in Base58Check format</returns>
    public static string GenerateAddress(PubKey publicKey)
    {
        if (publicKey == null) throw new ArgumentNullException(nameof(publicKey));

        // Get uncompressed public key bytes (remove 0x04 prefix)
        var uncompressedBytes = publicKey.ToBytes(false);
        var keyBytes = uncompressedBytes.AsSpan(1).ToArray(); // Remove 0x04 prefix

        // Calculate Keccak-256 hash of the public key
        var hash = TronCryptography.Keccak256(keyBytes);

        // Take the last 20 bytes of the hash
        var addressBytes = new byte[ADDRESS_LENGTH];
        addressBytes[0] = TRON_ADDRESS_PREFIX; // TRON address prefix
        Array.Copy(hash, hash.Length - 20, addressBytes, 1, 20);

        // Encode with Base58Check
        return Base58CheckEncode(addressBytes);
    }

    /// <summary>
    /// Generates a TRON address from a public key byte array.
    /// </summary>
    /// <param name="publicKeyBytes">65-byte uncompressed public key or 33-byte compressed public key</param>
    /// <returns>TRON address in Base58Check format</returns>
    public static string GenerateAddress(byte[] publicKeyBytes)
    {
        if (publicKeyBytes == null) throw new ArgumentNullException(nameof(publicKeyBytes));

        var publicKey = new PubKey(publicKeyBytes);
        return GenerateAddress(publicKey);
    }

    /// <summary>
    /// Generates a TRON address from a private key.
    /// </summary>
    /// <param name="privateKey">Private key object</param>
    /// <returns>TRON address in Base58Check format</returns>
    public static string GenerateAddressFromPrivateKey(Key privateKey)
    {
        if (privateKey == null) throw new ArgumentNullException(nameof(privateKey));

        return GenerateAddress(privateKey.PubKey);
    }

    /// <summary>
    /// Generates a TRON address from a private key byte array.
    /// </summary>
    /// <param name="privateKeyBytes">32-byte private key</param>
    /// <returns>TRON address in Base58Check format</returns>
    public static string GenerateAddressFromPrivateKey(byte[] privateKeyBytes)
    {
        if (privateKeyBytes == null) throw new ArgumentNullException(nameof(privateKeyBytes));
        if (privateKeyBytes.Length != 32) throw new ArgumentException("Private key must be 32 bytes", nameof(privateKeyBytes));

        var privateKey = TronCryptography.CreatePrivateKey(privateKeyBytes);
        return GenerateAddress(privateKey.PubKey);
    }

    /// <summary>
    /// Validates a TRON address format.
    /// </summary>
    /// <param name="address">TRON address to validate</param>
    /// <returns>True if the address is valid, false otherwise</returns>
    public static bool IsValidAddress(string address)
    {
        if (string.IsNullOrEmpty(address)) return false;

        try
        {
            var decoded = Base58CheckDecode(address);
            return decoded.Length == ADDRESS_LENGTH && decoded[0] == TRON_ADDRESS_PREFIX;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Converts a TRON address to its hex representation.
    /// </summary>
    /// <param name="address">TRON address in Base58Check format</param>
    /// <returns>Hex representation of the address</returns>
    public static string ToHex(string address)
    {
        if (!IsValidAddress(address))
            throw new ArgumentException("Invalid TRON address", nameof(address));

        var decoded = Base58CheckDecode(address);
        return Convert.ToHexString(decoded).ToLowerInvariant();
    }

    /// <summary>
    /// Converts a TRON address to its byte array representation.
    /// </summary>
    /// <param name="address">TRON address in Base58Check format</param>
    /// <returns>Byte array representation of the address</returns>
    public static byte[] ToBytes(string address)
    {
        if (!IsValidAddress(address))
            throw new ArgumentException("Invalid TRON address", nameof(address));

        return Base58CheckDecode(address);
    }

    /// <summary>
    /// Converts a hex address to TRON Base58Check format.
    /// </summary>
    /// <param name="hexAddress">Hex representation of the address</param>
    /// <returns>TRON address in Base58Check format</returns>
    public static string FromHex(string hexAddress)
    {
        if (string.IsNullOrEmpty(hexAddress))
            throw new ArgumentException("Hex address cannot be null or empty", nameof(hexAddress));

        // Remove 0x prefix if present
        if (hexAddress.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            hexAddress = hexAddress[2..];

        if (hexAddress.Length != 42) // 21 bytes * 2 = 42 hex characters
            throw new ArgumentException("Invalid hex address length", nameof(hexAddress));

        var addressBytes = Convert.FromHexString(hexAddress);
        if (addressBytes[0] != TRON_ADDRESS_PREFIX)
            throw new ArgumentException("Invalid TRON address prefix", nameof(hexAddress));

        return Base58CheckEncode(addressBytes);
    }

    private static string Base58CheckEncode(byte[] data)
    {
        // Calculate double SHA-256 checksum
        var hash1 = TronCryptography.Sha256(data);
        var hash2 = TronCryptography.Sha256(hash1);

        // Append first 4 bytes of checksum
        var dataWithChecksum = new byte[data.Length + CHECKSUM_LENGTH];
        Array.Copy(data, dataWithChecksum, data.Length);
        Array.Copy(hash2, 0, dataWithChecksum, data.Length, CHECKSUM_LENGTH);

        return Encoders.Base58.EncodeData(dataWithChecksum);
    }

    private static byte[] Base58CheckDecode(string encoded)
    {
        var decoded = Encoders.Base58.DecodeData(encoded);
        if (decoded.Length < CHECKSUM_LENGTH)
            throw new ArgumentException("Invalid Base58Check data");

        var data = decoded.AsSpan(0, decoded.Length - CHECKSUM_LENGTH).ToArray();
        var checksum = decoded.AsSpan(decoded.Length - CHECKSUM_LENGTH).ToArray();

        // Verify checksum
        var hash1 = TronCryptography.Sha256(data);
        var hash2 = TronCryptography.Sha256(hash1);
        var expectedChecksum = hash2.AsSpan(0, CHECKSUM_LENGTH).ToArray();

        if (!checksum.SequenceEqual(expectedChecksum))
            throw new ArgumentException("Invalid checksum");

        return data;
    }

}
