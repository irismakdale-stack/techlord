using Microsoft.Extensions.Logging;
using Moq;
using System.Text.Json;
using TronColdWallet.Core.Models;
using TronColdWallet.Core.Services;
using TronColdWallet.Services;
using Xunit;

namespace TronColdWallet.Tests.Services;

public class SecurityValidationServiceTests
{
    private readonly Mock<ILogger<SecurityValidationService>> _mockLogger;
    private readonly Mock<ISecurityService> _mockSecurityService;
    private readonly SecurityValidationService _service;

    public SecurityValidationServiceTests()
    {
        _mockLogger = new Mock<ILogger<SecurityValidationService>>();
        _mockSecurityService = new Mock<ISecurityService>();

        _service = new SecurityValidationService(_mockLogger.Object, _mockSecurityService.Object);
    }

    [Fact]
    public async Task ValidateSecureDataPackageAsync_ValidPackage_ReturnsSecure()
    {
        // Arrange
        var sourceInfo = new DataSourceInfo
        {
            Provider = "TronGrid",
            ApiEndpoint = "https://api.trongrid.io",
            Addresses = new List<string> { "TTestAddress" }
        };

        var securePackage = SecureDataPackage.Create(
            DataPackageType.TransactionHistory,
            "[]",
            sourceInfo);

        _mockSecurityService.Setup(x => x.CheckSecurityEnvironmentAsync())
            .ReturnsAsync(new SecurityEnvironmentResult { IsSecure = true });

        // Act
        var result = await _service.ValidateSecureDataPackageAsync(securePackage);

        // Assert
        Assert.True(result.IsSecure);
        Assert.Equal(SecurityRiskLevel.Low, result.RiskLevel);
        Assert.Empty(result.SecurityIssues.Where(i => i.IsBlocking));
    }

    [Fact]
    public async Task ValidateSecureDataPackageAsync_IntegrityFailure_ReturnsInsecure()
    {
        // Arrange
        var securePackage = new SecureDataPackage
        {
            Version = "1.0",
            DataType = DataPackageType.TransactionHistory,
            Payload = "[]",
            Checksum = "invalid-checksum",
            SourceInfo = new DataSourceInfo
            {
                Provider = "TronGrid",
                Addresses = new List<string> { "TTestAddress" }
            }
        };

        _mockSecurityService.Setup(x => x.CheckSecurityEnvironmentAsync())
            .ReturnsAsync(new SecurityEnvironmentResult { IsSecure = true });

        // Act
        var result = await _service.ValidateSecureDataPackageAsync(securePackage);

        // Assert
        Assert.False(result.IsSecure);
        Assert.Equal(SecurityRiskLevel.High, result.RiskLevel);
        Assert.Contains(result.SecurityIssues, i => i.IssueType == "Integrity Violation" && i.IsBlocking);
    }

    [Fact]
    public async Task ValidateSecureDataPackageAsync_UntrustedSource_ReturnsInsecure()
    {
        // Arrange
        var sourceInfo = new DataSourceInfo
        {
            Provider = "UntrustedProvider",
            ApiEndpoint = "http://malicious-api.com", // HTTP instead of HTTPS
            Addresses = new List<string> { "TTestAddress" }
        };

        var securePackage = SecureDataPackage.Create(
            DataPackageType.TransactionHistory,
            "[]",
            sourceInfo);

        _mockSecurityService.Setup(x => x.CheckSecurityEnvironmentAsync())
            .ReturnsAsync(new SecurityEnvironmentResult { IsSecure = true });

        // Act
        var result = await _service.ValidateSecureDataPackageAsync(securePackage);

        // Assert
        Assert.False(result.IsSecure);
        Assert.Equal(SecurityRiskLevel.High, result.RiskLevel);
        Assert.Contains(result.SecurityIssues, i => i.IssueType == "Untrusted Source" && i.IsBlocking);
    }

    [Fact]
    public async Task ValidateBlockchainDataAsync_ValidData_ReturnsSecure()
    {
        // Arrange
        var blockchainData = new BlockchainDataCollection
        {
            Transactions = new List<BlockchainTransaction>
            {
                new BlockchainTransaction
                {
                    TxId = "valid-tx-id",
                    BlockTimeStamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    Result = "SUCCESS"
                }
            },
            Accounts = new List<BlockchainAccount>
            {
                new BlockchainAccount
                {
                    Address = "TValidAddress123456789",
                    Balance = 100m
                }
            }
        };

        // Act
        var result = await _service.ValidateBlockchainDataAsync(blockchainData);

        // Assert
        Assert.True(result.IsSecure);
        Assert.Equal(SecurityRiskLevel.Low, result.RiskLevel);
    }

