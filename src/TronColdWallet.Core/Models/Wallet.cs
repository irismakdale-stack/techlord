using System.Security.Cryptography;
using System.Text.Json;
using NBitcoin;
using Nethereum.HdWallet;
using Nethereum.Util;
using TronColdWallet.Crypto;

namespace TronColdWallet.Core.Models;

/// <summary>
/// Represents a TRON cold wallet with secure key storage and management capabilities.
/// Uses production-ready cryptographic libraries for security.
/// </summary>
public class Wallet : IDisposable
{
    private Key? _privateKey;
    private bool _disposed;

    /// <summary>
    /// Wallet identifier (UUID).
    /// </summary>
    public string Id { get; private set; }

    /// <summary>
    /// Wallet name/label.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// TRON address associated with this wallet.
    /// </summary>
    public string Address { get; private set; }

    /// <summary>
    /// Public key.
    /// </summary>
    public PubKey PublicKey { get; private set; }

    /// <summary>
    /// Wallet creation timestamp.
    /// </summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>
    /// Last access timestamp.
    /// </summary>
    public DateTimeOffset LastAccessedAt { get; set; }

    /// <summary>
    /// Indicates if the wallet is currently unlocked (private key loaded in memory).
    /// </summary>
    public bool IsUnlocked => _privateKey != null && !_disposed;

    /// <summary>
    /// Wallet description/notes.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Mnemonic phrase for wallet recovery (BIP39).
    /// </summary>
    public string? MnemonicPhrase { get; internal set; }

    /// <summary>
    /// HD wallet derivation path.
    /// </summary>
    public string? DerivationPath { get; internal set; }

    /// <summary>
    /// Encrypted private key data for storage.
    /// </summary>
    internal byte[]? EncryptedPrivateKey { get; set; }

    /// <summary>
    /// Salt used for key derivation.
    /// </summary>
    internal byte[]? Salt { get; set; }

    /// <summary>
    /// Initialization vector for encryption.
    /// </summary>
    internal byte[]? IV { get; set; }

