using FluentAssertions;
using NBitcoin;
using TronColdWallet.Crypto;
using Xunit;

namespace TronColdWallet.Tests.Crypto;

/// <summary>
/// Comprehensive tests for TRON cryptographic operations using production libraries.
/// </summary>
public class TronCryptographyTests
{
    [Fact]
    public void GeneratePrivateKey_ShouldCreateValidKey()
    {
        // Act
        var privateKey = TronCryptography.GeneratePrivateKey();

        // Assert
        privateKey.Should().NotBeNull();
        privateKey.ToBytes().Should().NotBeNull();
        
        var keyBytes = privateKey.ToBytes();
        keyBytes.Should().HaveCount(32);
        keyBytes.Should().NotBeEquivalentTo(new byte[32]); // Should not be all zeros
    }

    [Fact]
    public void CreatePrivateKey_WithValidBytes_ShouldSucceed()
    {
        // Arrange
        var keyBytes = SecureRandom.GeneratePrivateKey();

        // Act
        var privateKey = TronCryptography.CreatePrivateKey(keyBytes);

        // Assert
        privateKey.Should().NotBeNull();
        privateKey.ToBytes().Should().NotBeNull();
        privateKey.ToBytes().Should().BeEquivalentTo(keyBytes);
    }

    [Fact]
    public void CreatePrivateKey_WithInvalidBytes_ShouldThrow()
    {
        // Arrange
        var invalidKeyBytes = new byte[31]; // Wrong length

        // Act & Assert
        Assert.Throws<ArgumentException>(() => TronCryptography.CreatePrivateKey(invalidKeyBytes));
    }

    [Fact]
    public void GetPublicKey_ShouldReturnCorrectFormat()
    {
        // Arrange
        var privateKey = TronCryptography.GeneratePrivateKey();

        // Act
        var uncompressedPubKey = TronCryptography.GetPublicKey(privateKey, compressed: false);
        var compressedPubKey = TronCryptography.GetPublicKey(privateKey, compressed: true);

        // Assert
        uncompressedPubKey.Should().HaveCount(65);
        uncompressedPubKey[0].Should().Be(0x04); // Uncompressed prefix

        compressedPubKey.Should().HaveCount(33);
        compressedPubKey[0].Should().BeOneOf((byte)0x02, (byte)0x03); // Compressed prefix
    }

    [Fact]
    public void SignAndVerify_ShouldWorkCorrectly()
    {
        // Arrange
        var privateKey = TronCryptography.GeneratePrivateKey();
        var publicKey = privateKey.PubKey;
        var messageHash = TronCryptography.Sha256(System.Text.Encoding.UTF8.GetBytes("test message"));

        // Act
        var signature = TronCryptography.Sign(messageHash, privateKey);
        var isValid = TronCryptography.VerifySignature(messageHash, signature, publicKey);

        // Assert
        signature.Should().NotBeNull();
        isValid.Should().BeTrue();
    }

    [Fact]
    public void SignWithRecovery_ShouldAllowPublicKeyRecovery()
    {
        // Arrange
        var privateKey = TronCryptography.GeneratePrivateKey();
        var expectedPublicKey = privateKey.PubKey;
        var messageHash = TronCryptography.Sha256(System.Text.Encoding.UTF8.GetBytes("test message"));

        // Act
        var tronSignature = TronCryptography.SignWithRecovery(messageHash, privateKey);
        var recoveredPublicKey = TronCryptography.RecoverPublicKey(messageHash, tronSignature.Signature, tronSignature.RecoveryId);

        // Assert
        tronSignature.Should().NotBeNull();
        tronSignature.RecoveryId.Should().BeInRange(0, 3);
        recoveredPublicKey.Should().NotBeNull();
        recoveredPublicKey!.ToBytes().Should().BeEquivalentTo(expectedPublicKey.ToBytes());
    }

    [Fact]
    public void Keccak256_ShouldProduceConsistentResults()
    {
        // Arrange
        var input = System.Text.Encoding.UTF8.GetBytes("test input");

        // Act
        var hash1 = TronCryptography.Keccak256(input);
        var hash2 = TronCryptography.Keccak256(input);

        // Assert
        hash1.Should().HaveCount(32);
        hash1.Should().BeEquivalentTo(hash2);
        hash1.Should().NotBeEquivalentTo(new byte[32]); // Should not be all zeros
    }

    [Fact]
    public void Sha256_ShouldProduceConsistentResults()
    {
        // Arrange
        var input = System.Text.Encoding.UTF8.GetBytes("test input");

        // Act
        var hash1 = TronCryptography.Sha256(input);
        var hash2 = TronCryptography.Sha256(input);

        // Assert
        hash1.Should().HaveCount(32);
        hash1.Should().BeEquivalentTo(hash2);
    }