    [Fact]
    public async Task ValidateTransactionDataAsync_HighVolumeTransactions_ReturnsWarning()
    {
        // Arrange
        var walletAddress = "TTestAddress";
        var transactions = new List<BlockchainTransaction>
        {
            new BlockchainTransaction
            {
                TxId = "high-volume-tx",
                BlockTimeStamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Contract = new List<ContractInfo>
                {
                    new ContractInfo
                    {
                        Parameter = new ContractParameter
                        {
                            Value = new ContractValue
                            {
                                Amount = 2_000_000_000_000 // 2 million TRX in SUN
                            }
                        }
                    }
                }
            }
        };

        // Act
        var result = await _service.ValidateTransactionDataAsync(transactions, walletAddress);

        // Assert
        Assert.True(result.IsSecure); // Still secure, but with warnings
        Assert.Contains(result.SecurityIssues, i => i.IssueType == "High Volume Transaction");
    }

    [Fact]
    public async Task ValidateTransactionDataAsync_RapidSequence_ReturnsWarning()
    {
        // Arrange
        var walletAddress = "TTestAddress";
        var baseTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var transactions = new List<BlockchainTransaction>
        {
            new BlockchainTransaction
            {
                TxId = "tx1",
                BlockTimeStamp = baseTime,
                Result = "SUCCESS"
            },
            new BlockchainTransaction
            {
                TxId = "tx2",
                BlockTimeStamp = baseTime + 1000, // 1 second later
                Result = "SUCCESS"
            }
        };

        // Act
        var result = await _service.ValidateTransactionDataAsync(transactions, walletAddress);

        // Assert
        Assert.True(result.IsSecure);
        Assert.Contains(result.SecurityIssues, i => i.IssueType == "Rapid Transaction Sequence");
    }

    [Fact]
    public async Task ValidateSecurityEnvironmentAsync_SecureEnvironment_ReturnsSecure()
    {
        // Arrange
        _mockSecurityService.Setup(x => x.CheckSecurityEnvironmentAsync())
            .ReturnsAsync(new SecurityEnvironmentResult { IsSecure = true });

        // Act
        var result = await _service.ValidateSecurityEnvironmentAsync();

        // Assert
        Assert.True(result.IsSecure);
        Assert.True(result.HasSecureStorage);
        Assert.True(result.HasTrustedExecution);
    }

    [Fact]
    public async Task ValidateSecurityEnvironmentAsync_InsecureEnvironment_ReturnsInsecure()
    {
        // Arrange
        _mockSecurityService.Setup(x => x.CheckSecurityEnvironmentAsync())
            .ReturnsAsync(new SecurityEnvironmentResult { IsSecure = false });

        // Act
        var result = await _service.ValidateSecurityEnvironmentAsync();

        // Assert
        Assert.False(result.IsSecure);
        Assert.False(result.HasSecureStorage);
        Assert.Contains(result.Issues, i => i.IssueType == "Insecure Storage");
    }

    [Fact]
    public async Task AnalyzePotentialThreatsAsync_CleanData_ReturnsNoThreats()
    {
        // Arrange
        var cleanData = new { message = "This is clean data", amount = 100 };

        // Act
        var result = await _service.AnalyzePotentialThreatsAsync(cleanData);

        // Assert
        Assert.False(result.ThreatsDetected);
        Assert.Equal(ThreatRiskLevel.None, result.OverallRiskLevel);
        Assert.Empty(result.DetectedThreats);
    }

    [Fact]
    public async Task AnalyzePotentialThreatsAsync_SuspiciousPatterns_ReturnsThreats()
    {
        // Arrange
        var suspiciousData = new { script = "<script>alert('xss')</script>", data = "javascript:void(0)" };

        // Act
        var result = await _service.AnalyzePotentialThreatsAsync(suspiciousData);

        // Assert
        Assert.True(result.ThreatsDetected);
        Assert.True(result.OverallRiskLevel >= ThreatRiskLevel.Medium);
        Assert.Contains(result.DetectedThreats, t => t.ThreatType == "Suspicious Pattern");
    }

