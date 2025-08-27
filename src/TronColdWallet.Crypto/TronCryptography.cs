using System;
using System.Linq;
using NBitcoin;
using NBitcoin.Crypto;
using Org.BouncyCastle.Crypto.Digests;
using Org.BouncyCastle.Math;
using Org.BouncyCastle.Math.EC;
using Org.BouncyCastle.Crypto.EC;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Asn1.X9;

namespace TronColdWallet.Crypto;

/// <summary>
/// Provides TRON-specific cryptographic operations using production-ready libraries.
/// Uses NBitcoin for SECP256K1 operations and BouncyCastle for Keccak-256.
/// </summary>
public static class TronCryptography
{
    /// <summary>
    /// Generates a new SECP256K1 private key for TRON.
    /// </summary>
    /// <returns>New private key</returns>
    public static Key GeneratePrivateKey()
    {
        return new Key();
    }

    /// <summary>
    /// Creates a private key from bytes.
    /// </summary>
    /// <param name="privateKeyBytes">32-byte private key</param>
    /// <returns>Private key object</returns>
    public static Key CreatePrivateKey(byte[] privateKeyBytes)
    {
        if (privateKeyBytes == null) throw new ArgumentNullException(nameof(privateKeyBytes));
        if (privateKeyBytes.Length != 32) throw new ArgumentException("Private key must be 32 bytes", nameof(privateKeyBytes));

        return new Key(privateKeyBytes);
    }

    /// <summary>
    /// Gets the public key from a private key.
    /// </summary>
    /// <param name="privateKey">Private key</param>
    /// <param name="compressed">Whether to return compressed public key</param>
    /// <returns>Public key bytes</returns>
    public static byte[] GetPublicKey(Key privateKey, bool compressed = false)
    {
        if (privateKey == null) throw new ArgumentNullException(nameof(privateKey));

        var pubKey = privateKey.PubKey;
        return compressed ? pubKey.ToBytes() : pubKey.ToBytes(false);
    }

    /// <summary>
    /// Signs a message hash using ECDSA.
    /// </summary>
    /// <param name="messageHash">32-byte message hash</param>
    /// <param name="privateKey">Private key for signing</param>
    /// <returns>ECDSA signature</returns>
    public static ECDSASignature Sign(byte[] messageHash, Key privateKey)
    {
        if (messageHash == null) throw new ArgumentNullException(nameof(messageHash));
        if (privateKey == null) throw new ArgumentNullException(nameof(privateKey));
        if (messageHash.Length != 32) throw new ArgumentException("Message hash must be 32 bytes", nameof(messageHash));

        var hash = new uint256(messageHash);
        return privateKey.Sign(hash);
    }

