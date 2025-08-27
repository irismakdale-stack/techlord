using TronColdWallet.Core.Models;

namespace TronColdWallet.Core.Services;

/// <summary>
/// Service interface for security validation of imported blockchain data.
/// Ensures that imported data doesn't compromise the cold wallet's security model.
/// </summary>
public interface ISecurityValidationService
{
    /// <summary>
    /// Validates that a secure data package meets security requirements.
    /// </summary>
    /// <param name="package">Secure data package to validate</param>
    /// <returns>Security validation result</returns>
    Task<SecurityValidationResult> ValidateSecureDataPackageAsync(SecureDataPackage package);

    /// <summary>
    /// Validates that blockchain data doesn't contain security risks.
    /// </summary>
    /// <param name="blockchainData">Blockchain data to validate</param>
    /// <returns>Security validation result</returns>
    Task<SecurityValidationResult> ValidateBlockchainDataAsync(BlockchainDataCollection blockchainData);

    /// <summary>
    /// Validates that transaction data is safe to import.
    /// </summary>
    /// <param name="transactions">Transactions to validate</param>
    /// <param name="walletAddress">Target wallet address</param>
    /// <returns>Security validation result</returns>
    Task<SecurityValidationResult> ValidateTransactionDataAsync(IEnumerable<BlockchainTransaction> transactions, string walletAddress);

    /// <summary>
    /// Validates the security environment before data import.
    /// </summary>
    /// <returns>Environment security status</returns>
    Task<EnvironmentSecurityStatus> ValidateSecurityEnvironmentAsync();

    /// <summary>
    /// Checks for potential security threats in imported data.
    /// </summary>
    /// <param name="data">Data to scan for threats</param>
    /// <returns>Threat analysis result</returns>
    Task<ThreatAnalysisResult> AnalyzePotentialThreatsAsync(object data);

    /// <summary>
    /// Validates that data sources are trusted and secure.
    /// </summary>
    /// <param name="sourceInfo">Data source information</param>
    /// <returns>Source validation result</returns>
    Task<SourceValidationResult> ValidateDataSourceAsync(DataSourceInfo sourceInfo);

    /// <summary>
    /// Sanitizes imported data to remove potential security risks.
    /// </summary>
    /// <param name="data">Data to sanitize</param>
    /// <returns>Sanitized data</returns>
    Task<DataSanitizationResult> SanitizeImportedDataAsync(object data);

    /// <summary>
    /// Validates that the air-gap security model is maintained.
    /// </summary>
    /// <returns>Air-gap validation result</returns>
    Task<AirGapValidationResult> ValidateAirGapIntegrityAsync();

    /// <summary>
    /// Checks for data integrity and authenticity.
    /// </summary>
    /// <param name="data">Data to verify</param>
    /// <param name="expectedChecksum">Expected data checksum</param>
    /// <returns>Integrity validation result</returns>
    Task<IntegrityValidationResult> ValidateDataIntegrityAsync(string data, string expectedChecksum);

    /// <summary>
    /// Validates that imported data doesn't expose private information.
    /// </summary>
    /// <param name="data">Data to check for privacy leaks</param>
    /// <returns>Privacy validation result</returns>
    Task<PrivacyValidationResult> ValidatePrivacyProtectionAsync(object data);
}

/// <summary>
/// Result of security validation operations.
/// </summary>
public class SecurityValidationResult
{
    public bool IsSecure { get; set; }
    public SecurityRiskLevel RiskLevel { get; set; } = SecurityRiskLevel.Low;
    public List<SecurityIssue> SecurityIssues { get; set; } = new();
    public List<SecurityRecommendation> Recommendations { get; set; } = new();
    public DateTime ValidationTime { get; set; } = DateTime.UtcNow;
    public string ValidationSummary { get; set; } = string.Empty;
    public Dictionary<string, object> ValidationMetadata { get; set; } = new();
}

/// <summary>
/// Security risk levels.
/// </summary>
public enum SecurityRiskLevel
{
    Low,
    Medium,
    High,
    Critical
}

/// <summary>
/// Security issue information.
/// </summary>
public class SecurityIssue
{
    public string IssueType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public SecurityRiskLevel Severity { get; set; }
    public string AffectedComponent { get; set; } = string.Empty;
    public string? Mitigation { get; set; }
    public bool IsBlocking { get; set; }
    public Dictionary<string, object> IssueData { get; set; } = new();
}

