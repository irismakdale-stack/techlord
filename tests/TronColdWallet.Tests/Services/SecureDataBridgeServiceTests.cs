using Microsoft.Extensions.Logging;
using Moq;
using System.Text.Json;
using TronColdWallet.Core.Models;
using TronColdWallet.Core.Services;
using TronColdWallet.Services;
using Xunit;

namespace TronColdWallet.Tests.Services;

public class SecureDataBridgeServiceTests
{
    private readonly Mock<ILogger<SecureDataBridgeService>> _mockLogger;
    private readonly Mock<IFileService> _mockFileService;
    private readonly Mock<ISecurityService> _mockSecurityService;
    private readonly Mock<ISecurityValidationService> _mockSecurityValidationService;
    private readonly Mock<ITransactionImportService> _mockTransactionImportService;
    private readonly Mock<IBalanceService> _mockBalanceService;
    private readonly Mock<IWalletService> _mockWalletService;
    private readonly SecureDataBridgeService _service;

    public SecureDataBridgeServiceTests()
    {
        _mockLogger = new Mock<ILogger<SecureDataBridgeService>>();
        _mockFileService = new Mock<IFileService>();
        _mockSecurityService = new Mock<ISecurityService>();
        _mockSecurityValidationService = new Mock<ISecurityValidationService>();
        _mockTransactionImportService = new Mock<ITransactionImportService>();
        _mockBalanceService = new Mock<IBalanceService>();
        _mockWalletService = new Mock<IWalletService>();

        _service = new SecureDataBridgeService(
            _mockLogger.Object,
            _mockFileService.Object,
            _mockSecurityService.Object,
            _mockSecurityValidationService.Object,
            _mockTransactionImportService.Object,
            _mockBalanceService.Object,
            _mockWalletService.Object);
    }

    [Fact]
    public async Task ImportSecureDataPackageAsync_ValidPackage_ReturnsSuccess()
    {
        // Arrange
        var packagePath = "test-package.json";
        var testAddress = "TTestAddress123456789";
        
        var blockchainData = new BlockchainDataCollection
        {
            Transactions = new List<BlockchainTransaction>
            {
                new BlockchainTransaction
                {
                    TxId = "test-tx-id",
                    BlockTimeStamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    Result = "SUCCESS"
                }
            },
            Accounts = new List<BlockchainAccount>
            {
                new BlockchainAccount
                {
                    Address = testAddress,
                    Balance = 100.5m
                }
            }
        };

        var securePackage = SecureDataPackage.Create(
            DataPackageType.Mixed,
            JsonSerializer.Serialize(blockchainData),
            new DataSourceInfo
            {
                Provider = "TronGrid",
                Addresses = new List<string> { testAddress }
            });

        var packageJson = JsonSerializer.Serialize(securePackage);

        _mockFileService.Setup(x => x.FileExistsAsync(packagePath))
            .ReturnsAsync(true);
        _mockFileService.Setup(x => x.LoadTextFileAsync(packagePath))
            .ReturnsAsync(packageJson);

        _mockSecurityValidationService.Setup(x => x.ValidateSecureDataPackageAsync(It.IsAny<SecureDataPackage>()))
            .ReturnsAsync(new SecurityValidationResult { IsSecure = true });

        _mockTransactionImportService.Setup(x => x.AddManualTransactionAsync(It.IsAny<TronTransaction>()))
            .Returns(Task.CompletedTask);

        _mockBalanceService.Setup(x => x.UpdateTrxBalanceAsync(testAddress, 100.5m, true))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _service.ImportSecureDataPackageAsync(packagePath);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(1, result.ImportedTransactions);
        Assert.Equal(1, result.ImportedAccounts);
        
        _mockTransactionImportService.Verify(x => x.AddManualTransactionAsync(It.IsAny<TronTransaction>()), Times.Once);
        _mockBalanceService.Verify(x => x.UpdateTrxBalanceAsync(testAddress, 100.5m, true), Times.Once);
    }

