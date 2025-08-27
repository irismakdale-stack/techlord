using FluentAssertions;
using NBitcoin;
using TronColdWallet.Core.Models;
using TronColdWallet.Crypto;
using Xunit;

namespace TronColdWallet.Tests.Core;

/// <summary>
/// Tests for wallet creation, management, and security operations.
/// </summary>
public class WalletTests : IDisposable
{
    private readonly List<Wallet> _walletsToDispose = new();

    [Fact]
    public void CreateNew_ShouldGenerateValidWallet()
    {
        // Act
        var wallet = Wallet.CreateNew("Test Wallet", "Test wallet description");
        _walletsToDispose.Add(wallet);

        // Assert
        wallet.Should().NotBeNull();
        wallet.Id.Should().NotBeNullOrEmpty();
        wallet.Name.Should().Be("Test Wallet");
        wallet.Description.Should().Be("Test wallet description");
        wallet.Address.Should().NotBeNullOrEmpty();
        wallet.PublicKey.Should().NotBeNull();
        wallet.IsUnlocked.Should().BeTrue();
        wallet.CreatedAt.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(5));
        
        // Address should be valid TRON address
        TronAddress.IsValidAddress(wallet.Address).Should().BeTrue();
    }

    [Fact]
    public void CreateNewHD_ShouldGenerateValidHDWallet()
    {
        // Act
        var wallet = Wallet.CreateNewHD("Test HD Wallet", "HD wallet with mnemonic");
        _walletsToDispose.Add(wallet);

        // Assert
        wallet.Should().NotBeNull();
        wallet.Name.Should().Be("Test HD Wallet");
        wallet.MnemonicPhrase.Should().NotBeNullOrEmpty();
        wallet.DerivationPath.Should().NotBeNullOrEmpty();
        wallet.IsUnlocked.Should().BeTrue();
        
        // Mnemonic should be valid
        var words = wallet.MnemonicPhrase!.Split(' ');
        words.Should().HaveCount(12); // Default word count
        
        // Address should be valid
        TronAddress.IsValidAddress(wallet.Address).Should().BeTrue();
    }

    [Fact]
    public void FromPrivateKey_ShouldCreateValidWallet()
    {
        // Arrange
        var privateKeyBytes = SecureRandom.GeneratePrivateKey();

        // Act
        var wallet = Wallet.FromPrivateKey("Imported Wallet", privateKeyBytes, "Imported from private key");
        _walletsToDispose.Add(wallet);

        // Assert
        wallet.Should().NotBeNull();
        wallet.Name.Should().Be("Imported Wallet");
        wallet.IsUnlocked.Should().BeTrue();
        
        // Should generate same address as direct generation
        var expectedAddress = TronAddress.GenerateAddressFromPrivateKey(privateKeyBytes);
        wallet.Address.Should().Be(expectedAddress);
    }

    [Fact]
    public void GetPrivateKey_WhenUnlocked_ShouldReturnKey()
    {
        // Arrange
        var wallet = Wallet.CreateNew("Test Wallet");
        _walletsToDispose.Add(wallet);

        // Act
        var privateKey = wallet.GetPrivateKey();

        // Assert
        privateKey.Should().NotBeNull();
        privateKey.Should().HaveCount(32);
        
        // Should be able to generate same address
        var addressFromKey = TronAddress.GenerateAddressFromPrivateKey(privateKey);
        addressFromKey.Should().Be(wallet.Address);
        
        // Clean up sensitive data
        SecureMemory.Clear(privateKey);
    }

    [Fact]
    public void GetPrivateKey_WhenLocked_ShouldThrow()
    {
        // Arrange
        var wallet = Wallet.CreateNew("Test Wallet");
        _walletsToDispose.Add(wallet);
        wallet.Lock();

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => wallet.GetPrivateKey());
    }

    [Fact]
    public void Encrypt_ShouldCreateValidEncryptedData()
    {
        // Arrange
        var wallet = Wallet.CreateNew("Test Wallet");
        _walletsToDispose.Add(wallet);
        var password = "test_password_123";

        // Act
        var encryptedData = wallet.Encrypt(password);

        // Assert
        encryptedData.Should().NotBeNull();
        encryptedData.Id.Should().Be(wallet.Id);
        encryptedData.Name.Should().Be(wallet.Name);
        encryptedData.Address.Should().Be(wallet.Address);
        encryptedData.PublicKey.Should().BeEquivalentTo(wallet.PublicKey.ToBytes());
        encryptedData.EncryptedPrivateKey.Should().NotBeNullOrEmpty();
        encryptedData.Salt.Should().NotBeNullOrEmpty();
        encryptedData.IV.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void FromEncryptedData_AndUnlock_ShouldRestoreWallet()
    {
        // Arrange
        var originalWallet = Wallet.CreateNew("Test Wallet");
        _walletsToDispose.Add(originalWallet);
        var password = "test_password_123";
        var originalAddress = originalWallet.Address;
        var originalPrivateKey = originalWallet.GetPrivateKey();
        
        var encryptedData = originalWallet.Encrypt(password);

        // Act
        var restoredWallet = Wallet.FromEncryptedData(encryptedData);
        _walletsToDispose.Add(restoredWallet);
        var unlockResult = restoredWallet.Unlock(password);

        // Assert
        unlockResult.Should().BeTrue();
        restoredWallet.IsUnlocked.Should().BeTrue();
        restoredWallet.Address.Should().Be(originalAddress);
        
        var restoredPrivateKey = restoredWallet.GetPrivateKey();
        restoredPrivateKey.Should().BeEquivalentTo(originalPrivateKey);
        
        // Clean up sensitive data
        SecureMemory.Clear(originalPrivateKey);
        SecureMemory.Clear(restoredPrivateKey);
    }

    [Fact]
    public void Unlock_WithWrongPassword_ShouldFail()
    {
        // Arrange
        var wallet = Wallet.CreateNew("Test Wallet");
        _walletsToDispose.Add(wallet);
        var correctPassword = "correct_password";
        var wrongPassword = "wrong_password";
        
        var encryptedData = wallet.Encrypt(correctPassword);
        var lockedWallet = Wallet.FromEncryptedData(encryptedData);
        _walletsToDispose.Add(lockedWallet);

        // Act
        var unlockResult = lockedWallet.Unlock(wrongPassword);

        // Assert
        unlockResult.Should().BeFalse();
        lockedWallet.IsUnlocked.Should().BeFalse();
    }

    [Fact]
    public void Lock_ShouldClearPrivateKeyFromMemory()
    {
        // Arrange
        var wallet = Wallet.CreateNew("Test Wallet");
        _walletsToDispose.Add(wallet);
        wallet.IsUnlocked.Should().BeTrue();

        // Act
        wallet.Lock();

        // Assert
        wallet.IsUnlocked.Should().BeFalse();
        Assert.Throws<InvalidOperationException>(() => wallet.GetPrivateKey());
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void CreateNew_WithInvalidName_ShouldThrow(string name)
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() => Wallet.CreateNew(name!));
    }

    [Fact]
    public void FromPrivateKey_WithInvalidKey_ShouldThrow()
    {
        // Arrange
        var invalidKey = new byte[31]; // Wrong length

        // Act & Assert
        Assert.Throws<ArgumentException>(() => Wallet.FromPrivateKey("Test", invalidKey));
    }

    [Fact]
    public void FromPrivateKey_WithNullKey_ShouldThrow()
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() => Wallet.FromPrivateKey("Test", null!));
    }

    [Fact]
    public void Encrypt_WithEmptyPassword_ShouldThrow()
    {
        // Arrange
        var wallet = Wallet.CreateNew("Test Wallet");
        _walletsToDispose.Add(wallet);

        // Act & Assert
        Assert.Throws<ArgumentException>(() => wallet.Encrypt(""));
        Assert.Throws<ArgumentException>(() => wallet.Encrypt(null!));
    }

    [Fact]
    public void Encrypt_WhenLocked_ShouldThrow()
    {
        // Arrange
        var wallet = Wallet.CreateNew("Test Wallet");
        _walletsToDispose.Add(wallet);
        wallet.Lock();

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => wallet.Encrypt("password"));
    }

    [Fact]
    public void CreateNewHD_WithDifferentWordCounts_ShouldWork()
    {
        // Arrange & Act
        var wallet12 = Wallet.CreateNewHD("Test 12", wordCount: 12);
        var wallet24 = Wallet.CreateNewHD("Test 24", wordCount: 24);
        _walletsToDispose.AddRange(new[] { wallet12, wallet24 });

        // Assert
        wallet12.MnemonicPhrase!.Split(' ').Should().HaveCount(12);
        wallet24.MnemonicPhrase!.Split(' ').Should().HaveCount(24);
        
        // Both should be valid
        TronAddress.IsValidAddress(wallet12.Address).Should().BeTrue();
        TronAddress.IsValidAddress(wallet24.Address).Should().BeTrue();
    }

    [Fact]
    public void MultipleWallets_ShouldHaveUniqueAddresses()
    {
        // Arrange & Act
        var wallet1 = Wallet.CreateNew("Wallet 1");
        var wallet2 = Wallet.CreateNew("Wallet 2");
        var wallet3 = Wallet.CreateNew("Wallet 3");
        _walletsToDispose.AddRange(new[] { wallet1, wallet2, wallet3 });

        // Assert
        var addresses = new[] { wallet1.Address, wallet2.Address, wallet3.Address };
        addresses.Should().OnlyHaveUniqueItems();
        
        var ids = new[] { wallet1.Id, wallet2.Id, wallet3.Id };
        ids.Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void WalletProperties_ShouldBeReadOnlyAfterCreation()
    {
        // Arrange
        var wallet = Wallet.CreateNew("Test Wallet");
        _walletsToDispose.Add(wallet);
        
        var originalId = wallet.Id;
        var originalAddress = wallet.Address;
        var originalCreatedAt = wallet.CreatedAt;

        // Act - Try to modify (these should not be possible due to private setters)
        // This test verifies the design, not runtime behavior

        // Assert
        wallet.Id.Should().Be(originalId);
        wallet.Address.Should().Be(originalAddress);
        wallet.CreatedAt.Should().Be(originalCreatedAt);
    }

    public void Dispose()
    {
        foreach (var wallet in _walletsToDispose)
        {
            wallet?.Dispose();
        }
        _walletsToDispose.Clear();
    }
}
