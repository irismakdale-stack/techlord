using FluentAssertions;
using NBitcoin;
using TronColdWallet.Crypto;
using Xunit;

namespace TronColdWallet.Tests.Crypto;

/// <summary>
/// Tests for TRON address generation and validation.
/// </summary>
public class TronAddressTests
{
    [Fact]
    public void GenerateAddress_FromPrivateKey_ShouldProduceValidAddress()
    {
        // Arrange
        var privateKey = TronCryptography.GeneratePrivateKey();

        // Act
        var address = TronAddress.GenerateAddressFromPrivateKey(privateKey);

        // Assert
        address.Should().NotBeNullOrEmpty();
        address.Should().StartWith("T");
        address.Length.Should().BeInRange(30, 35); // Typical TRON address length
        TronAddress.IsValidAddress(address).Should().BeTrue();
    }

    [Fact]
    public void GenerateAddress_FromPrivateKeyBytes_ShouldProduceValidAddress()
    {
        // Arrange
        var privateKeyBytes = SecureRandom.GeneratePrivateKey();

        // Act
        var address = TronAddress.GenerateAddressFromPrivateKey(privateKeyBytes);

        // Assert
        address.Should().NotBeNullOrEmpty();
        address.Should().StartWith("T");
        TronAddress.IsValidAddress(address).Should().BeTrue();
    }

    [Fact]
    public void GenerateAddress_FromPublicKey_ShouldProduceValidAddress()
    {
        // Arrange
        var privateKey = TronCryptography.GeneratePrivateKey();
        var publicKey = privateKey.PubKey;

        // Act
        var address = TronAddress.GenerateAddress(publicKey);

        // Assert
        address.Should().NotBeNullOrEmpty();
        address.Should().StartWith("T");
        TronAddress.IsValidAddress(address).Should().BeTrue();
    }

    [Fact]
    public void GenerateAddress_FromPublicKeyBytes_ShouldProduceValidAddress()
    {
        // Arrange
        var privateKey = TronCryptography.GeneratePrivateKey();
        var publicKeyBytes = TronCryptography.GetPublicKey(privateKey, compressed: false);

        // Act
        var address = TronAddress.GenerateAddress(publicKeyBytes);

        // Assert
        address.Should().NotBeNullOrEmpty();
        address.Should().StartWith("T");
        TronAddress.IsValidAddress(address).Should().BeTrue();
    }

    [Fact]
    public void GenerateAddress_SamePrivateKey_ShouldProduceSameAddress()
    {
        // Arrange
        var privateKeyBytes = SecureRandom.GeneratePrivateKey();
        var privateKey1 = TronCryptography.CreatePrivateKey(privateKeyBytes);
        var privateKey2 = TronCryptography.CreatePrivateKey(privateKeyBytes);

        // Act
        var address1 = TronAddress.GenerateAddressFromPrivateKey(privateKey1);
        var address2 = TronAddress.GenerateAddressFromPrivateKey(privateKey2);

        // Assert
        address1.Should().Be(address2);
    }

    [Fact]
    public void GenerateAddress_DifferentPrivateKeys_ShouldProduceDifferentAddresses()
    {
        // Arrange
        var privateKey1 = TronCryptography.GeneratePrivateKey();
        var privateKey2 = TronCryptography.GeneratePrivateKey();

        // Act
        var address1 = TronAddress.GenerateAddressFromPrivateKey(privateKey1);
        var address2 = TronAddress.GenerateAddressFromPrivateKey(privateKey2);

        // Assert
        address1.Should().NotBe(address2);
    }

    [Theory]
    [InlineData("TLyqzVGLV1srkB7dToTAEqgDSfPtXRJZYH")] // Valid TRON address
    [InlineData("TR7NHqjeKQxGTCi8q8ZY4pL8otSzgjLj6t")] // USDT contract address
    public void IsValidAddress_WithValidAddresses_ShouldReturnTrue(string address)
    {
        // Act & Assert
        TronAddress.IsValidAddress(address).Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("invalid")]
    [InlineData("1BvBMSEYstWetqTFn5Au4m4GFg7xJaNVN2")] // Bitcoin address
    [InlineData("0x742d35Cc6634C0532925a3b8D400E4C3f8c64B4")] // Ethereum address
    [InlineData("TLyqzVGLV1srkB7dToTAEqgDSfPtXRJZY")] // Too short
    [InlineData("TLyqzVGLV1srkB7dToTAEqgDSfPtXRJZYHX")] // Too long
    public void IsValidAddress_WithInvalidAddresses_ShouldReturnFalse(string address)
    {
        // Act & Assert
        TronAddress.IsValidAddress(address).Should().BeFalse();
    }