    [Fact]
    public async Task ImportSecureDataPackageAsync_SecurityValidationFails_ReturnsFailure()
    {
        // Arrange
        var packagePath = "test-package.json";
        var securePackage = SecureDataPackage.Create(
            DataPackageType.TransactionHistory,
            "[]",
            new DataSourceInfo { Provider = "TronGrid" });

        var packageJson = JsonSerializer.Serialize(securePackage);

        _mockFileService.Setup(x => x.FileExistsAsync(packagePath))
            .ReturnsAsync(true);
        _mockFileService.Setup(x => x.LoadTextFileAsync(packagePath))
            .ReturnsAsync(packageJson);

        _mockSecurityValidationService.Setup(x => x.ValidateSecureDataPackageAsync(It.IsAny<SecureDataPackage>()))
            .ReturnsAsync(new SecurityValidationResult 
            { 
                IsSecure = false,
                RiskLevel = SecurityRiskLevel.High,
                SecurityIssues = new List<SecurityIssue>
                {
                    new SecurityIssue
                    {
                        IssueType = "Test Issue",
                        Description = "Test security issue",
                        Severity = SecurityRiskLevel.High
                    }
                }
            });

        // Act
        var result = await _service.ImportSecureDataPackageAsync(packagePath);

        // Assert
        Assert.False(result.Success);
        Assert.Equal("Security validation failed", result.Message);
        Assert.Contains("Test security issue", result.Errors);
        
        _mockTransactionImportService.Verify(x => x.AddManualTransactionAsync(It.IsAny<TronTransaction>()), Times.Never);
    }

    [Fact]
    public async Task ImportSecureDataPackageAsync_FileNotFound_ReturnsFailure()
    {
        // Arrange
        var packagePath = "nonexistent-package.json";

        _mockFileService.Setup(x => x.FileExistsAsync(packagePath))
            .ReturnsAsync(false);

        // Act
        var result = await _service.ImportSecureDataPackageAsync(packagePath);

        // Assert
        Assert.False(result.Success);
        Assert.Equal("Package file not found", result.Message);
    }