    [Fact]
    public void DoubleSha256_ShouldProduceCorrectResult()
    {
        // Arrange
        var input = System.Text.Encoding.UTF8.GetBytes("test input");

        // Act
        var doubleSha = TronCryptography.DoubleSha256(input);
        var manualDouble = TronCryptography.Sha256(TronCryptography.Sha256(input));

        // Assert
        doubleSha.Should().BeEquivalentTo(manualDouble);
    }

    [Fact]
    public void IsValidPrivateKey_ShouldValidateCorrectly()
    {
        // Arrange
        var validKey = SecureRandom.GeneratePrivateKey();
        var invalidKey = new byte[32]; // All zeros
        var wrongLengthKey = new byte[31];

        // Act & Assert
        TronCryptography.IsValidPrivateKey(validKey).Should().BeTrue();
        TronCryptography.IsValidPrivateKey(invalidKey).Should().BeFalse();
        TronCryptography.IsValidPrivateKey(wrongLengthKey).Should().BeFalse();
        TronCryptography.IsValidPrivateKey(null!).Should().BeFalse();
    }

    [Fact]
    public void IsValidPublicKey_ShouldValidateCorrectly()
    {
        // Arrange
        var privateKey = TronCryptography.GeneratePrivateKey();
        var validUncompressed = TronCryptography.GetPublicKey(privateKey, false);
        var validCompressed = TronCryptography.GetPublicKey(privateKey, true);
        var invalidKey = new byte[65]; // All zeros with correct length

        // Act & Assert
        TronCryptography.IsValidPublicKey(validUncompressed).Should().BeTrue();
        TronCryptography.IsValidPublicKey(validCompressed).Should().BeTrue();
        TronCryptography.IsValidPublicKey(invalidKey).Should().BeFalse();
        TronCryptography.IsValidPublicKey(null!).Should().BeFalse();
    }

    [Fact]
    public void TronSignature_ToAndFromBytes_ShouldRoundTrip()
    {
        // Arrange
        var privateKey = TronCryptography.GeneratePrivateKey();
        var messageHash = TronCryptography.Sha256(System.Text.Encoding.UTF8.GetBytes("test message"));
        var originalSignature = TronCryptography.SignWithRecovery(messageHash, privateKey);

        // Act
        var signatureBytes = originalSignature.ToBytes();
        var reconstructedSignature = TronSignature.FromBytes(signatureBytes);

        // Assert
        signatureBytes.Should().HaveCount(65);
        reconstructedSignature.RecoveryId.Should().Be(originalSignature.RecoveryId);
        
        // Verify the reconstructed signature works
        var recoveredKey = TronCryptography.RecoverPublicKey(messageHash, reconstructedSignature.Signature, reconstructedSignature.RecoveryId);
        recoveredKey.Should().NotBeNull();
        recoveredKey!.ToBytes().Should().BeEquivalentTo(privateKey.PubKey.ToBytes());
    }

    [Theory]
    [InlineData("")]
    [InlineData("test")]
    [InlineData("The quick brown fox jumps over the lazy dog")]
    [InlineData("Lorem ipsum dolor sit amet, consectetur adipiscing elit")]
    public void Keccak256_WithVariousInputs_ShouldProduceValidHashes(string input)
    {
        // Arrange
        var inputBytes = System.Text.Encoding.UTF8.GetBytes(input);

        // Act
        var hash = TronCryptography.Keccak256(inputBytes);

        // Assert
        hash.Should().HaveCount(32);
        
        // Hash should be deterministic
        var hash2 = TronCryptography.Keccak256(inputBytes);
        hash.Should().BeEquivalentTo(hash2);
    }

    [Fact]
    public void SignatureVerification_WithWrongPublicKey_ShouldFail()
    {
        // Arrange
        var privateKey1 = TronCryptography.GeneratePrivateKey();
        var privateKey2 = TronCryptography.GeneratePrivateKey();
        var messageHash = TronCryptography.Sha256(System.Text.Encoding.UTF8.GetBytes("test message"));

        // Act
        var signature = TronCryptography.Sign(messageHash, privateKey1);
        var isValid = TronCryptography.VerifySignature(messageHash, signature, privateKey2.PubKey);

        // Assert
        isValid.Should().BeFalse();
    }

    [Fact]
    public void SignatureVerification_WithWrongMessage_ShouldFail()
    {
        // Arrange
        var privateKey = TronCryptography.GeneratePrivateKey();
        var messageHash1 = TronCryptography.Sha256(System.Text.Encoding.UTF8.GetBytes("message 1"));
        var messageHash2 = TronCryptography.Sha256(System.Text.Encoding.UTF8.GetBytes("message 2"));

        // Act
        var signature = TronCryptography.Sign(messageHash1, privateKey);
        var isValid = TronCryptography.VerifySignature(messageHash2, signature, privateKey.PubKey);

        // Assert
        isValid.Should().BeFalse();
    }
}