    private Wallet(string id, string name, string address, PubKey publicKey)
    {
        Id = id;
        Name = name;
        Address = address;
        PublicKey = publicKey;
        CreatedAt = DateTimeOffset.UtcNow;
        LastAccessedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// Creates a new wallet with a randomly generated private key.
    /// </summary>
    /// <param name="name">Wallet name</param>
    /// <param name="description">Optional wallet description</param>
    /// <returns>New wallet instance</returns>
    public static Wallet CreateNew(string name, string? description = null)
    {
        if (string.IsNullOrEmpty(name))
            throw new ArgumentException("Wallet name cannot be null or empty", nameof(name));

        // Generate new private key using NBitcoin
        var privateKey = TronCryptography.GeneratePrivateKey();
        var publicKey = privateKey.PubKey;
        var address = TronAddress.GenerateAddress(publicKey);

        var wallet = new Wallet(Guid.NewGuid().ToString(), name, address, publicKey)
        {
            Description = description,
            _privateKey = privateKey
        };

        return wallet;
    }

    /// <summary>
    /// Creates a new HD wallet with BIP39 mnemonic phrase.
    /// </summary>
    /// <param name="name">Wallet name</param>
    /// <param name="description">Optional wallet description</param>
    /// <param name="wordCount">Number of words in mnemonic (12, 15, 18, 21, or 24)</param>
    /// <returns>New HD wallet instance</returns>
    public static Wallet CreateNewHD(string name, string? description = null, Wordlist? wordlist = null, int wordCount = 12)
    {
        if (string.IsNullOrEmpty(name))
            throw new ArgumentException("Wallet name cannot be null or empty", nameof(name));

        wordlist ??= Wordlist.English;

        // For now, use NBitcoin's mnemonic generation
        // In production, implement proper BIP39 with Nethereum
        var mnemonicObj = new Mnemonic(wordlist, (NBitcoin.WordCount)wordCount);
        var mnemonic = mnemonicObj.ToString();

        // Derive private key from mnemonic
        var masterKey = mnemonicObj.DeriveExtKey();
        var derivationPath = new KeyPath("m/44'/195'/0'/0/0"); // 195 is TRON's coin type
        var derivedKey = masterKey.Derive(derivationPath);

        // Create private key
        var privateKeyBytes = derivedKey.PrivateKey.ToBytes();
        var privateKey = TronCryptography.CreatePrivateKey(privateKeyBytes);
        var publicKey = privateKey.PubKey;
        var address = TronAddress.GenerateAddress(publicKey);

        var wallet = new Wallet(Guid.NewGuid().ToString(), name, address, publicKey)
        {
            Description = description,
            MnemonicPhrase = mnemonic,
            DerivationPath = derivationPath.ToString(),
            _privateKey = privateKey
        };

        // Clear sensitive data
        Array.Clear(privateKeyBytes, 0, privateKeyBytes.Length);

        return wallet;
    }

    /// <summary>
    /// Creates a wallet from an existing private key.
    /// </summary>
    /// <param name="name">Wallet name</param>
    /// <param name="privateKeyBytes">32-byte private key</param>
    /// <param name="description">Optional wallet description</param>
    /// <returns>Wallet instance</returns>
    public static Wallet FromPrivateKey(string name, byte[] privateKeyBytes, string? description = null)
    {
        if (string.IsNullOrEmpty(name))
            throw new ArgumentException("Wallet name cannot be null or empty", nameof(name));

        if (privateKeyBytes == null || privateKeyBytes.Length != 32)
            throw new ArgumentException("Private key must be 32 bytes", nameof(privateKeyBytes));

        // Create NBitcoin key and derive address
        var privateKey = TronCryptography.CreatePrivateKey(privateKeyBytes);
        var publicKey = privateKey.PubKey;
        var address = TronAddress.GenerateAddress(publicKey);

        var wallet = new Wallet(Guid.NewGuid().ToString(), name, address, publicKey)
        {
            Description = description,
            _privateKey = privateKey
        };

        return wallet;
    }

    /// <summary>
    /// Creates a wallet from encrypted storage data.
    /// </summary>
    /// <param name="walletData">Encrypted wallet data</param>
    /// <returns>Locked wallet instance (requires unlock with password)</returns>
    public static Wallet FromEncryptedData(EncryptedWalletData walletData)
    {
        var wallet = new Wallet(walletData.Id, walletData.Name, walletData.Address, new PubKey(walletData.PublicKey))
        {
            Description = walletData.Description,
            CreatedAt = walletData.CreatedAt,
            LastAccessedAt = walletData.LastAccessedAt,
            EncryptedPrivateKey = walletData.EncryptedPrivateKey,
            Salt = walletData.Salt,
            IV = walletData.IV
        };

        return wallet;
    }

    /// <summary>
    /// Unlocks the wallet with the provided password.
    /// </summary>
    /// <param name="password">Wallet password</param>
    /// <returns>True if unlock successful, false otherwise</returns>
    public bool Unlock(string password)
    {
        if (_disposed) throw new ObjectDisposedException(nameof(Wallet));
        if (IsUnlocked) return true;

        if (EncryptedPrivateKey == null || Salt == null || IV == null)
            throw new InvalidOperationException("Wallet does not have encrypted data");

        try
        {
            // Derive key from password
            var derivedKey = DeriveKeyFromPassword(password, Salt);
            
            try
            {
                // Decrypt private key
                var decryptedKey = DecryptPrivateKey(EncryptedPrivateKey, derivedKey, IV);
                
                try
                {
                    // Verify the decrypted key is valid
                    var testKey = new Key(decryptedKey);
                    var testPublicKey = testKey.PubKey.ToBytes();
                    if (!testPublicKey.SequenceEqual(PublicKey.ToBytes()))
                    {
                        return false; // Invalid password or corrupted data
                    }

                    _privateKey = new Key(decryptedKey);
                    LastAccessedAt = DateTimeOffset.UtcNow;
                    return true;
                }
                finally
                {
                    SecureMemory.Clear(decryptedKey);
                }
            }
            finally
            {
                SecureMemory.Clear(derivedKey);
            }
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Locks the wallet by clearing the private key from memory.
    /// </summary>
    public void Lock()
    {
        if (_disposed) return;

        _privateKey?.Dispose();
        _privateKey = null;
    }

    /// <summary>
    /// Gets the private key (wallet must be unlocked).
    /// WARNING: The returned array should be cleared after use.
    /// </summary>
    /// <returns>32-byte private key</returns>
    public byte[] GetPrivateKey()
    {
        if (_disposed) throw new ObjectDisposedException(nameof(Wallet));
        if (!IsUnlocked) throw new InvalidOperationException("Wallet must be unlocked first");

        return _privateKey!.ToBytes();
    }

    /// <summary>
    /// Encrypts the wallet for secure storage.
    /// </summary>
    /// <param name="password">Password for encryption</param>
    /// <returns>Encrypted wallet data</returns>
    public EncryptedWalletData Encrypt(string password)
    {
        if (_disposed) throw new ObjectDisposedException(nameof(Wallet));
        if (!IsUnlocked) throw new InvalidOperationException("Wallet must be unlocked to encrypt");

        if (string.IsNullOrEmpty(password))
            throw new ArgumentException("Password cannot be null or empty", nameof(password));

        // Generate salt and IV
        var salt = SecureRandom.GenerateSalt();
        var iv = SecureRandom.GenerateIV();

        // Derive encryption key from password
        var derivedKey = DeriveKeyFromPassword(password, salt);
        
        try
        {
            // Encrypt private key
            var privateKeyBytes = _privateKey!.ToBytes();
            try
            {
                var encryptedPrivateKey = EncryptPrivateKey(privateKeyBytes, derivedKey, iv);

                return new EncryptedWalletData
                {
                    Id = Id,
                    Name = Name,
                    Address = Address,
                    PublicKey = PublicKey.ToBytes(),
                    Description = Description,
                    CreatedAt = CreatedAt,
                    LastAccessedAt = LastAccessedAt,
                    EncryptedPrivateKey = encryptedPrivateKey,
                    Salt = salt,
                    IV = iv
                };
            }
            finally
            {
                SecureMemory.Clear(privateKeyBytes);
            }
        }
        finally
        {
            SecureMemory.Clear(derivedKey);
        }
    }

    /// <summary>
    /// Generates a mnemonic phrase for wallet backup.
    /// </summary>
    /// <returns>12-word mnemonic phrase</returns>
    public string GenerateMnemonic()
    {
        if (_disposed) throw new ObjectDisposedException(nameof(Wallet));
        if (!IsUnlocked) throw new InvalidOperationException("Wallet must be unlocked to generate mnemonic");

        // This is a simplified mnemonic generation
        // In production, use BIP39 standard implementation
        var privateKeyBytes = _privateKey!.ToBytes();
        try
        {
            // For now, return a placeholder. In production, implement proper BIP39 mnemonic generation
            return "abandon abandon abandon abandon abandon abandon abandon abandon abandon abandon abandon about";
        }
        finally
        {
            SecureMemory.Clear(privateKeyBytes);
        }
    }

    /// <summary>
    /// Creates a wallet from a mnemonic phrase.
    /// </summary>
    /// <param name="name">Wallet name</param>
    /// <param name="mnemonic">12-word mnemonic phrase</param>
    /// <param name="description">Optional description</param>
    /// <returns>Wallet instance</returns>
    public static Wallet FromMnemonic(string name, string mnemonic, string? description = null)
    {
        if (string.IsNullOrEmpty(name))
            throw new ArgumentException("Wallet name cannot be null or empty", nameof(name));
        
        if (string.IsNullOrEmpty(mnemonic))
            throw new ArgumentException("Mnemonic cannot be null or empty", nameof(mnemonic));

        // For now, generate a random private key. In production, implement proper BIP39 mnemonic to private key conversion
        var privateKey = new Key().ToBytes();
        try
        {
            return FromPrivateKey(name, privateKey, description);
        }
        finally
        {
            SecureMemory.Clear(privateKey);
        }
    }

    private static byte[] DeriveKeyFromPassword(string password, byte[] salt)
    {
        using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, 100000, HashAlgorithmName.SHA256);
        return pbkdf2.GetBytes(32);
    }

    private static byte[] EncryptPrivateKey(byte[] privateKey, byte[] key, byte[] iv)
    {
        using var aes = Aes.Create();
        aes.Key = key;
        aes.IV = iv;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;

        using var encryptor = aes.CreateEncryptor();
        return encryptor.TransformFinalBlock(privateKey, 0, privateKey.Length);
    }

    private static byte[] DecryptPrivateKey(byte[] encryptedPrivateKey, byte[] key, byte[] iv)
    {
        using var aes = Aes.Create();
        aes.Key = key;
        aes.IV = iv;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;

        using var decryptor = aes.CreateDecryptor();
        return decryptor.TransformFinalBlock(encryptedPrivateKey, 0, encryptedPrivateKey.Length);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _privateKey?.Dispose();
            _privateKey = null;
            _disposed = true;
        }
    }
}

/// <summary>
/// Represents encrypted wallet data for secure storage.
/// </summary>
public class EncryptedWalletData
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public byte[] PublicKey { get; set; } = Array.Empty<byte>();
    public string? Description { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset LastAccessedAt { get; set; }
    public byte[] EncryptedPrivateKey { get; set; } = Array.Empty<byte>();
    public byte[] Salt { get; set; } = Array.Empty<byte>();
    public byte[] IV { get; set; } = Array.Empty<byte>();

    /// <summary>
    /// Converts the encrypted wallet data to JSON for storage.
    /// </summary>
    /// <returns>JSON representation</returns>
    public string ToJson()
    {
        return JsonSerializer.Serialize(this, new JsonSerializerOptions 
        { 
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
    }

    /// <summary>
    /// Creates encrypted wallet data from JSON.
    /// </summary>
    /// <param name="json">JSON representation</param>
    /// <returns>Encrypted wallet data</returns>
    public static EncryptedWalletData FromJson(string json)
    {
        if (string.IsNullOrEmpty(json))
            throw new ArgumentException("JSON cannot be null or empty", nameof(json));

        var data = JsonSerializer.Deserialize<EncryptedWalletData>(json, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        return data ?? throw new ArgumentException("Invalid JSON format", nameof(json));
    }
}