    [Fact]
    public async Task ValidateDataSourceAsync_TrustedProvider_ReturnsValid()
    {
        // Arrange
        var sourceInfo = new DataSourceInfo
        {
            Provider = "TronGrid",
            ApiEndpoint = "https://api.trongrid.io",
            QueryParameters = new Dictionary<string, string>
            {
                ["limit"] = "100",
                ["only_confirmed"] = "true"
            }
        };

        // Act
        var result = await _service.ValidateDataSourceAsync(sourceInfo);

        // Assert
        Assert.True(result.IsTrusted);
        Assert.True(result.IsVerified);
        Assert.Empty(result.SecurityConcerns);
    }

    [Fact]
    public async Task ValidateDataSourceAsync_UntrustedProvider_ReturnsInvalid()
    {
        // Arrange
        var sourceInfo = new DataSourceInfo
        {
            Provider = "UnknownProvider",
            ApiEndpoint = "http://insecure-api.com", // HTTP instead of HTTPS
            QueryParameters = new Dictionary<string, string>()
        };

        // Act
        var result = await _service.ValidateDataSourceAsync(sourceInfo);

        // Assert
        Assert.False(result.IsTrusted);
        Assert.False(result.IsVerified);
        Assert.Contains("API endpoint does not use HTTPS", result.SecurityConcerns);
    }

    [Fact]
    public async Task ValidateDataIntegrityAsync_ValidChecksum_ReturnsValid()
    {
        // Arrange
        var data = "test data for integrity check";
        var expectedChecksum = "b94d27b9934d3e08a52e52d7da7dabfac484efe37a5380ee9088f7ace2efcde9"; // SHA-256 of "hello world"
        
        // Calculate actual checksum for our test data
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var hash = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(data));
        var actualChecksum = Convert.ToHexString(hash).ToLowerInvariant();

        // Act
        var result = await _service.ValidateDataIntegrityAsync(data, actualChecksum);

        // Assert
        Assert.True(result.IsIntegrityValid);
        Assert.True(result.ChecksumMatches);
        Assert.Equal(actualChecksum, result.CalculatedChecksum);
        Assert.Empty(result.IntegrityIssues);
    }

    [Fact]
    public async Task ValidateDataIntegrityAsync_InvalidChecksum_ReturnsInvalid()
    {
        // Arrange
        var data = "test data for integrity check";
        var invalidChecksum = "invalid-checksum-value";

        // Act
        var result = await _service.ValidateDataIntegrityAsync(data, invalidChecksum);

        // Assert
        Assert.False(result.IsIntegrityValid);
        Assert.False(result.ChecksumMatches);
        Assert.NotEqual(invalidChecksum, result.CalculatedChecksum);
        Assert.Contains("Checksum mismatch - data may have been tampered with", result.IntegrityIssues);
    }

    [Fact]
    public async Task ValidatePrivacyProtectionAsync_CleanData_ReturnsProtected()
    {
        // Arrange
        var cleanData = new { address = "TPublicAddress123", amount = 100 };

        // Act
        var result = await _service.ValidatePrivacyProtectionAsync(cleanData);

        // Assert
        Assert.True(result.IsPrivacyProtected);
        Assert.Empty(result.DetectedLeaks);
    }

    [Fact]
    public async Task ValidatePrivacyProtectionAsync_PotentialPrivateKey_ReturnsUnprotected()
    {
        // Arrange
        var dataWithPotentialKey = new 
        { 
            address = "TPublicAddress123", 
            key = "1234567890abcdef1234567890abcdef1234567890abcdef1234567890abcdef" // 64 hex chars
        };

        // Act
        var result = await _service.ValidatePrivacyProtectionAsync(dataWithPotentialKey);

        // Assert
        Assert.False(result.IsPrivacyProtected);
        Assert.Contains(result.DetectedLeaks, l => l.LeakType == "Potential Private Key");
    }

    [Fact]
    public async Task ValidatePrivacyProtectionAsync_EmailAddress_ReturnsLeak()
    {
        // Arrange
        var dataWithEmail = new { contact = "user@example.com", address = "TPublicAddress123" };

        // Act
        var result = await _service.ValidatePrivacyProtectionAsync(dataWithEmail);

        // Assert
        Assert.Contains(result.DetectedLeaks, l => l.LeakType == "Email Address");
        Assert.Contains("Review data for sensitive information", result.PrivacyRecommendations);
    }
}