    [Fact]
    public void ToHex_WithValidAddress_ShouldReturnHexRepresentation()
    {
        // Arrange
        var privateKey = TronCryptography.GeneratePrivateKey();
        var address = TronAddress.GenerateAddressFromPrivateKey(privateKey);

        // Act
        var hexAddress = TronAddress.ToHex(address);

        // Assert
        hexAddress.Should().NotBeNullOrEmpty();
        hexAddress.Should().StartWith("41"); // TRON prefix in hex
        hexAddress.Length.Should().Be(42); // 21 bytes * 2 = 42 hex characters
        
        // Should be valid hex
        Assert.True(IsValidHex(hexAddress));
    }

    [Fact]
    public void FromHex_WithValidHex_ShouldReturnValidAddress()
    {
        // Arrange
        var privateKey = TronCryptography.GeneratePrivateKey();
        var originalAddress = TronAddress.GenerateAddressFromPrivateKey(privateKey);
        var hexAddress = TronAddress.ToHex(originalAddress);

        // Act
        var reconstructedAddress = TronAddress.FromHex(hexAddress);

        // Assert
        reconstructedAddress.Should().Be(originalAddress);
        TronAddress.IsValidAddress(reconstructedAddress).Should().BeTrue();
    }

    [Fact]
    public void FromHex_WithHexPrefix_ShouldWork()
    {
        // Arrange
        var privateKey = TronCryptography.GeneratePrivateKey();
        var originalAddress = TronAddress.GenerateAddressFromPrivateKey(privateKey);
        var hexAddress = "0x" + TronAddress.ToHex(originalAddress);

        // Act
        var reconstructedAddress = TronAddress.FromHex(hexAddress);

        // Assert
        reconstructedAddress.Should().Be(originalAddress);
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid")]
    [InlineData("41")] // Too short
    [InlineData("410000000000000000000000000000000000000000XX")] // Invalid hex characters
    [InlineData("420000000000000000000000000000000000000000")] // Wrong prefix
    public void FromHex_WithInvalidHex_ShouldThrow(string hexAddress)
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() => TronAddress.FromHex(hexAddress));
    }

    [Fact]
    public void ToHex_WithInvalidAddress_ShouldThrow()
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() => TronAddress.ToHex("invalid_address"));
    }

    [Fact]
    public void AddressGeneration_ShouldBeConsistentAcrossFormats()
    {
        // Arrange
        var privateKey = TronCryptography.GeneratePrivateKey();

        // Act
        var addressFromKey = TronAddress.GenerateAddressFromPrivateKey(privateKey);
        var addressFromPubKey = TronAddress.GenerateAddress(privateKey.PubKey);
        var addressFromBytes = TronAddress.GenerateAddressFromPrivateKey(privateKey.ToBytes());

        // Assert
        addressFromKey.Should().Be(addressFromPubKey);
        addressFromKey.Should().Be(addressFromBytes);
    }

    [Fact]
    public void AddressGeneration_WithCompressedAndUncompressedPublicKey_ShouldProduceSameAddress()
    {
        // Arrange
        var privateKey = TronCryptography.GeneratePrivateKey();
        var uncompressedPubKeyBytes = TronCryptography.GetPublicKey(privateKey, compressed: false);
        var compressedPubKeyBytes = TronCryptography.GetPublicKey(privateKey, compressed: true);

        // Act
        var addressFromUncompressed = TronAddress.GenerateAddress(uncompressedPubKeyBytes);
        var addressFromCompressed = TronAddress.GenerateAddress(compressedPubKeyBytes);

        // Assert
        addressFromUncompressed.Should().Be(addressFromCompressed);
    }

    [Fact]
    public void GenerateAddress_WithNullInputs_ShouldThrow()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => TronAddress.GenerateAddress((PubKey)null!));
        Assert.Throws<ArgumentNullException>(() => TronAddress.GenerateAddress((byte[])null!));
        Assert.Throws<ArgumentNullException>(() => TronAddress.GenerateAddressFromPrivateKey((Key)null!));
        Assert.Throws<ArgumentNullException>(() => TronAddress.GenerateAddressFromPrivateKey((byte[])null!));
    }

    [Fact]
    public void GenerateAddress_WithInvalidPrivateKeyLength_ShouldThrow()
    {
        // Arrange
        var invalidKey = new byte[31]; // Wrong length

        // Act & Assert
        Assert.Throws<ArgumentException>(() => TronAddress.GenerateAddressFromPrivateKey(invalidKey));
    }

    private static bool IsValidHex(string hex)
    {
        return hex.All(c => "0123456789abcdefABCDEF".Contains(c));
    }
}
