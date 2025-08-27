using TronColdWallet.Core.Models;

namespace TronColdWallet.Core.Services;

/// <summary>
/// Service interface for comprehensive transaction history management.
/// Provides advanced features for organizing, analyzing, and maintaining transaction data.
/// </summary>
public interface ITransactionHistoryManager
{
    /// <summary>
    /// Gets comprehensive transaction history with advanced filtering and sorting options.
    /// </summary>
    /// <param name="walletAddress">Wallet address to get history for</param>
    /// <param name="options">Query options for filtering and sorting</param>
    /// <returns>Filtered and sorted transaction history</returns>
    Task<TransactionHistoryResult> GetTransactionHistoryAsync(string walletAddress, TransactionQueryOptions? options = null);

    /// <summary>
    /// Analyzes transaction patterns and provides insights.
    /// </summary>
    /// <param name="walletAddress">Wallet address to analyze</param>
    /// <param name="analysisOptions">Analysis configuration options</param>
    /// <returns>Transaction analysis results</returns>
    Task<TransactionAnalysisResult> AnalyzeTransactionPatternsAsync(string walletAddress, TransactionAnalysisOptions? analysisOptions = null);

    /// <summary>
    /// Organizes transactions into categories based on patterns and metadata.
    /// </summary>
    /// <param name="walletAddress">Wallet address to categorize transactions for</param>
    /// <param name="categorizationRules">Rules for categorization</param>
    /// <returns>Categorization result</returns>
    Task<TransactionCategorizationResult> CategorizeTransactionsAsync(string walletAddress, List<CategorizationRule>? categorizationRules = null);

    /// <summary>
    /// Generates comprehensive reports for transaction history.
    /// </summary>
    /// <param name="walletAddress">Wallet address to generate report for</param>
    /// <param name="reportOptions">Report configuration options</param>
    /// <returns>Generated report</returns>
    Task<TransactionReport> GenerateTransactionReportAsync(string walletAddress, TransactionReportOptions? reportOptions = null);

    /// <summary>
    /// Detects and resolves inconsistencies in transaction history.
    /// </summary>
    /// <param name="walletAddress">Wallet address to check</param>
    /// <returns>Consistency check and resolution result</returns>
    Task<TransactionConsistencyResult> CheckAndResolveInconsistenciesAsync(string walletAddress);

    /// <summary>
    /// Archives old transactions to optimize performance while maintaining accessibility.
    /// </summary>
    /// <param name="walletAddress">Wallet address to archive transactions for</param>
    /// <param name="archiveOptions">Archive configuration options</param>
    /// <returns>Archive operation result</returns>
    Task<TransactionArchiveResult> ArchiveOldTransactionsAsync(string walletAddress, TransactionArchiveOptions? archiveOptions = null);

    /// <summary>
    /// Searches transactions using advanced search criteria.
    /// </summary>
    /// <param name="walletAddress">Wallet address to search in</param>
    /// <param name="searchCriteria">Search criteria</param>
    /// <returns>Search results</returns>
    Task<TransactionSearchResult> SearchTransactionsAsync(string walletAddress, TransactionSearchCriteria searchCriteria);

    /// <summary>
    /// Exports transaction history in various formats with customizable options.
    /// </summary>
    /// <param name="walletAddress">Wallet address to export</param>
    /// <param name="exportOptions">Export configuration options</param>
    /// <returns>Export result with file path</returns>
    Task<TransactionExportResult> ExportTransactionHistoryAsync(string walletAddress, TransactionExportOptions exportOptions);

    /// <summary>
    /// Gets transaction statistics and metrics.
    /// </summary>
    /// <param name="walletAddress">Wallet address to get statistics for</param>
    /// <param name="timeRange">Time range for statistics</param>
    /// <returns>Transaction statistics</returns>
    Task<TransactionStatistics> GetTransactionStatisticsAsync(string walletAddress, DateRange? timeRange = null);

    /// <summary>
    /// Validates transaction history integrity and completeness.
    /// </summary>
    /// <param name="walletAddress">Wallet address to validate</param>
    /// <returns>Validation result</returns>
    Task<TransactionValidationResult> ValidateTransactionHistoryAsync(string walletAddress);
}