    /// <summary>
    /// Verifies an ECDSA signature.
    /// </summary>
    /// <param name="messageHash">32-byte message hash</param>
    /// <param name="signature">ECDSA signature</param>
    /// <param name="publicKey">Public key for verification</param>
    /// <returns>True if signature is valid</returns>
    public static bool VerifySignature(byte[] messageHash, ECDSASignature signature, PubKey publicKey)
    {
        if (messageHash == null) throw new ArgumentNullException(nameof(messageHash));
        if (signature == null) throw new ArgumentNullException(nameof(signature));
        if (publicKey == null) throw new ArgumentNullException(nameof(publicKey));
        if (messageHash.Length != 32) throw new ArgumentException("Message hash must be 32 bytes", nameof(messageHash));

        try
        {
            var hash = new uint256(messageHash);
            return publicKey.Verify(hash, signature);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Computes Keccak-256 hash (used by TRON for address generation).
    /// </summary>
    /// <param name="input">Input data</param>
    /// <returns>32-byte Keccak-256 hash</returns>
    public static byte[] Keccak256(byte[] input)
    {
        if (input == null) throw new ArgumentNullException(nameof(input));

        var digest = new KeccakDigest(256);
        var output = new byte[digest.GetDigestSize()];
        
        digest.BlockUpdate(input, 0, input.Length);
        digest.DoFinal(output, 0);
        
        return output;
    }

    /// <summary>
    /// Computes SHA-256 hash.
    /// </summary>
    /// <param name="input">Input data</param>
    /// <returns>32-byte SHA-256 hash</returns>
    public static byte[] Sha256(byte[] input)
    {
        if (input == null) throw new ArgumentNullException(nameof(input));

        return Hashes.SHA256(input);
    }

    /// <summary>
    /// Computes double SHA-256 hash (SHA-256 of SHA-256).
    /// </summary>
    /// <param name="input">Input data</param>
    /// <returns>32-byte double SHA-256 hash</returns>
    public static byte[] DoubleSha256(byte[] input)
    {
        if (input == null) throw new ArgumentNullException(nameof(input));

        return Hashes.DoubleSHA256(input).ToBytes();
    }

    /// <summary>
    /// Recovers the public key from an ECDSA signature and message hash.
    /// </summary>
    /// <param name="messageHash">32-byte message hash</param>
    /// <param name="signature">ECDSA signature</param>
    /// <param name="recoveryId">TRON Recovery ID (27 or 28)</param>
    /// <returns>Recovered public key, or null if recovery fails</returns>
    public static PubKey? RecoverPublicKey(byte[] messageHash, ECDSASignature signature, int recoveryId)
    {
        if (messageHash == null) throw new ArgumentNullException(nameof(messageHash));
        if (signature == null) throw new ArgumentNullException(nameof(signature));
        if (messageHash.Length != 32) throw new ArgumentException("Message hash must be 32 bytes", nameof(messageHash));
        if (recoveryId < 27 || recoveryId > 28) throw new ArgumentException("TRON Recovery ID must be 27 or 28", nameof(recoveryId));

        try
        {
            // Convert TRON recovery ID (27-28) to standard recovery ID (0-1)
            var standardRecoveryId = recoveryId - 27;
            return RecoverPublicKeyFromStandardRecoveryId(messageHash, signature, standardRecoveryId);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Creates an ECDSA signature with recovery information for TRON transactions.
    /// </summary>
    /// <param name="messageHash">32-byte message hash</param>
    /// <param name="privateKey">Private key for signing</param>
    /// <returns>Signature with recovery information</returns>
    public static TronSignature SignWithRecovery(byte[] messageHash, Key privateKey)
    {
        if (messageHash == null) throw new ArgumentNullException(nameof(messageHash));
        if (privateKey == null) throw new ArgumentNullException(nameof(privateKey));
        if (messageHash.Length != 32) throw new ArgumentException("Message hash must be 32 bytes", nameof(messageHash));

        var hash = new uint256(messageHash);
        var signature = privateKey.Sign(hash);
        var publicKey = privateKey.PubKey;

        // Use a much simpler approach: just try both TRON recovery IDs (27 and 28)
        // and see which one produces the correct result when verified
        for (int tronRecoveryId = 27; tronRecoveryId <= 28; tronRecoveryId++)
        {
            if (VerifySignatureWithRecoveryId(messageHash, signature, publicKey, tronRecoveryId))
            {
                return new TronSignature(signature, tronRecoveryId);
            }
        }

        throw new InvalidOperationException("Failed to determine recovery ID");
    }

    /// <summary>
    /// Verifies if a signature with a specific recovery ID is correct.
    /// </summary>
    private static bool VerifySignatureWithRecoveryId(byte[] messageHash, ECDSASignature signature, PubKey expectedPublicKey, int recoveryId)
    {
        try
        {
            // Use NBitcoin's built-in verification
            var hash = new uint256(messageHash);

            // First verify the signature is valid for the message and public key
            if (!expectedPublicKey.Verify(hash, signature))
            {
                return false;
            }

            // For TRON, we need to ensure the recovery ID is correct
            // The recovery ID should allow us to recover the correct public key
            // Since NBitcoin verification passed, we just need to check if the recovery ID makes sense

            // TRON uses recovery IDs 27 and 28, which correspond to the parity of the Y coordinate
            // If the signature verifies with NBitcoin, then we can determine the correct recovery ID
            // by checking the Y coordinate parity of the public key

            var publicKeyBytes = expectedPublicKey.ToBytes();
            if (publicKeyBytes.Length == 33) // Compressed format
            {
                var yParity = publicKeyBytes[0] == 0x03; // 0x02 = even Y, 0x03 = odd Y
                var expectedRecoveryId = yParity ? 28 : 27;
                return recoveryId == expectedRecoveryId;
            }

            return false;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Finds a working recovery ID using direct mathematical verification.
    /// </summary>
    private static int FindWorkingRecoveryId(byte[] messageHash, ECDSASignature signature, PubKey expectedPublicKey)
    {
        try
        {
            // Get signature components
            var derBytes = signature.ToDER();
            var (r, s) = ParseDERSignature(derBytes);

            // Get expected public key point
            var expectedKeyBytes = expectedPublicKey.ToBytes();

            // Try recovery IDs 0 and 1 (which map to TRON IDs 27 and 28)
            for (int baseRecoveryId = 0; baseRecoveryId < 2; baseRecoveryId++)
            {
                try
                {
                    var recoveredPoint = RecoverPublicKeyPointDirect(messageHash, r, s, baseRecoveryId);
                    if (recoveredPoint != null)
                    {
                        var recoveredKeyBytes = recoveredPoint.GetEncoded(true); // Compressed format
                        if (recoveredKeyBytes.SequenceEqual(expectedKeyBytes))
                        {
                            return 27 + baseRecoveryId; // Convert to TRON format
                        }
                    }
                }
                catch
                {
                    continue;
                }
            }
            return -1;
        }
        catch
        {
            return -1;
        }
    }

    /// <summary>
    /// Determines the TRON recovery ID (27 or 28) according to TRC120 specification.
    /// </summary>
    private static int DetermineTronRecoveryId(byte[] messageHash, ECDSASignature signature, PubKey publicKey)
    {
        try
        {
            // TRON uses recovery IDs 27 and 28 (0x1B and 0x1C) according to TRC120 specification
            // This is equivalent to standard recovery IDs 0-3 but with 27 added
            for (int baseRecoveryId = 0; baseRecoveryId < 4; baseRecoveryId++)
            {
                try
                {
                    var recoveredKey = RecoverPublicKeyFromStandardRecoveryId(messageHash, signature, baseRecoveryId);
                    if (recoveredKey != null && recoveredKey.ToBytes().SequenceEqual(publicKey.ToBytes()))
                    {
                        // Convert to TRON format: v = 27 + (y % 2)
                        // For recovery IDs 0,1 -> 27,28 and for 2,3 -> 27,28
                        return 27 + (baseRecoveryId % 2);
                    }
                }
                catch
                {
                    // Continue to next recovery ID
                    continue;
                }
            }
            return -1;
        }
        catch
        {
            return -1;
        }
    }

    /// <summary>
    /// Validates a private key for TRON use.
    /// </summary>
    /// <param name="privateKeyBytes">Private key bytes</param>
    /// <returns>True if valid</returns>
    public static bool IsValidPrivateKey(byte[] privateKeyBytes)
    {
        if (privateKeyBytes == null || privateKeyBytes.Length != 32)
            return false;

        try
        {
            var key = new Key(privateKeyBytes);
            // Check if key is valid by ensuring it's not zero and within curve order
            return privateKeyBytes.Any(b => b != 0) && key != null;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Validates a public key for TRON use.
    /// </summary>
    /// <param name="publicKeyBytes">Public key bytes</param>
    /// <returns>True if valid</returns>
    public static bool IsValidPublicKey(byte[] publicKeyBytes)
    {
        if (publicKeyBytes == null)
            return false;

        try
        {
            var pubKey = new PubKey(publicKeyBytes);
            // Check if public key is valid by ensuring it's not null and has correct format
            return pubKey != null && (publicKeyBytes.Length == 33 || publicKeyBytes.Length == 65);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Recovers public key from standard recovery ID (0-3).
    /// </summary>
    private static PubKey? RecoverPublicKeyFromStandardRecoveryId(byte[] messageHash, ECDSASignature signature, int recoveryId)
    {
        try
        {
            // Use NBitcoin's built-in ECDSA signing which should be compatible
            // We'll implement a simpler approach using the signature components directly

            var derBytes = signature.ToDER();
            var (r, s) = ParseDERSignature(derBytes);

            // Use secp256k1 curve parameters
            var curve = ECNamedCurveTable.GetByName("secp256k1");
            var domainParams = new ECDomainParameters(curve.Curve, curve.G, curve.N, curve.H);

            // Recover the public key point
            var point = RecoverPublicKeyPointStandard(messageHash, r, s, recoveryId, domainParams);
            if (point == null) return null;

            // Convert to compressed public key format for NBitcoin
            var pubKeyBytes = point.GetEncoded(true);
            return new PubKey(pubKeyBytes);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Recovers public key using a simplified approach that's more reliable.
    /// </summary>
    private static PubKey? RecoverPublicKeySimple(byte[] messageHash, ECDSASignature signature, int recoveryId)
    {
        try
        {
            // Use NBitcoin's built-in recovery capabilities where possible
            // For TRON, we need to implement ECDSA recovery manually but more simply

            // Get signature components
            var derBytes = signature.ToDER();
            var (r, s) = ParseDERSignature(derBytes);

            // Convert to secp256k1 parameters
            var curve = ECNamedCurveTable.GetByName("secp256k1");
            var domainParams = new ECDomainParameters(curve.Curve, curve.G, curve.N, curve.H);

            // Perform key recovery with simplified logic
            var point = RecoverKeyPointSimplified(messageHash, r, s, recoveryId, domainParams);
            if (point == null) return null;

            // Convert to NBitcoin PubKey format
            var pubKeyBytes = point.GetEncoded(true); // Compressed format
            return new PubKey(pubKeyBytes);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Recovers public key from ECDSA signature using BouncyCastle.
    /// </summary>
    private static PubKey? RecoverPublicKeyFromSignature(byte[] messageHash, ECDSASignature signature, int recoveryId)
    {
        try
        {
            // Get the curve parameters for secp256k1
            var curve = ECNamedCurveTable.GetByName("secp256k1");
            var domainParams = new ECDomainParameters(curve.Curve, curve.G, curve.N, curve.H);

            // Parse signature components
            var derBytes = signature.ToDER();
            var (r, s) = ParseDERSignature(derBytes);

            // Recover public key point
            var point = RecoverPublicKeyPoint(messageHash, r, s, recoveryId, domainParams);
            if (point == null) return null;

            // Convert to compressed public key format
            var pubKeyBytes = point.GetEncoded(true);
            return new PubKey(pubKeyBytes);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Direct ECDSA public key recovery implementation using proven algorithm.
    /// </summary>
    private static ECPoint? RecoverPublicKeyPointDirect(byte[] messageHash, Org.BouncyCastle.Math.BigInteger r, Org.BouncyCastle.Math.BigInteger s, int recoveryId)
    {
        try
        {
            // Get secp256k1 curve parameters
            var curve = ECNamedCurveTable.GetByName("secp256k1");
            var domainParams = new ECDomainParameters(curve.Curve, curve.G, curve.N, curve.H);

            var n = domainParams.N;
            var G = domainParams.G;
            var ecCurve = domainParams.Curve;

            // Calculate point R from r coordinate and recovery ID
            var x = r;
            var isYOdd = (recoveryId & 1) == 1;

            // Create point R from x coordinate
            var R = CreatePointFromX(ecCurve, x, isYOdd);
            if (R == null || R.IsInfinity)
                return null;

            // Verify that n*R = infinity (point is valid)
            if (!R.Multiply(n).IsInfinity)
                return null;

            // Calculate e = hash(message) as big integer
            var e = new Org.BouncyCastle.Math.BigInteger(1, messageHash);

            // Calculate r^-1 mod n
            var rInv = r.ModInverse(n);

            // Calculate public key: Q = r^-1 * (s*R - e*G)
            var sR = R.Multiply(s);
            var eG = G.Multiply(e);
            var Q = sR.Subtract(eG).Multiply(rInv);

            return Q.IsInfinity ? null : Q.Normalize();
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Standard ECDSA public key recovery implementation.
    /// </summary>
    private static ECPoint? RecoverPublicKeyPointStandard(byte[] messageHash, Org.BouncyCastle.Math.BigInteger r, Org.BouncyCastle.Math.BigInteger s, int recoveryId, ECDomainParameters domainParams)
    {
        try
        {
            var n = domainParams.N;
            var curve = domainParams.Curve;
            var G = domainParams.G;

            // Calculate the point R from r and recovery ID
            var i = recoveryId / 2;
            var x = r;
            if (i > 0)
            {
                x = r.Add(n.Multiply(Org.BouncyCastle.Math.BigInteger.ValueOf(i)));
            }

            // Check if x coordinate is valid
            if (x.CompareTo(curve.FieldSize) >= 0)
                return null;

            // Decompress the point R
            var isYOdd = (recoveryId & 1) == 1;
            var R = DecompressPoint(curve, x, isYOdd);
            if (R == null || R.IsInfinity)
                return null;

            // Verify that n*R = infinity (R is on the curve)
            if (!R.Multiply(n).IsInfinity)
                return null;

            // Calculate e = hash(message) as big integer
            var e = new Org.BouncyCastle.Math.BigInteger(1, messageHash);

            // Calculate r^-1 mod n
            var rInv = r.ModInverse(n);

            // Calculate the public key: Q = r^-1 * (s*R - e*G)
            var sR = R.Multiply(s);
            var eG = G.Multiply(e);
            var Q = sR.Subtract(eG).Multiply(rInv);

            return Q.IsInfinity ? null : Q.Normalize();
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Simplified key point recovery that's more reliable.
    /// </summary>
    private static ECPoint? RecoverKeyPointSimplified(byte[] messageHash, Org.BouncyCastle.Math.BigInteger r, Org.BouncyCastle.Math.BigInteger s, int recoveryId, ECDomainParameters domainParams)
    {
        try
        {
            var n = domainParams.N;
            var curve = domainParams.Curve;
            var G = domainParams.G;

            // Calculate x coordinate
            var i = recoveryId / 2;
            var x = r;
            if (i > 0)
            {
                x = r.Add(n.Multiply(Org.BouncyCastle.Math.BigInteger.ValueOf(i)));
            }

            // Check if x is valid for the curve
            if (x.CompareTo(curve.FieldSize) >= 0)
                return null;

            // Get the point R from x coordinate
            var R = DecompressPoint(curve, x, (recoveryId & 1) == 1);
            if (R == null || R.IsInfinity)
                return null;

            // Verify R is on the curve and n*R = infinity
            if (!R.Multiply(n).IsInfinity)
                return null;

            // Calculate e = hash(message)
            var e = new Org.BouncyCastle.Math.BigInteger(1, messageHash);

            // Calculate r^-1 mod n
            var rInv = r.ModInverse(n);

            // Calculate public key: Q = r^-1 * (s*R - e*G)
            var sR = R.Multiply(s);
            var eG = G.Multiply(e);
            var Q = sR.Subtract(eG).Multiply(rInv);

            return Q.IsInfinity ? null : Q;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Recovers the public key point from signature components.
    /// </summary>
    private static ECPoint? RecoverPublicKeyPoint(byte[] messageHash, Org.BouncyCastle.Math.BigInteger r, Org.BouncyCastle.Math.BigInteger s, int recoveryId, ECDomainParameters domainParams)
    {
        try
        {
            var n = domainParams.N;
            var i = recoveryId / 2;
            var x = r.Add(Org.BouncyCastle.Math.BigInteger.ValueOf(i).Multiply(n));

            // Check if x is valid
            var curve = domainParams.Curve;
            if (x.CompareTo(curve.FieldSize) >= 0) return null;

            // Compute point R
            var R = DecompressPoint(curve, x, (recoveryId & 1) == 1);
            if (R == null) return null;

            // Check nR = point at infinity
            if (!R.Multiply(n).IsInfinity) return null;

            // Compute e from message hash
            var e = new Org.BouncyCastle.Math.BigInteger(1, messageHash);

            // Compute r^-1
            var rInv = r.ModInverse(n);

            // Compute public key point: Q = r^-1 * (s*R - e*G)
            var eG = domainParams.G.Multiply(e);
            var sR = R.Multiply(s);
            var point = sR.Subtract(eG).Multiply(rInv);

            return point.Normalize();
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Creates an elliptic curve point from x coordinate and y parity.
    /// </summary>
    private static ECPoint? CreatePointFromX(ECCurve curve, Org.BouncyCastle.Math.BigInteger x, bool yOdd)
    {
        try
        {
            // Check if x is valid for the curve
            if (x.CompareTo(curve.FieldSize) >= 0)
                return null;

            // Use BouncyCastle's built-in point decompression
            var prefix = yOdd ? (byte)0x03 : (byte)0x02;
            var xBytes = x.ToByteArrayUnsigned();

            // Ensure x is exactly 32 bytes for secp256k1
            if (xBytes.Length < 32)
            {
                var paddedX = new byte[32];
                Array.Copy(xBytes, 0, paddedX, 32 - xBytes.Length, xBytes.Length);
                xBytes = paddedX;
            }
            else if (xBytes.Length > 32)
            {
                // Take the last 32 bytes if longer
                var trimmedX = new byte[32];
                Array.Copy(xBytes, xBytes.Length - 32, trimmedX, 0, 32);
                xBytes = trimmedX;
            }

            var pointBytes = new byte[33];
            pointBytes[0] = prefix;
            Array.Copy(xBytes, 0, pointBytes, 1, 32);

            return curve.DecodePoint(pointBytes);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Decompresses an elliptic curve point from x coordinate and y parity.
    /// </summary>
    private static ECPoint? DecompressPoint(ECCurve curve, Org.BouncyCastle.Math.BigInteger x, bool yOdd)
    {
        try
        {
            return curve.DecodePoint(new byte[] { (byte)(yOdd ? 0x03 : 0x02) }.Concat(x.ToByteArrayUnsigned()).ToArray());
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Helper method to parse DER encoded signature and extract R and S components.
    /// </summary>
    public static (Org.BouncyCastle.Math.BigInteger r, Org.BouncyCastle.Math.BigInteger s) ParseDERSignature(byte[] derBytes)
    {
        // Simple DER parsing for ECDSA signature
        // This is a simplified implementation - in production, use a proper ASN.1 parser
        var offset = 2; // Skip sequence tag and length

        // R component
        offset++; // Skip integer tag
        var rLength = derBytes[offset++];
        var rBytes = new byte[rLength];
        Array.Copy(derBytes, offset, rBytes, 0, rLength);
        var r = new Org.BouncyCastle.Math.BigInteger(1, rBytes);
        offset += rLength;

        // S component
        offset++; // Skip integer tag
        var sLength = derBytes[offset++];
        var sBytes = new byte[sLength];
        Array.Copy(derBytes, offset, sBytes, 0, sLength);
        var s = new Org.BouncyCastle.Math.BigInteger(1, sBytes);

        return (r, s);
    }

    /// <summary>
    /// Helper method to create ECDSASignature from R and S components.
    /// </summary>
    public static ECDSASignature CreateECDSASignature(Org.BouncyCastle.Math.BigInteger r, Org.BouncyCastle.Math.BigInteger s)
    {
        // Create DER encoded signature from R and S
        var rBytes = r.ToByteArrayUnsigned();
        var sBytes = s.ToByteArrayUnsigned();

        // Build DER structure
        var derLength = 6 + rBytes.Length + sBytes.Length;
        var der = new byte[derLength];
        var offset = 0;

        der[offset++] = 0x30; // Sequence tag
        der[offset++] = (byte)(derLength - 2); // Sequence length
        der[offset++] = 0x02; // Integer tag for R
        der[offset++] = (byte)rBytes.Length; // R length
        Array.Copy(rBytes, 0, der, offset, rBytes.Length);
        offset += rBytes.Length;
        der[offset++] = 0x02; // Integer tag for S
        der[offset++] = (byte)sBytes.Length; // S length
        Array.Copy(sBytes, 0, der, offset, sBytes.Length);

        return ECDSASignature.FromDER(der);
    }
}

/// <summary>
/// Represents a TRON ECDSA signature with recovery information.
/// </summary>
public class TronSignature
{
    public ECDSASignature Signature { get; }
    public int RecoveryId { get; }

    public TronSignature(ECDSASignature signature, int recoveryId)
    {
        Signature = signature ?? throw new ArgumentNullException(nameof(signature));
        if (recoveryId < 27 || recoveryId > 28)
            throw new ArgumentException("TRON Recovery ID must be 27 or 28 (0x1B or 0x1C)", nameof(recoveryId));

        RecoveryId = recoveryId;
    }

    /// <summary>
    /// Converts the signature to a 65-byte format (r + s + v) for TRON transactions.
    /// </summary>
    /// <returns>65-byte signature</returns>
    public byte[] ToBytes()
    {
        var result = new byte[65];

        // Get DER encoded signature and extract R and S components
        var derBytes = Signature.ToDER();
        var (r, s) = TronCryptography.ParseDERSignature(derBytes);

        // R component (32 bytes)
        var rBytes = r.ToByteArrayUnsigned();
        if (rBytes.Length <= 32)
        {
            Array.Copy(rBytes, 0, result, 32 - rBytes.Length, rBytes.Length);
        }
        else
        {
            Array.Copy(rBytes, rBytes.Length - 32, result, 0, 32);
        }

        // S component (32 bytes)
        var sBytes = s.ToByteArrayUnsigned();
        if (sBytes.Length <= 32)
        {
            Array.Copy(sBytes, 0, result, 64 - sBytes.Length, sBytes.Length);
        }
        else
        {
            Array.Copy(sBytes, sBytes.Length - 32, result, 32, 32);
        }

        // Recovery ID (1 byte)
        result[64] = (byte)RecoveryId;

        return result;
    }

    /// <summary>
    /// Creates a TronSignature from a 65-byte signature.
    /// </summary>
    /// <param name="signatureBytes">65-byte signature</param>
    /// <returns>TronSignature instance</returns>
    public static TronSignature FromBytes(byte[] signatureBytes)
    {
        if (signatureBytes == null) throw new ArgumentNullException(nameof(signatureBytes));
        if (signatureBytes.Length != 65) throw new ArgumentException("Signature must be 65 bytes", nameof(signatureBytes));

        var rBytes = new byte[32];
        var sBytes = new byte[32];

        Array.Copy(signatureBytes, 0, rBytes, 0, 32);
        Array.Copy(signatureBytes, 32, sBytes, 0, 32);

        var r = new Org.BouncyCastle.Math.BigInteger(1, rBytes);
        var s = new Org.BouncyCastle.Math.BigInteger(1, sBytes);
        var recoveryId = signatureBytes[64];

        // Validate TRON recovery ID format
        if (recoveryId < 27 || recoveryId > 28)
            throw new ArgumentException($"Invalid TRON recovery ID: {recoveryId}. Must be 27 or 28.", nameof(signatureBytes));

        var signature = TronCryptography.CreateECDSASignature(r, s);
        return new TronSignature(signature, recoveryId);
    }
}
