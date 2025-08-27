using Microsoft.Extensions.Logging;
using Moq;
using System.Numerics;
using TronColdWallet.Core.Models;
using TronColdWallet.Core.Services;
using TronColdWallet.Services;
using Xunit;

namespace TronColdWallet.Tests.Services;

public class TransactionHistoryManagerTests
{
    private readonly Mock<ILogger<TransactionHistoryManager>> _mockLogger;
    private readonly Mock<ITransactionImportService> _mockTransactionImportService;
    private readonly Mock<IBalanceService> _mockBalanceService;
    private readonly Mock<IFileService> _mockFileService;
    private readonly TransactionHistoryManager _manager;

    public TransactionHistoryManagerTests()
    {
        _mockLogger = new Mock<ILogger<TransactionHistoryManager>>();
        _mockTransactionImportService = new Mock<ITransactionImportService>();
        _mockBalanceService = new Mock<IBalanceService>();
        _mockFileService = new Mock<IFileService>();

        _manager = new TransactionHistoryManager(
            _mockLogger.Object,
            _mockTransactionImportService.Object,
            _mockBalanceService.Object,
            _mockFileService.Object);
    }

    [Fact]
    public async Task GetTransactionHistoryAsync_WithFilters_ReturnsFilteredResults()
    {
        // Arrange
        var walletAddress = "TTestWallet123456789";
        var baseTimestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        
        var transactions = new List<TronTransaction>
        {
            new TronTransaction
            {
                TxId = "tx1",
                FromAddress = walletAddress,
                ToAddress = "TDestination1",
                Amount = new BigInteger(1000000), // 1 TRX in SUN
                Timestamp = baseTimestamp,
                Type = TransactionType.TransferContract,
                Status = TransactionStatus.Confirmed
            },
            new TronTransaction
            {
                TxId = "tx2",
                FromAddress = "TSource1",
                ToAddress = walletAddress,
                Amount = new BigInteger(2000000), // 2 TRX in SUN
                Timestamp = baseTimestamp + 3600000, // 1 hour later
                Type = TransactionType.TriggerSmartContract,
                Status = TransactionStatus.Confirmed
            },
            new TronTransaction
            {
                TxId = "tx3",
                FromAddress = walletAddress,
                ToAddress = "TDestination2",
                Amount = new BigInteger(500000), // 0.5 TRX in SUN
                Timestamp = baseTimestamp + 7200000, // 2 hours later
                Type = TransactionType.TransferContract,
                Status = TransactionStatus.Failed
            }
        };

        _mockTransactionImportService.Setup(x => x.GetTransactionHistoryAsync())
            .ReturnsAsync(transactions);

        var options = new TransactionQueryOptions
        {
            TransactionType = TransactionType.TransferContract,
            Status = TransactionStatus.Confirmed,
            Limit = 10
        };

        // Act
        var result = await _manager.GetTransactionHistoryAsync(walletAddress, options);

        // Assert
        Assert.Single(result.Transactions); // Only tx1 matches both filters
        Assert.Equal("tx1", result.Transactions.First().TxId);
        Assert.Equal(3, result.TotalCount); // Total wallet transactions
        Assert.Equal(1, result.FilteredCount); // Filtered transactions
        
        // Verify summary calculations
        Assert.Equal(1, result.Summary.OutgoingCount);
        Assert.Equal(0, result.Summary.IncomingCount);
        Assert.Equal(1m, result.Summary.TotalOutgoing);
        Assert.Equal(-1m, result.Summary.NetAmount);
    }

    [Fact]
    public async Task GetTransactionHistoryAsync_WithDateRange_ReturnsFilteredByDate()
    {
        // Arrange
        var walletAddress = "TTestWallet123456789";
        var baseDate = DateTime.UtcNow.Date;
        var baseTimestamp = ((DateTimeOffset)baseDate).ToUnixTimeMilliseconds();
        
        var transactions = new List<TronTransaction>
        {
            new TronTransaction
            {
                TxId = "tx1",
                FromAddress = walletAddress,
                ToAddress = "TDestination1",
                Amount = new BigInteger(1000000),
                Timestamp = baseTimestamp,
                Type = TransactionType.TransferContract,
                Status = TransactionStatus.Confirmed
            },
            new TronTransaction
            {
                TxId = "tx2",
                FromAddress = walletAddress,
                ToAddress = "TDestination2",
                Amount = new BigInteger(2000000),
                Timestamp = baseTimestamp + 86400000, // 1 day later
                Type = TransactionType.TransferContract,
                Status = TransactionStatus.Confirmed
            }
        };

        _mockTransactionImportService.Setup(x => x.GetTransactionHistoryAsync())
            .ReturnsAsync(transactions);

        var options = new TransactionQueryOptions
        {
            StartDate = baseDate,
            EndDate = baseDate.AddHours(12) // Only first half of the day
        };

        // Act
        var result = await _manager.GetTransactionHistoryAsync(walletAddress, options);

        // Assert
        Assert.Single(result.Transactions); // Only tx1 is within the date range
        Assert.Equal("tx1", result.Transactions.First().TxId);
    }