/// <summary>
/// Options for querying transaction history.
/// </summary>
public class TransactionQueryOptions
{
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public TransactionType? TransactionType { get; set; }
    public TransactionStatus? Status { get; set; }
    public decimal? MinAmount { get; set; }
    public decimal? MaxAmount { get; set; }
    public string? ContractAddress { get; set; }
    public TransactionSortBy SortBy { get; set; } = TransactionSortBy.Timestamp;
    public SortDirection SortDirection { get; set; } = SortDirection.Descending;
    public int? Limit { get; set; }
    public int? Offset { get; set; }
    public bool IncludeArchived { get; set; } = false;
}

/// <summary>
/// Result of transaction history queries.
/// </summary>
public class TransactionHistoryResult
{
    public List<TronTransaction> Transactions { get; set; } = new();
    public int TotalCount { get; set; }
    public int FilteredCount { get; set; }
    public bool HasMore { get; set; }
    public TransactionSummary Summary { get; set; } = new();
    public Dictionary<string, object> Metadata { get; set; } = new();
}

/// <summary>
/// Summary information for transaction results.
/// </summary>
public class TransactionSummary
{
    public decimal TotalIncoming { get; set; }
    public decimal TotalOutgoing { get; set; }
    public decimal NetAmount { get; set; }
    public int IncomingCount { get; set; }
    public int OutgoingCount { get; set; }
    public decimal TotalFees { get; set; }
    public Dictionary<string, decimal> TokenSummary { get; set; } = new();
}

/// <summary>
/// Options for transaction analysis.
/// </summary>
public class TransactionAnalysisOptions
{
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool AnalyzePatterns { get; set; } = true;
    public bool AnalyzeFrequency { get; set; } = true;
    public bool AnalyzeAmounts { get; set; } = true;
    public bool AnalyzeCounterparties { get; set; } = true;
    public bool AnalyzeTiming { get; set; } = true;
    public List<string> FocusAddresses { get; set; } = new();
}

/// <summary>
/// Result of transaction pattern analysis.
/// </summary>
public class TransactionAnalysisResult
{
    public List<TransactionPattern> DetectedPatterns { get; set; } = new();
    public FrequencyAnalysis FrequencyAnalysis { get; set; } = new();
    public AmountAnalysis AmountAnalysis { get; set; } = new();
    public CounterpartyAnalysis CounterpartyAnalysis { get; set; } = new();
    public TimingAnalysis TimingAnalysis { get; set; } = new();
    public List<string> Insights { get; set; } = new();
    public List<string> Recommendations { get; set; } = new();
}

/// <summary>
/// Detected transaction pattern.
/// </summary>
public class TransactionPattern
{
    public string PatternType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Frequency { get; set; }
    public decimal Confidence { get; set; }
    public List<string> RelatedTransactions { get; set; } = new();
    public Dictionary<string, object> PatternData { get; set; } = new();
}

/// <summary>
/// Analysis of transaction frequency.
/// </summary>
public class FrequencyAnalysis
{
    public decimal AverageTransactionsPerDay { get; set; }
    public decimal AverageTransactionsPerWeek { get; set; }
    public decimal AverageTransactionsPerMonth { get; set; }
    public Dictionary<DayOfWeek, int> TransactionsByDayOfWeek { get; set; } = new();
    public Dictionary<int, int> TransactionsByHour { get; set; } = new();
    public List<FrequencyPeak> FrequencyPeaks { get; set; } = new();
}

/// <summary>
/// Analysis of transaction amounts.
/// </summary>
public class AmountAnalysis
{
    public decimal AverageAmount { get; set; }
    public decimal MedianAmount { get; set; }
    public decimal MinAmount { get; set; }
    public decimal MaxAmount { get; set; }
    public decimal StandardDeviation { get; set; }
    public List<AmountRange> AmountDistribution { get; set; } = new();
    public List<decimal> CommonAmounts { get; set; } = new();
}

/// <summary>
/// Analysis of transaction counterparties.
/// </summary>
public class CounterpartyAnalysis
{
    public int UniqueCounterparties { get; set; }
    public List<CounterpartyInfo> TopCounterparties { get; set; } = new();
    public List<CounterpartyInfo> NewCounterparties { get; set; } = new();
    public List<CounterpartyInfo> FrequentCounterparties { get; set; } = new();
}