/// <summary>
/// Security recommendation information.
/// </summary>
public class SecurityRecommendation
{
    public string RecommendationType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public SecurityRecommendationPriority Priority { get; set; }
    public string ActionRequired { get; set; } = string.Empty;
    public bool IsRequired { get; set; }
}

/// <summary>
/// Priority levels for security recommendations.
/// </summary>
public enum SecurityRecommendationPriority
{
    Low,
    Medium,
    High,
    Critical
}

/// <summary>
/// Environment security status information.
/// </summary>
public class EnvironmentSecurityStatus
{
    public bool IsSecure { get; set; }
    public bool IsAirGapped { get; set; }
    public bool IsNetworkDisconnected { get; set; }
    public bool HasSecureStorage { get; set; }
    public bool HasTrustedExecution { get; set; }
    public List<EnvironmentSecurityIssue> Issues { get; set; } = new();
    public DateTime CheckTime { get; set; } = DateTime.UtcNow;
    public string EnvironmentDescription { get; set; } = string.Empty;
}

/// <summary>
/// Environment security issue information.
/// </summary>
public class EnvironmentSecurityIssue
{
    public string IssueType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public SecurityRiskLevel Severity { get; set; }
    public string? Resolution { get; set; }
}

/// <summary>
/// Result of threat analysis operations.
/// </summary>
public class ThreatAnalysisResult
{
    public bool ThreatsDetected { get; set; }
    public List<SecurityThreat> DetectedThreats { get; set; } = new();
    public ThreatRiskLevel OverallRiskLevel { get; set; } = ThreatRiskLevel.Low;
    public List<string> ThreatMitigations { get; set; } = new();
    public DateTime AnalysisTime { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Threat risk levels.
/// </summary>
public enum ThreatRiskLevel
{
    None,
    Low,
    Medium,
    High,
    Critical
}

/// <summary>
/// Security threat information.
/// </summary>
public class SecurityThreat
{
    public string ThreatType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ThreatRiskLevel RiskLevel { get; set; }
    public string AffectedData { get; set; } = string.Empty;
    public string? Mitigation { get; set; }
    public bool RequiresImmedateAction { get; set; }
}

/// <summary>
/// Result of data source validation.
/// </summary>
public class SourceValidationResult
{
    public bool IsTrusted { get; set; }
    public bool IsVerified { get; set; }
    public string SourceReputation { get; set; } = string.Empty;
    public List<string> ValidationChecks { get; set; } = new();
    public List<string> SecurityConcerns { get; set; } = new();
    public DateTime ValidationTime { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Result of data sanitization operations.
/// </summary>
public class DataSanitizationResult
{
    public bool WasSanitized { get; set; }
    public object SanitizedData { get; set; } = new();
    public List<string> RemovedElements { get; set; } = new();
    public List<string> ModifiedElements { get; set; } = new();
    public string SanitizationSummary { get; set; } = string.Empty;
    public DateTime SanitizationTime { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Result of air-gap validation.
/// </summary>
public class AirGapValidationResult
{
    public bool IsAirGapIntact { get; set; }
    public bool NetworkConnectionDetected { get; set; }
    public bool UnauthorizedDataTransferDetected { get; set; }
    public List<string> AirGapViolations { get; set; } = new();
    public List<string> SecurityRecommendations { get; set; } = new();
    public DateTime ValidationTime { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Result of data integrity validation.
/// </summary>
public class IntegrityValidationResult
{
    public bool IsIntegrityValid { get; set; }
    public bool ChecksumMatches { get; set; }
    public string CalculatedChecksum { get; set; } = string.Empty;
    public string ExpectedChecksum { get; set; } = string.Empty;
    public List<string> IntegrityIssues { get; set; } = new();
    public DateTime ValidationTime { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Result of privacy protection validation.
/// </summary>
public class PrivacyValidationResult
{
    public bool IsPrivacyProtected { get; set; }
    public List<PrivacyLeak> DetectedLeaks { get; set; } = new();
    public List<string> PrivacyRecommendations { get; set; } = new();
    public DateTime ValidationTime { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Privacy leak information.
/// </summary>
public class PrivacyLeak
{
    public string LeakType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public PrivacyRiskLevel RiskLevel { get; set; }
    public string AffectedData { get; set; } = string.Empty;
    public string? Mitigation { get; set; }
}

/// <summary>
/// Privacy risk levels.
/// </summary>
public enum PrivacyRiskLevel
{
    Low,
    Medium,
    High,
    Critical
}