    [Fact]
    public async Task AnalyzeTransactionPatternsAsync_DetectsRecurringAmounts()
    {
        // Arrange
        var walletAddress = "TTestWallet123456789";
        var baseTimestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        
        var transactions = new List<TronTransaction>
        {
            new TronTransaction
            {
                TxId = "tx1",
                FromAddress = walletAddress,
                ToAddress = "TDestination1",
                Amount = new BigInteger(1000000), // 1 TRX - recurring amount
                Timestamp = baseTimestamp,
                Type = TransactionType.TransferContract,
                Status = TransactionStatus.Confirmed
            },
            new TronTransaction
            {
                TxId = "tx2",
                FromAddress = walletAddress,
                ToAddress = "TDestination2",
                Amount = new BigInteger(1000000), // 1 TRX - recurring amount
                Timestamp = baseTimestamp + 3600000,
                Type = TransactionType.TransferContract,
                Status = TransactionStatus.Confirmed
            },
            new TronTransaction
            {
                TxId = "tx3",
                FromAddress = walletAddress,
                ToAddress = "TDestination3",
                Amount = new BigInteger(1000000), // 1 TRX - recurring amount
                Timestamp = baseTimestamp + 7200000,
                Type = TransactionType.TransferContract,
                Status = TransactionStatus.Confirmed
            }
        };

        _mockTransactionImportService.Setup(x => x.GetTransactionHistoryAsync())
            .ReturnsAsync(transactions);

        var analysisOptions = new TransactionAnalysisOptions
        {
            AnalyzePatterns = true,
            AnalyzeFrequency = true,
            AnalyzeAmounts = true
        };

        // Act
        var result = await _manager.AnalyzeTransactionPatternsAsync(walletAddress, analysisOptions);

        // Assert
        Assert.NotEmpty(result.DetectedPatterns);
        Assert.Contains(result.DetectedPatterns, p => p.PatternType == "Recurring Amount");
        
        var recurringPattern = result.DetectedPatterns.First(p => p.PatternType == "Recurring Amount");
        Assert.Equal(3, recurringPattern.Frequency);
        Assert.Contains("1", recurringPattern.Description); // Should mention the amount
        
        // Verify frequency analysis
        Assert.True(result.FrequencyAnalysis.AverageTransactionsPerDay > 0);
        
        // Verify amount analysis
        Assert.Equal(1m, result.AmountAnalysis.AverageAmount);
        Assert.Equal(1m, result.AmountAnalysis.MinAmount);
        Assert.Equal(1m, result.AmountAnalysis.MaxAmount);
    }

    [Fact]
    public async Task CategorizeTransactionsAsync_AppliesRulesCorrectly()
    {
        // Arrange
        var walletAddress = "TTestWallet123456789";
        var usdtContractAddress = "TR7NHqjeKQxGTCi8q8ZY4pL8otSzgjLj6t";
        
        var transactions = new List<TronTransaction>
        {
            new TronTransaction
            {
                TxId = "tx1",
                FromAddress = walletAddress,
                ToAddress = "TDestination1",
                Amount = new BigInteger(1000000),
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Type = TransactionType.TransferContract,
                Status = TransactionStatus.Confirmed,
                Memo = ""
            },
            new TronTransaction
            {
                TxId = "tx2",
                FromAddress = walletAddress,
                ToAddress = "TDestination2",
                Amount = new BigInteger(1000000000),
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Type = TransactionType.TriggerSmartContract,
                Status = TransactionStatus.Confirmed,
                TokenContract = usdtContractAddress,
                Memo = ""
            }
        };

        _mockTransactionImportService.Setup(x => x.GetTransactionHistoryAsync())
            .ReturnsAsync(transactions);

        // Act
        var result = await _manager.CategorizeTransactionsAsync(walletAddress);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(2, result.CategorizedTransactions);
        Assert.Equal(0, result.UncategorizedTransactions);
        
        // Verify categories were applied
        Assert.True(result.CategoryCounts.ContainsKey("Native Transfer"));
        Assert.True(result.CategoryCounts.ContainsKey("Token Transfer"));
        Assert.Equal(1, result.CategoryCounts["Native Transfer"]);
        Assert.Equal(1, result.CategoryCounts["Token Transfer"]);
    }