    [Fact]
    public async Task ExportWalletAddressesAsync_ValidAddresses_ReturnsSuccess()
    {
        // Arrange
        var addresses = new[] { "TTestAddress1", "TTestAddress2" };
        var exportPath = "export.json";

        var mockWallet = new Mock<IWallet>();
        mockWallet.Setup(x => x.Address).Returns("TTestAddress1");
        mockWallet.Setup(x => x.Name).Returns("Test Wallet");
        mockWallet.Setup(x => x.IsHdWallet).Returns(false);

        _mockWalletService.Setup(x => x.GetCurrentWallet())
            .Returns(mockWallet.Object);

        _mockFileService.Setup(x => x.SaveTextFileAsync(exportPath, It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _service.ExportWalletAddressesAsync(addresses, exportPath);

        // Assert
        Assert.True(result.Success);
        Assert.Equal("Wallet addresses exported successfully", result.Message);
        Assert.Equal(exportPath, result.ExportPath);
        Assert.Equal(2, result.ExportedAddresses);

        _mockFileService.Verify(x => x.SaveTextFileAsync(exportPath, It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task ValidateDataPackageAsync_ValidPackage_ReturnsValid()
    {
        // Arrange
        var securePackage = SecureDataPackage.Create(
            DataPackageType.TransactionHistory,
            "[]",
            new DataSourceInfo 
            { 
                Provider = "TronGrid",
                Addresses = new List<string> { "TTestAddress" }
            });

        _mockSecurityService.Setup(x => x.CheckSecurityEnvironmentAsync())
            .ReturnsAsync(new SecurityEnvironmentResult { IsSecure = true });

        _mockSecurityValidationService.Setup(x => x.ValidateSecurityEnvironmentAsync())
            .ReturnsAsync(new EnvironmentSecurityStatus { IsSecure = true });

        // Act
        var result = await _service.ValidateDataPackageAsync(securePackage);

        // Assert
        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public async Task ValidateDataPackageAsync_IntegrityFailure_ReturnsInvalid()
    {
        // Arrange
        var securePackage = new SecureDataPackage
        {
            Version = "1.0",
            DataType = DataPackageType.TransactionHistory,
            Payload = "[]",
            Checksum = "invalid-checksum", // This will cause integrity validation to fail
            SourceInfo = new DataSourceInfo 
            { 
                Provider = "TronGrid",
                Addresses = new List<string> { "TTestAddress" }
            }
        };

        _mockSecurityService.Setup(x => x.CheckSecurityEnvironmentAsync())
            .ReturnsAsync(new SecurityEnvironmentResult { IsSecure = true });

        _mockSecurityValidationService.Setup(x => x.ValidateSecurityEnvironmentAsync())
            .ReturnsAsync(new EnvironmentSecurityStatus { IsSecure = true });

        // Act
        var result = await _service.ValidateDataPackageAsync(securePackage);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains("Package integrity validation failed", result.Errors);
    }

    [Fact]
    public async Task ImportTransactionHistoryAsync_ValidTransactions_ReturnsSuccess()
    {
        // Arrange
        var walletAddress = "TTestAddress";
        var transactions = new List<BlockchainTransaction>
        {
            new BlockchainTransaction
            {
                TxId = "tx1",
                BlockTimeStamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Result = "SUCCESS",
                Contract = new List<ContractInfo>
                {
                    new ContractInfo
                    {
                        Type = "TransferContract",
                        Parameter = new ContractParameter
                        {
                            Value = new ContractValue
                            {
                                OwnerAddress = "TFromAddress",
                                ToAddress = walletAddress,
                                Amount = 1000000 // 1 TRX in SUN
                            }
                        }
                    }
                }
            }
        };

        var securePackage = SecureDataPackage.Create(
            DataPackageType.TransactionHistory,
            JsonSerializer.Serialize(transactions),
            new DataSourceInfo { Provider = "TronGrid" });

        _mockTransactionImportService.Setup(x => x.GetTransactionHistoryAsync())
            .ReturnsAsync(new List<TronTransaction>());

        _mockTransactionImportService.Setup(x => x.AddManualTransactionAsync(It.IsAny<TronTransaction>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _service.ImportTransactionHistoryAsync(securePackage, walletAddress);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(1, result.ImportedTransactions);
        Assert.Equal(0, result.SkippedTransactions);
        Assert.Equal(0, result.DuplicateTransactions);

        _mockTransactionImportService.Verify(x => x.AddManualTransactionAsync(It.IsAny<TronTransaction>()), Times.Once);
    }

    [Fact]
    public async Task ImportAccountBalanceAsync_ValidAccount_ReturnsSuccess()
    {
        // Arrange
        var walletAddress = "TTestAddress";
        var accounts = new List<BlockchainAccount>
        {
            new BlockchainAccount
            {
                Address = walletAddress,
                Balance = 50.25m,
                Trc20Balances = new Dictionary<string, TokenBalance>
                {
                    ["USDT"] = new TokenBalance
                    {
                        Symbol = "USDT",
                        Balance = "1000000000", // 1000 USDT with 6 decimals
                        Decimals = 6
                    }
                }
            }
        };

        var securePackage = SecureDataPackage.Create(
            DataPackageType.AccountBalance,
            JsonSerializer.Serialize(accounts),
            new DataSourceInfo { Provider = "TronGrid" });

        _mockBalanceService.Setup(x => x.UpdateTrxBalanceAsync(walletAddress, 50.25m, true))
            .Returns(Task.CompletedTask);

        _mockBalanceService.Setup(x => x.UpdateUsdtBalanceAsync(walletAddress, 1000m, true))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _service.ImportAccountBalanceAsync(securePackage, walletAddress);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(50.25m, result.TrxBalance);
        Assert.Equal(1000m, result.UsdtBalance);

        _mockBalanceService.Verify(x => x.UpdateTrxBalanceAsync(walletAddress, 50.25m, true), Times.Once);
        _mockBalanceService.Verify(x => x.UpdateUsdtBalanceAsync(walletAddress, 1000m, true), Times.Once);
    }
}