/// <summary>
/// Analysis of transaction timing patterns.
/// </summary>
public class TimingAnalysis
{
    public TimeSpan AverageTimeBetweenTransactions { get; set; }
    public List<TimingPattern> TimingPatterns { get; set; } = new();
    public Dictionary<string, int> ActivityPeriods { get; set; } = new();
}

/// <summary>
/// Information about a transaction counterparty.
/// </summary>
public class CounterpartyInfo
{
    public string Address { get; set; } = string.Empty;
    public int TransactionCount { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime FirstSeen { get; set; }
    public DateTime LastSeen { get; set; }
    public string? Label { get; set; }
    public CounterpartyType Type { get; set; }
}

/// <summary>
/// Frequency peak information.
/// </summary>
public class FrequencyPeak
{
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public int TransactionCount { get; set; }
    public string Description { get; set; } = string.Empty;
}

/// <summary>
/// Amount range for distribution analysis.
/// </summary>
public class AmountRange
{
    public decimal MinAmount { get; set; }
    public decimal MaxAmount { get; set; }
    public int Count { get; set; }
    public decimal Percentage { get; set; }
}

/// <summary>
/// Timing pattern information.
/// </summary>
public class TimingPattern
{
    public string PatternType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TimeSpan Interval { get; set; }
    public int Occurrences { get; set; }
}

/// <summary>
/// Types of counterparties.
/// </summary>
public enum CounterpartyType
{
    Unknown,
    Exchange,
    Contract,
    PersonalWallet,
    BusinessWallet,
    Service
}

/// <summary>
/// Transaction sorting options.
/// </summary>
public enum TransactionSortBy
{
    Timestamp,
    Amount,
    Type,
    Status,
    FromAddress,
    ToAddress
}

/// <summary>
/// Sort direction options.
/// </summary>
public enum SortDirection
{
    Ascending,
    Descending
}

/// <summary>
/// Rule for categorizing transactions.
/// </summary>
public class CategorizationRule
{
    public string RuleName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public List<CategorizationCondition> Conditions { get; set; } = new();
    public int Priority { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Condition for transaction categorization.
/// </summary>
public class CategorizationCondition
{
    public string Field { get; set; } = string.Empty;
    public ConditionOperator Operator { get; set; }
    public string Value { get; set; } = string.Empty;
    public bool IsCaseSensitive { get; set; } = false;
}

/// <summary>
/// Operators for categorization conditions.
/// </summary>
public enum ConditionOperator
{
    Equals,
    NotEquals,
    Contains,
    NotContains,
    StartsWith,
    EndsWith,
    GreaterThan,
    LessThan,
    GreaterThanOrEqual,
    LessThanOrEqual,
    InRange,
    Regex
}

/// <summary>
/// Result of transaction categorization.
/// </summary>
public class TransactionCategorizationResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int CategorizedTransactions { get; set; }
    public int UncategorizedTransactions { get; set; }
    public Dictionary<string, int> CategoryCounts { get; set; } = new();
    public List<string> AppliedRules { get; set; } = new();
    public DateTime ProcessingTime { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Options for transaction reports.
/// </summary>
public class TransactionReportOptions
{
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public TransactionReportType ReportType { get; set; } = TransactionReportType.Summary;
    public TransactionReportFormat Format { get; set; } = TransactionReportFormat.Json;
    public bool IncludeCharts { get; set; } = false;
    public bool IncludeAnalysis { get; set; } = true;
    public bool GroupByCategory { get; set; } = false;
    public bool GroupByMonth { get; set; } = false;
    public List<string> IncludeFields { get; set; } = new();
}

/// <summary>
/// Types of transaction reports.
/// </summary>
public enum TransactionReportType
{
    Summary,
    Detailed,
    Analysis,
    Tax,
    Audit,
    Custom
}

/// <summary>
/// Formats for transaction reports.
/// </summary>
public enum TransactionReportFormat
{
    Json,
    Csv,
    Excel,
    Pdf,
    Html
}

/// <summary>
/// Generated transaction report.
/// </summary>
public class TransactionReport
{
    public string ReportId { get; set; } = Guid.NewGuid().ToString();
    public TransactionReportType ReportType { get; set; }
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public DateRange ReportPeriod { get; set; } = new();
    public string WalletAddress { get; set; } = string.Empty;
    public TransactionSummary Summary { get; set; } = new();
    public List<TronTransaction> Transactions { get; set; } = new();
    public TransactionAnalysisResult? Analysis { get; set; }
    public Dictionary<string, object> CustomData { get; set; } = new();
    public string FilePath { get; set; } = string.Empty;
}

/// <summary>
/// Result of transaction consistency checks.
/// </summary>
public class TransactionConsistencyResult
{
    public bool IsConsistent { get; set; }
    public List<ConsistencyIssue> Issues { get; set; } = new();
    public List<ConsistencyIssue> ResolvedIssues { get; set; } = new();
    public int TotalTransactionsChecked { get; set; }
    public DateTime CheckTime { get; set; } = DateTime.UtcNow;
    public List<string> Recommendations { get; set; } = new();
}

/// <summary>
/// Consistency issue information.
/// </summary>
public class ConsistencyIssue
{
    public string IssueType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ConsistencyIssueSeverity Severity { get; set; }
    public List<string> AffectedTransactions { get; set; } = new();
    public string? Resolution { get; set; }
    public bool IsResolved { get; set; }
}

/// <summary>
/// Severity levels for consistency issues.
/// </summary>
public enum ConsistencyIssueSeverity
{
    Low,
    Medium,
    High,
    Critical
}

/// <summary>
/// Options for transaction archiving.
/// </summary>
public class TransactionArchiveOptions
{
    public DateTime? ArchiveBeforeDate { get; set; }
    public int? KeepRecentCount { get; set; }
    public bool CreateBackup { get; set; } = true;
    public string? ArchiveLocation { get; set; }
}

/// <summary>
/// Result of transaction archive operations.
/// </summary>
public class TransactionArchiveResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int ArchivedTransactions { get; set; }
    public string? ArchivePath { get; set; }
    public DateTime ArchiveTime { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Criteria for transaction searches.
/// </summary>
public class TransactionSearchCriteria
{
    public string? SearchText { get; set; }
    public List<string> SearchFields { get; set; } = new();
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public decimal? MinAmount { get; set; }
    public decimal? MaxAmount { get; set; }
    public bool CaseSensitive { get; set; } = false;
    public bool UseRegex { get; set; } = false;
}

/// <summary>
/// Result of transaction search operations.
/// </summary>
public class TransactionSearchResult
{
    public List<TronTransaction> MatchingTransactions { get; set; } = new();
    public int TotalMatches { get; set; }
    public string SearchSummary { get; set; } = string.Empty;
    public TimeSpan SearchTime { get; set; }
}

/// <summary>
/// Options for transaction exports.
/// </summary>
public class TransactionExportOptions
{
    public TransactionExportFormat Format { get; set; } = TransactionExportFormat.Csv;
    public bool IncludeHeaders { get; set; } = true;
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public List<string> IncludeFields { get; set; } = new();
    public string? OutputPath { get; set; }
}

/// <summary>
/// Export formats for transactions.
/// </summary>
public enum TransactionExportFormat
{
    Csv,
    Json,
    Excel,
    Pdf
}

/// <summary>
/// Result of transaction export operations.
/// </summary>
public class TransactionExportResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public int ExportedTransactions { get; set; }
    public TransactionExportFormat Format { get; set; }
    public DateTime ExportTime { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Transaction statistics and metrics.
/// </summary>
public class TransactionStatistics
{
    public int TotalTransactions { get; set; }
    public int IncomingTransactions { get; set; }
    public int OutgoingTransactions { get; set; }
    public decimal TotalIncoming { get; set; }
    public decimal TotalOutgoing { get; set; }
    public decimal NetAmount { get; set; }
    public decimal TotalFees { get; set; }
    public decimal AverageTransactionAmount { get; set; }
    public decimal LargestTransaction { get; set; }
    public decimal SmallestTransaction { get; set; }
    public DateTime FirstTransactionDate { get; set; }
    public DateTime LastTransactionDate { get; set; }
    public Dictionary<string, int> TransactionsByType { get; set; } = new();
    public Dictionary<string, decimal> AmountsByType { get; set; } = new();
}

/// <summary>
/// Result of transaction validation operations.
/// </summary>
public class TransactionValidationResult
{
    public bool IsValid { get; set; }
    public List<string> ValidationErrors { get; set; } = new();
    public List<string> ValidationWarnings { get; set; } = new();
    public int ValidatedTransactions { get; set; }
    public DateTime ValidationTime { get; set; } = DateTime.UtcNow;
}