    [Fact]
    public async Task GenerateTransactionReportAsync_CreatesComprehensiveReport()
    {
        // Arrange
        var walletAddress = "TTestWallet123456789";
        var transactions = new List<TronTransaction>
        {
            new TronTransaction
            {
                TxId = "tx1",
                FromAddress = walletAddress,
                ToAddress = "TDestination1",
                Amount = new BigInteger(1000000),
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Type = TransactionType.TransferContract,
                Status = TransactionStatus.Confirmed
            }
        };

        _mockTransactionImportService.Setup(x => x.GetTransactionHistoryAsync())
            .ReturnsAsync(transactions);

        _mockFileService.Setup(x => x.EnsureDataDirectoryAsync())
            .ReturnsAsync("test-data-dir");

        var reportOptions = new TransactionReportOptions
        {
            ReportType = TransactionReportType.Summary,
            IncludeAnalysis = true
        };

        // Act
        var result = await _manager.GenerateTransactionReportAsync(walletAddress, reportOptions);

        // Assert
        Assert.Equal(TransactionReportType.Summary, result.ReportType);
        Assert.Equal(walletAddress, result.WalletAddress);
        Assert.Single(result.Transactions);
        Assert.NotNull(result.Summary);
        Assert.NotNull(result.Analysis); // Should include analysis
        Assert.NotEmpty(result.FilePath);
        
        // Verify file was saved
        _mockFileService.Verify(x => x.EnsureDataDirectoryAsync(), Times.Once);
    }

    [Fact]
    public async Task CheckAndResolveInconsistenciesAsync_DetectsAndResolvesDuplicates()
    {
        // Arrange
        var walletAddress = "TTestWallet123456789";
        var duplicateTransactions = new List<TronTransaction>
        {
            new TronTransaction
            {
                TxId = "duplicate-tx",
                FromAddress = walletAddress,
                ToAddress = "TDestination1",
                Amount = new BigInteger(1000000),
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Type = TransactionType.TransferContract,
                Status = TransactionStatus.Confirmed
            },
            new TronTransaction
            {
                TxId = "duplicate-tx", // Same TxId - duplicate
                FromAddress = walletAddress,
                ToAddress = "TDestination1",
                Amount = new BigInteger(1000000),
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Type = TransactionType.TransferContract,
                Status = TransactionStatus.Confirmed
            }
        };

        _mockTransactionImportService.Setup(x => x.GetTransactionHistoryAsync())
            .ReturnsAsync(duplicateTransactions);

        _mockTransactionImportService.Setup(x => x.ValidateImportedDataAsync(walletAddress))
            .ReturnsAsync(new DataValidationResult { IsValid = true });

        _mockTransactionImportService.Setup(x => x.MergeDuplicateTransactionsAsync(walletAddress))
            .ReturnsAsync(new TransactionMergeResult 
            { 
                Success = true, 
                MergedTransactions = 1,
                RemovedDuplicates = 1,
                Message = "Merged 1 duplicate transaction"
            });

        // Act
        var result = await _manager.CheckAndResolveInconsistenciesAsync(walletAddress);

        // Assert
        Assert.False(result.IsConsistent); // Should detect inconsistency initially
        Assert.Contains(result.Issues, i => i.IssueType == "Duplicate Transaction");
        Assert.Single(result.ResolvedIssues); // Should resolve the duplicate
        Assert.Equal(2, result.TotalTransactionsChecked);
        
        // Verify merge was attempted
        _mockTransactionImportService.Verify(x => x.MergeDuplicateTransactionsAsync(walletAddress), Times.Once);
    }

    [Fact]
    public async Task CheckAndResolveInconsistenciesAsync_BalanceInconsistency_DetectsIssue()
    {
        // Arrange
        var walletAddress = "TTestWallet123456789";
        var transactions = new List<TronTransaction>
        {
            new TronTransaction
            {
                TxId = "tx1",
                FromAddress = walletAddress,
                ToAddress = "TDestination1",
                Amount = new BigInteger(1000000),
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Type = TransactionType.TransferContract,
                Status = TransactionStatus.Confirmed
            }
        };

        _mockTransactionImportService.Setup(x => x.GetTransactionHistoryAsync())
            .ReturnsAsync(transactions);

        _mockTransactionImportService.Setup(x => x.ValidateImportedDataAsync(walletAddress))
            .ReturnsAsync(new DataValidationResult 
            { 
                IsValid = false,
                Errors = new List<string> { "Balance discrepancy detected" }
            });

        // Act
        var result = await _manager.CheckAndResolveInconsistenciesAsync(walletAddress);

        // Assert
        Assert.False(result.IsConsistent);
        Assert.Contains(result.Issues, i => i.IssueType == "Balance Inconsistency");
        Assert.Contains(result.Issues, i => i.Description == "Balance discrepancy detected");
    }
}
