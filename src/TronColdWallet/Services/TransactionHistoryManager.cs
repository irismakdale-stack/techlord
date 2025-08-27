using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using TronColdWallet.Core.Models;
using TronColdWallet.Core.Services;
using TronColdWallet.Extensions;

namespace TronColdWallet.Services;

/// <summary>
/// Comprehensive transaction history management service.
/// Provides advanced features for organizing, analyzing, and maintaining transaction data.
/// </summary>
public class TransactionHistoryManager : ITransactionHistoryManager
{
    private readonly ILogger<TransactionHistoryManager> _logger;
    private readonly ITransactionImportService _transactionImportService;
    private readonly IBalanceService _balanceService;
    private readonly IFileService _fileService;

    public TransactionHistoryManager(
        ILogger<TransactionHistoryManager> logger,
        ITransactionImportService transactionImportService,
        IBalanceService balanceService,
        IFileService fileService)
    {
        _logger = logger;
        _transactionImportService = transactionImportService;
        _balanceService = balanceService;
        _fileService = fileService;
    }

    public async Task<TransactionHistoryResult> GetTransactionHistoryAsync(string walletAddress, TransactionQueryOptions? options = null)
    {
        try
        {
            _logger.LogInformation("Getting transaction history for wallet {Address}", walletAddress);

            options ??= new TransactionQueryOptions();
            
            // Get all transactions
            var allTransactions = await _transactionImportService.GetTransactionHistoryAsync();
            
            // Filter by wallet address
            var walletTransactions = allTransactions.Where(t =>
                string.Equals(t.FromAddress, walletAddress, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(t.ToAddress, walletAddress, StringComparison.OrdinalIgnoreCase))
                .ToList();

            // Apply filters
            var filteredTransactions = ApplyFilters(walletTransactions, options);

            // Apply sorting
            var sortedTransactions = ApplySorting(filteredTransactions, options);

            // Apply pagination
            var paginatedTransactions = ApplyPagination(sortedTransactions, options);

            // Generate summary
            var summary = GenerateTransactionSummary(filteredTransactions, walletAddress);

            var result = new TransactionHistoryResult
            {
                Transactions = paginatedTransactions,
                TotalCount = walletTransactions.Count,
                FilteredCount = filteredTransactions.Count,
                HasMore = options.Limit.HasValue && filteredTransactions.Count > (options.Offset ?? 0) + options.Limit.Value,
                Summary = summary
            };

            result.Metadata["query_time"] = DateTime.UtcNow;
            result.Metadata["filters_applied"] = GetAppliedFilters(options);

            _logger.LogInformation("Retrieved {Count} transactions for wallet {Address}", result.Transactions.Count, walletAddress);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get transaction history for wallet {Address}", walletAddress);
            throw;
        }
    }

    public async Task<TransactionAnalysisResult> AnalyzeTransactionPatternsAsync(string walletAddress, TransactionAnalysisOptions? analysisOptions = null)
    {
        try
        {
            _logger.LogInformation("Analyzing transaction patterns for wallet {Address}", walletAddress);

            analysisOptions ??= new TransactionAnalysisOptions();
            
            var historyResult = await GetTransactionHistoryAsync(walletAddress, new TransactionQueryOptions
            {
                StartDate = analysisOptions.StartDate,
                EndDate = analysisOptions.EndDate
            });

            var transactions = historyResult.Transactions;
            var result = new TransactionAnalysisResult();

            if (analysisOptions.AnalyzePatterns)
            {
                result.DetectedPatterns = DetectTransactionPatterns(transactions);
            }

            if (analysisOptions.AnalyzeFrequency)
            {
                result.FrequencyAnalysis = AnalyzeTransactionFrequency(transactions);
            }

            if (analysisOptions.AnalyzeAmounts)
            {
                result.AmountAnalysis = AnalyzeTransactionAmounts(transactions);
            }

            if (analysisOptions.AnalyzeCounterparties)
            {
                result.CounterpartyAnalysis = AnalyzeCounterparties(transactions, walletAddress);
            }

            if (analysisOptions.AnalyzeTiming)
            {
                result.TimingAnalysis = AnalyzeTransactionTiming(transactions);
            }

            // Generate insights and recommendations
            result.Insights = GenerateInsights(result);
            result.Recommendations = GenerateRecommendations(result);

            _logger.LogInformation("Transaction pattern analysis completed for wallet {Address}", walletAddress);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to analyze transaction patterns for wallet {Address}", walletAddress);
            throw;
        }
    }

    public async Task<TransactionCategorizationResult> CategorizeTransactionsAsync(string walletAddress, List<CategorizationRule>? categorizationRules = null)
    {
        try
        {
            _logger.LogInformation("Categorizing transactions for wallet {Address}", walletAddress);

            categorizationRules ??= GetDefaultCategorizationRules();
            
            var historyResult = await GetTransactionHistoryAsync(walletAddress);
            var transactions = historyResult.Transactions;

            var result = new TransactionCategorizationResult { Success = true };
            var categoryCounts = new Dictionary<string, int>();
            var appliedRules = new HashSet<string>();

            foreach (var transaction in transactions)
            {
                var category = CategorizeTransaction(transaction, categorizationRules, appliedRules);
                
                if (!string.IsNullOrEmpty(category))
                {
                    // Store category in transaction memo or custom field
                    if (string.IsNullOrEmpty(transaction.Memo))
                    {
                        transaction.Memo = $"Category: {category}";
                    }
                    else if (!transaction.Memo.Contains("Category:"))
                    {
                        transaction.Memo += $" | Category: {category}";
                    }

                    result.CategorizedTransactions++;
                    categoryCounts[category] = categoryCounts.GetValueOrDefault(category, 0) + 1;
                }
                else
                {
                    result.UncategorizedTransactions++;
                }
            }

            result.CategoryCounts = categoryCounts;
            result.AppliedRules = appliedRules.ToList();
            result.Message = $"Categorized {result.CategorizedTransactions} transactions using {appliedRules.Count} rules";

            _logger.LogInformation("Transaction categorization completed: {Message}", result.Message);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to categorize transactions for wallet {Address}", walletAddress);
            return new TransactionCategorizationResult
            {
                Success = false,
                Message = $"Categorization failed: {ex.Message}"
            };
        }
    }

    public async Task<TransactionReport> GenerateTransactionReportAsync(string walletAddress, TransactionReportOptions? reportOptions = null)
    {
        try
        {
            _logger.LogInformation("Generating transaction report for wallet {Address}", walletAddress);

            reportOptions ??= new TransactionReportOptions();
            
            var historyResult = await GetTransactionHistoryAsync(walletAddress, new TransactionQueryOptions
            {
                StartDate = reportOptions.StartDate,
                EndDate = reportOptions.EndDate
            });

            var report = new TransactionReport
            {
                ReportType = reportOptions.ReportType,
                WalletAddress = walletAddress,
                ReportPeriod = new DateRange
                {
                    StartDate = reportOptions.StartDate ?? DateTime.MinValue,
                    EndDate = reportOptions.EndDate ?? DateTime.MaxValue
                },
                Summary = historyResult.Summary,
                Transactions = historyResult.Transactions
            };

            if (reportOptions.IncludeAnalysis)
            {
                report.Analysis = await AnalyzeTransactionPatternsAsync(walletAddress, new TransactionAnalysisOptions
                {
                    StartDate = reportOptions.StartDate,
                    EndDate = reportOptions.EndDate
                });
            }

            // Generate report file
            var outputPath = await GenerateReportFile(report, reportOptions);
            report.FilePath = outputPath;

            _logger.LogInformation("Transaction report generated: {FilePath}", outputPath);
            return report;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate transaction report for wallet {Address}", walletAddress);
            throw;
        }
    }

    public async Task<TransactionConsistencyResult> CheckAndResolveInconsistenciesAsync(string walletAddress)
    {
        try
        {
            _logger.LogInformation("Checking transaction consistency for wallet {Address}", walletAddress);

            var result = new TransactionConsistencyResult { IsConsistent = true };
            var transactions = await _transactionImportService.GetTransactionHistoryAsync();
            var walletTransactions = transactions.Where(t =>
                string.Equals(t.FromAddress, walletAddress, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(t.ToAddress, walletAddress, StringComparison.OrdinalIgnoreCase))
                .ToList();

            result.TotalTransactionsChecked = walletTransactions.Count;

            // Check for duplicate transactions
            var duplicates = walletTransactions.GroupBy(t => t.TxId)
                .Where(g => g.Count() > 1)
                .ToList();

            foreach (var duplicateGroup in duplicates)
            {
                var issue = new ConsistencyIssue
                {
                    IssueType = "Duplicate Transaction",
                    Description = $"Transaction {duplicateGroup.Key} appears {duplicateGroup.Count()} times",
                    Severity = ConsistencyIssueSeverity.Medium,
                    AffectedTransactions = new List<string> { duplicateGroup.Key }
                };

                result.Issues.Add(issue);
                result.IsConsistent = false;

                // Auto-resolve by merging duplicates
                try
                {
                    var mergeResult = await _transactionImportService.MergeDuplicateTransactionsAsync(walletAddress);
                    if (mergeResult.Success)
                    {
                        issue.IsResolved = true;
                        issue.Resolution = "Automatically merged duplicate transactions";
                        result.ResolvedIssues.Add(issue);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to auto-resolve duplicate transaction {TxId}", duplicateGroup.Key);
                }
            }

            // Check balance consistency
            var validationResult = await _transactionImportService.ValidateImportedDataAsync(walletAddress);
            if (!validationResult.IsValid)
            {
                foreach (var error in validationResult.Errors)
                {
                    result.Issues.Add(new ConsistencyIssue
                    {
                        IssueType = "Balance Inconsistency",
                        Description = error,
                        Severity = ConsistencyIssueSeverity.High
                    });
                    result.IsConsistent = false;
                }
            }

            // Generate recommendations
            result.Recommendations = GenerateConsistencyRecommendations(result);

            _logger.LogInformation("Consistency check completed. Issues found: {IssueCount}, Resolved: {ResolvedCount}",
                result.Issues.Count, result.ResolvedIssues.Count);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to check transaction consistency for wallet {Address}", walletAddress);
            throw;
        }
    }

    // Placeholder implementations for remaining interface methods
    public Task<TransactionArchiveResult> ArchiveOldTransactionsAsync(string walletAddress, TransactionArchiveOptions? archiveOptions = null)
    {
        throw new NotImplementedException("Archive functionality will be implemented in future version");
    }

    public Task<TransactionSearchResult> SearchTransactionsAsync(string walletAddress, TransactionSearchCriteria searchCriteria)
    {
        throw new NotImplementedException("Search functionality will be implemented in future version");
    }

    public Task<TransactionExportResult> ExportTransactionHistoryAsync(string walletAddress, TransactionExportOptions exportOptions)
    {
        throw new NotImplementedException("Export functionality will be implemented in future version");
    }

    public Task<TransactionStatistics> GetTransactionStatisticsAsync(string walletAddress, DateRange? timeRange = null)
    {
        throw new NotImplementedException("Statistics functionality will be implemented in future version");
    }

    public Task<TransactionValidationResult> ValidateTransactionHistoryAsync(string walletAddress)
    {
        throw new NotImplementedException("Validation functionality will be implemented in future version");
    }

    // Helper methods for analysis and processing
    private List<TronTransaction> ApplyFilters(List<TronTransaction> transactions, TransactionQueryOptions options)
    {
        var filtered = transactions.AsEnumerable();

        if (options.StartDate.HasValue)
        {
            var startTimestamp = ((DateTimeOffset)options.StartDate.Value).ToUnixTimeMilliseconds();
            filtered = filtered.Where(t => t.Timestamp >= startTimestamp);
        }

        if (options.EndDate.HasValue)
        {
            var endTimestamp = ((DateTimeOffset)options.EndDate.Value).ToUnixTimeMilliseconds();
            filtered = filtered.Where(t => t.Timestamp <= endTimestamp);
        }

        return filtered.ToList();
    }

    private List<TronTransaction> ApplySorting(List<TronTransaction> transactions, TransactionQueryOptions options)
    {
        return options.SortBy switch
        {
            TransactionSortBy.Timestamp => options.SortDirection == SortDirection.Ascending
                ? transactions.OrderBy(t => t.Timestamp).ToList()
                : transactions.OrderByDescending(t => t.Timestamp).ToList(),
            TransactionSortBy.Amount => options.SortDirection == SortDirection.Ascending
                ? transactions.OrderBy(t => t.GetAmountInDisplayUnits()).ToList()
                : transactions.OrderByDescending(t => t.GetAmountInDisplayUnits()).ToList(),
            _ => transactions.OrderByDescending(t => t.Timestamp).ToList()
        };
    }

    private List<TronTransaction> ApplyPagination(List<TronTransaction> transactions, TransactionQueryOptions options)
    {
        if (options.Offset.HasValue)
        {
            transactions = transactions.Skip(options.Offset.Value).ToList();
        }

        if (options.Limit.HasValue)
        {
            transactions = transactions.Take(options.Limit.Value).ToList();
        }

        return transactions;
    }

    private TransactionSummary GenerateTransactionSummary(List<TronTransaction> transactions, string walletAddress)
    {
        var summary = new TransactionSummary();

        foreach (var transaction in transactions)
        {
            var amount = transaction.GetAmountInDisplayUnits();
            var isIncoming = string.Equals(transaction.ToAddress, walletAddress, StringComparison.OrdinalIgnoreCase);

            if (isIncoming)
            {
                summary.TotalIncoming += amount;
                summary.IncomingCount++;
            }
            else
            {
                summary.TotalOutgoing += amount;
                summary.OutgoingCount++;
            }

            summary.TotalFees += transaction.GetFeeInDisplayUnits();
        }

        summary.NetAmount = summary.TotalIncoming - summary.TotalOutgoing;
        return summary;
    }

    private List<TransactionPattern> DetectTransactionPatterns(List<TronTransaction> transactions)
    {
        var patterns = new List<TransactionPattern>();

        // Detect recurring amounts
        var amountGroups = transactions.GroupBy(t => t.GetAmountInDisplayUnits())
            .Where(g => g.Count() >= 3)
            .OrderByDescending(g => g.Count());

        foreach (var group in amountGroups.Take(5))
        {
            patterns.Add(new TransactionPattern
            {
                PatternType = "Recurring Amount",
                Description = $"Amount {group.Key} appears {group.Count()} times",
                Frequency = group.Count(),
                Confidence = Math.Min(group.Count() / 10.0m, 1.0m),
                RelatedTransactions = group.Select(t => t.TxId).ToList()
            });
        }

        return patterns;
    }

    private FrequencyAnalysis AnalyzeTransactionFrequency(List<TronTransaction> transactions)
    {
        var analysis = new FrequencyAnalysis();

        if (!transactions.Any()) return analysis;

        var dates = transactions.Select(t => DateTimeOffset.FromUnixTimeMilliseconds(t.Timestamp).DateTime).ToList();
        var timeSpan = dates.Max() - dates.Min();

        if (timeSpan.TotalDays > 0)
        {
            analysis.AverageTransactionsPerDay = (decimal)(transactions.Count / timeSpan.TotalDays);
            analysis.AverageTransactionsPerWeek = analysis.AverageTransactionsPerDay * 7;
            analysis.AverageTransactionsPerMonth = analysis.AverageTransactionsPerDay * 30;
        }

        return analysis;
    }

    private AmountAnalysis AnalyzeTransactionAmounts(List<TronTransaction> transactions)
    {
        var analysis = new AmountAnalysis();
        if (!transactions.Any()) return analysis;

        var amounts = transactions.Select(t => t.GetAmountInDisplayUnits()).Where(a => a > 0).ToList();
        if (amounts.Any())
        {
            analysis.AverageAmount = amounts.Average();
            analysis.MinAmount = amounts.Min();
            analysis.MaxAmount = amounts.Max();
        }

        return analysis;
    }

    private CounterpartyAnalysis AnalyzeCounterparties(List<TronTransaction> transactions, string walletAddress)
    {
        var analysis = new CounterpartyAnalysis();
        var counterparties = new Dictionary<string, CounterpartyInfo>();

        foreach (var transaction in transactions)
        {
            var counterpartyAddress = string.Equals(transaction.FromAddress, walletAddress, StringComparison.OrdinalIgnoreCase)
                ? transaction.ToAddress
                : transaction.FromAddress;

            if (!counterparties.ContainsKey(counterpartyAddress))
            {
                counterparties[counterpartyAddress] = new CounterpartyInfo
                {
                    Address = counterpartyAddress,
                    FirstSeen = DateTimeOffset.FromUnixTimeMilliseconds(transaction.Timestamp).DateTime,
                    Type = CounterpartyType.Unknown
                };
            }

            var info = counterparties[counterpartyAddress];
            info.TransactionCount++;
            info.TotalAmount += transaction.GetAmountInDisplayUnits();
            info.LastSeen = DateTimeOffset.FromUnixTimeMilliseconds(transaction.Timestamp).DateTime;
        }

        analysis.UniqueCounterparties = counterparties.Count;
        analysis.TopCounterparties = counterparties.Values.OrderByDescending(c => c.TotalAmount).Take(10).ToList();
        analysis.FrequentCounterparties = counterparties.Values.OrderByDescending(c => c.TransactionCount).Take(10).ToList();

        return analysis;
    }

    private TimingAnalysis AnalyzeTransactionTiming(List<TronTransaction> transactions)
    {
        var analysis = new TimingAnalysis();
        if (transactions.Count < 2) return analysis;

        var sortedTransactions = transactions.OrderBy(t => t.Timestamp).ToList();
        var intervals = new List<TimeSpan>();

        for (int i = 1; i < sortedTransactions.Count; i++)
        {
            var interval = DateTimeOffset.FromUnixTimeMilliseconds(sortedTransactions[i].Timestamp) -
                          DateTimeOffset.FromUnixTimeMilliseconds(sortedTransactions[i - 1].Timestamp);
            intervals.Add(interval);
        }

        if (intervals.Any())
        {
            analysis.AverageTimeBetweenTransactions = TimeSpan.FromTicks((long)intervals.Average(i => i.Ticks));
        }

        return analysis;
    }

    private List<string> GenerateInsights(TransactionAnalysisResult analysis)
    {
        var insights = new List<string>();

        if (analysis.FrequencyAnalysis.AverageTransactionsPerDay > 5)
        {
            insights.Add("High transaction frequency detected");
        }

        if (analysis.DetectedPatterns.Any(p => p.PatternType == "Recurring Amount"))
        {
            insights.Add("Recurring payment patterns detected");
        }

        return insights;
    }

    private List<string> GenerateRecommendations(TransactionAnalysisResult analysis)
    {
        var recommendations = new List<string>
        {
            "Regularly backup transaction history",
            "Monitor for unusual transaction patterns",
            "Keep transaction records for tax purposes"
        };

        return recommendations;
    }

    private List<CategorizationRule> GetDefaultCategorizationRules()
    {
        return new List<CategorizationRule>
        {
            new CategorizationRule
            {
                RuleName = "USDT Transfers",
                Category = "Token Transfer",
                Conditions = new List<CategorizationCondition>
                {
                    new CategorizationCondition
                    {
                        Field = "TokenContract",
                        Operator = ConditionOperator.Equals,
                        Value = "TR7NHqjeKQxGTCi8q8ZY4pL8otSzgjLj6t"
                    }
                },
                Priority = 1
            }
        };
    }

    private string CategorizeTransaction(TronTransaction transaction, List<CategorizationRule> rules, HashSet<string> appliedRules)
    {
        foreach (var rule in rules.Where(r => r.IsActive).OrderBy(r => r.Priority))
        {
            if (EvaluateCategorizationRule(transaction, rule))
            {
                appliedRules.Add(rule.RuleName);
                return rule.Category;
            }
        }

        return string.Empty;
    }

    private bool EvaluateCategorizationRule(TronTransaction transaction, CategorizationRule rule)
    {
        return rule.Conditions.All(condition => EvaluateCondition(transaction, condition));
    }

    private bool EvaluateCondition(TronTransaction transaction, CategorizationCondition condition)
    {
        var fieldValue = GetTransactionFieldValue(transaction, condition.Field);
        var targetValue = condition.Value;

        if (!condition.IsCaseSensitive)
        {
            fieldValue = fieldValue?.ToLowerInvariant();
            targetValue = targetValue.ToLowerInvariant();
        }

        return condition.Operator switch
        {
            ConditionOperator.Equals => string.Equals(fieldValue, targetValue),
            ConditionOperator.Contains => fieldValue?.Contains(targetValue) == true,
            _ => false
        };
    }

    private string? GetTransactionFieldValue(TronTransaction transaction, string fieldName)
    {
        return fieldName.ToLowerInvariant() switch
        {
            "type" => transaction.Type.ToString(),
            "tokencontract" => transaction.TokenContract,
            "fromaddress" => transaction.FromAddress,
            "toaddress" => transaction.ToAddress,
            _ => null
        };
    }

    private async Task<string> GenerateReportFile(TransactionReport report, TransactionReportOptions options)
    {
        var dataDirectory = await _fileService.EnsureDataDirectoryAsync();
        var reportsDirectory = Path.Combine(dataDirectory, "reports");
        Directory.CreateDirectory(reportsDirectory);

        var fileName = $"transaction-report-{report.WalletAddress[..8]}-{DateTime.Now:yyyyMMdd-HHmmss}";
        var filePath = Path.Combine(reportsDirectory, $"{fileName}.json");

        var reportJson = JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(filePath, reportJson);

        return filePath;
    }

    private List<string> GenerateConsistencyRecommendations(TransactionConsistencyResult result)
    {
        var recommendations = new List<string>();

        if (result.Issues.Any(i => i.IssueType == "Duplicate Transaction"))
        {
            recommendations.Add("Run duplicate transaction cleanup regularly");
        }

        if (result.Issues.Count == 0)
        {
            recommendations.Add("Transaction history is consistent - no action required");
        }

        return recommendations;
    }

    private Dictionary<string, object> GetAppliedFilters(TransactionQueryOptions options)
    {
        var filters = new Dictionary<string, object>();

        if (options.StartDate.HasValue)
            filters["start_date"] = options.StartDate.Value;

        if (options.EndDate.HasValue)
            filters["end_date"] = options.EndDate.Value;

        if (options.TransactionType.HasValue)
            filters["transaction_type"] = options.TransactionType.Value.ToString();

        if (options.Status.HasValue)
            filters["status"] = options.Status.Value.ToString();

        if (options.Limit.HasValue)
            filters["limit"] = options.Limit.Value;

        if (options.Offset.HasValue)
            filters["offset"] = options.Offset.Value;

        return filters;
    }
}
