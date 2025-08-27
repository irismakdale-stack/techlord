using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using TronColdWallet.Core.Models;
using TronColdWallet.Core.Services;

namespace TronColdWallet.Services;

/// <summary>
/// Production-ready security validation service for blockchain data and operations.
/// Implements comprehensive security checks to ensure data integrity and system safety.
/// </summary>
public class SecurityValidationService : ISecurityValidationService
{
    private readonly ILogger<SecurityValidationService> _logger;
    private readonly ISecurityService _securityService;

    // Known malicious patterns to detect
    private static readonly string[] SuspiciousPatterns = {
        @"<script[^>]*>.*?</script>",
        @"javascript:",
        @"vbscript:",
        @"onload\s*=",
        @"onerror\s*=",
        @"onclick\s*=",
        @"data:text/html",
        @"eval\s*\(",
        @"document\.cookie",
        @"window\.location"
    };

    // Known trusted TRON API providers
    private static readonly HashSet<string> TrustedProviders = new()
    {
        "TronGrid",
        "TronScan",
        "TronApi",
        "Tron Foundation"
    };

    public SecurityValidationService(
        ILogger<SecurityValidationService> logger,
        ISecurityService securityService)
    {
        _logger = logger;
        _securityService = securityService;
    }

    public async Task<SecurityValidationResult> ValidateSecureDataPackageAsync(SecureDataPackage package)
    {
        var result = new SecurityValidationResult
        {
            IsSecure = true,
            RiskLevel = SecurityRiskLevel.Low,
            SecurityIssues = new List<TronColdWallet.Core.Services.SecurityIssue>(),
            Recommendations = new List<TronColdWallet.Core.Services.SecurityRecommendation>()
        };

        try
        {
            _logger.LogInformation("Starting security validation for data package {PackageId}", package.PackageId);

            // Validate package integrity
            if (!package.ValidateIntegrity())
            {
                result.IsSecure = false;
                result.RiskLevel = SecurityRiskLevel.High;
                result.SecurityIssues.Add(new TronColdWallet.Core.Services.SecurityIssue
                {
                    IssueType = "Integrity Violation",
                    Description = "Package integrity validation failed - data may have been tampered with",
                    Severity = SecurityRiskLevel.High,
                    AffectedComponent = "Data Package",
                    IsBlocking = true
                });
            }

            // Validate package age
            var packageAge = DateTime.UtcNow - package.Timestamp;
            if (packageAge.TotalDays > 30)
            {
                result.SecurityIssues.Add(new TronColdWallet.Core.Services.SecurityIssue
                {
                    IssueType = "Stale Data",
                    Description = $"Package is {packageAge.TotalDays:F0} days old - consider refreshing data",
                    Severity = SecurityRiskLevel.Medium,
                    AffectedComponent = "Data Package"
                });
            }

            // Validate data source
            var sourceValidation = await ValidateDataSourceAsync(package.SourceInfo);
            if (!sourceValidation.IsTrusted)
            {
                result.IsSecure = false;
                result.RiskLevel = SecurityRiskLevel.High;
                result.SecurityIssues.Add(new TronColdWallet.Core.Services.SecurityIssue
                {
                    IssueType = "Untrusted Source",
                    Description = "Data source is not in the list of trusted providers",
                    Severity = SecurityRiskLevel.High,
                    AffectedComponent = "Data Source",
                    IsBlocking = true
                });
            }

            // Validate payload for malicious content
            var threatAnalysis = await AnalyzePotentialThreatsAsync(package.Payload);
            if (threatAnalysis.ThreatsDetected)
            {
                result.IsSecure = false;
                result.RiskLevel = SecurityRiskLevel.Critical;
                foreach (var threat in threatAnalysis.DetectedThreats)
                {
                    result.SecurityIssues.Add(new TronColdWallet.Core.Services.SecurityIssue
                    {
                        IssueType = "Malicious Content",
                        Description = $"Detected {threat.ThreatType}: {threat.Description}",
                        Severity = SecurityRiskLevel.Critical,
                        AffectedComponent = "Payload Data",
                        IsBlocking = true
                    });
                }
            }

            // Add security recommendations
            result.Recommendations.AddRange(GenerateSecurityRecommendations(result));

            _logger.LogInformation("Security validation completed for package {PackageId}. Secure: {IsSecure}, Risk: {RiskLevel}", 
                package.PackageId, result.IsSecure, result.RiskLevel);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during security validation for package {PackageId}", package.PackageId);
            
            return new SecurityValidationResult
            {
                IsSecure = false,
                RiskLevel = SecurityRiskLevel.Critical,
                SecurityIssues = new List<TronColdWallet.Core.Services.SecurityIssue>
                {
                    new TronColdWallet.Core.Services.SecurityIssue
                    {
                        IssueType = "Validation Error",
                        Description = $"Security validation failed: {ex.Message}",
                        Severity = SecurityRiskLevel.Critical,
                        AffectedComponent = "Security Validator",
                        IsBlocking = true
                    }
                },
                Recommendations = new List<TronColdWallet.Core.Services.SecurityRecommendation>()
            };
        }
    }

    public async Task<SecurityValidationResult> ValidateBlockchainDataAsync(BlockchainDataCollection data)
    {
        var result = new SecurityValidationResult
        {
            IsSecure = true,
            RiskLevel = SecurityRiskLevel.Low,
            SecurityIssues = new List<TronColdWallet.Core.Services.SecurityIssue>(),
            Recommendations = new List<TronColdWallet.Core.Services.SecurityRecommendation>()
        };

        try
        {
            _logger.LogInformation("Validating blockchain data collection with {TransactionCount} transactions", 
                data.Transactions.Count);

            // Validate transaction data
            if (data.Transactions.Any())
            {
                var transactionValidation = await ValidateTransactionDataAsync(data.Transactions, string.Empty);
                if (!transactionValidation.IsSecure)
                {
                    result.IsSecure = false;
                    result.RiskLevel = transactionValidation.RiskLevel;
                    result.SecurityIssues.AddRange(transactionValidation.SecurityIssues);
                }
            }

            // Validate account data
            foreach (var account in data.Accounts)
            {
                if (string.IsNullOrEmpty(account.Address) || !IsValidTronAddress(account.Address))
                {
                    result.SecurityIssues.Add(new TronColdWallet.Core.Services.SecurityIssue
                    {
                        IssueType = "Invalid Address",
                        Description = $"Invalid TRON address format: {account.Address}",
                        Severity = SecurityRiskLevel.Medium,
                        AffectedComponent = "Account Data"
                    });
                }
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during blockchain data validation");
            throw;
        }
    }

    public async Task<SecurityValidationResult> ValidateTransactionDataAsync(IEnumerable<BlockchainTransaction> transactions, string walletAddress)
    {
        var result = new SecurityValidationResult
        {
            IsSecure = true,
            RiskLevel = SecurityRiskLevel.Low,
            SecurityIssues = new List<TronColdWallet.Core.Services.SecurityIssue>(),
            Recommendations = new List<TronColdWallet.Core.Services.SecurityRecommendation>()
        };

        try
        {
            _logger.LogInformation("Validating {Count} transactions for wallet {Address}", 
                transactions.Count(), walletAddress);

            var transactionList = transactions.ToList();

            // Check for high-volume transactions
            foreach (var tx in transactionList)
            {
                if (tx.Contract?.Any() == true)
                {
                    foreach (var contract in tx.Contract)
                    {
                        var amount = contract.Parameter?.Value?.Amount ?? 0;
                        if (amount > 1_000_000_000_000) // > 1 million TRX
                        {
                            result.SecurityIssues.Add(new TronColdWallet.Core.Services.SecurityIssue
                            {
                                IssueType = "High Volume Transaction",
                                Description = $"Transaction {tx.TxId} involves high volume: {amount / 1_000_000:F2} TRX",
                                Severity = SecurityRiskLevel.Medium,
                                AffectedComponent = "Transaction Data"
                            });
                        }
                    }
                }
            }

            // Check for rapid transaction sequences
            var sortedTransactions = transactionList.OrderBy(t => t.BlockTimeStamp).ToList();
            for (int i = 1; i < sortedTransactions.Count; i++)
            {
                var timeDiff = sortedTransactions[i].BlockTimeStamp - sortedTransactions[i - 1].BlockTimeStamp;
                if (timeDiff < 5000) // Less than 5 seconds
                {
                    result.SecurityIssues.Add(new TronColdWallet.Core.Services.SecurityIssue
                    {
                        IssueType = "Rapid Transaction Sequence",
                        Description = $"Rapid transactions detected: {timeDiff}ms between transactions",
                        Severity = SecurityRiskLevel.Low,
                        AffectedComponent = "Transaction Timing"
                    });
                }
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during transaction data validation");
            throw;
        }
    }

    private List<TronColdWallet.Core.Services.SecurityRecommendation> GenerateSecurityRecommendations(SecurityValidationResult validationResult)
    {
        var recommendations = new List<TronColdWallet.Core.Services.SecurityRecommendation>();

        if (validationResult.SecurityIssues.Any(i => i.Severity == SecurityRiskLevel.High))
        {
            recommendations.Add(new TronColdWallet.Core.Services.SecurityRecommendation
            {
                RecommendationType = "High Risk Mitigation",
                Description = "Address high-risk security issues before proceeding",
                Priority = SecurityRecommendationPriority.High,
                ActionRequired = "Review and resolve all high-risk security issues",
                IsRequired = true
            });
        }

        return recommendations;
    }

    public async Task<EnvironmentSecurityStatus> ValidateSecurityEnvironmentAsync()
    {
        try
        {
            _logger.LogInformation("Validating security environment");

            var securityCheck = await _securityService.CheckSecurityEnvironmentAsync();

            var status = new EnvironmentSecurityStatus
            {
                IsSecure = securityCheck.IsSecure,
                HasSecureStorage = securityCheck.IsSecure,
                HasTrustedExecution = securityCheck.IsSecure,
                Issues = new List<EnvironmentSecurityIssue>()
            };

            if (!securityCheck.IsSecure)
            {
                status.Issues.Add(new EnvironmentSecurityIssue
                {
                    IssueType = "Insecure Storage",
                    Description = "Secure storage validation failed",
                    Severity = SecurityRiskLevel.High
                });
            }

            return status;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during security environment validation");
            throw;
        }
    }

    public async Task<ThreatAnalysisResult> AnalyzePotentialThreatsAsync(object data)
    {
        try
        {
            var result = new ThreatAnalysisResult
            {
                ThreatsDetected = false,
                OverallRiskLevel = ThreatRiskLevel.None,
                DetectedThreats = new List<SecurityThreat>()
            };

            var dataString = data?.ToString() ?? string.Empty;

            // Check for suspicious patterns
            foreach (var pattern in SuspiciousPatterns)
            {
                if (Regex.IsMatch(dataString, pattern, RegexOptions.IgnoreCase))
                {
                    result.ThreatsDetected = true;
                    result.OverallRiskLevel = ThreatRiskLevel.High;
                    result.DetectedThreats.Add(new SecurityThreat
                    {
                        ThreatType = "Suspicious Pattern",
                        Description = $"Detected pattern: {pattern}",
                        RiskLevel = ThreatRiskLevel.High
                    });
                }
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during threat analysis");
            throw;
        }
    }

    public async Task<SourceValidationResult> ValidateDataSourceAsync(DataSourceInfo sourceInfo)
    {
        try
        {
            var result = new SourceValidationResult
            {
                IsTrusted = TrustedProviders.Contains(sourceInfo.Provider),
                IsVerified = true,
                SecurityConcerns = new List<string>()
            };

            // Check API endpoint security
            if (!string.IsNullOrEmpty(sourceInfo.ApiEndpoint))
            {
                if (!sourceInfo.ApiEndpoint.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    result.IsTrusted = false;
                    result.SecurityConcerns.Add("API endpoint does not use HTTPS");
                }
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during data source validation");
            throw;
        }
    }

    public async Task<DataSanitizationResult> SanitizeImportedDataAsync(object data)
    {
        try
        {
            _logger.LogInformation("Sanitizing imported data");

            var result = new DataSanitizationResult
            {
                WasSanitized = false,
                SanitizedData = data,
                RemovedElements = new List<string>(),
                ModifiedElements = new List<string>(),
                SanitizationSummary = "No sanitization required"
            };

            var dataString = JsonSerializer.Serialize(data);

            // Remove potential script tags
            var scriptPattern = @"<script[^>]*>.*?</script>";
            if (Regex.IsMatch(dataString, scriptPattern, RegexOptions.IgnoreCase))
            {
                dataString = Regex.Replace(dataString, scriptPattern, "", RegexOptions.IgnoreCase);
                result.WasSanitized = true;
                result.RemovedElements.Add("Script tags");
            }

            // Remove javascript: URLs
            var jsPattern = @"javascript:[^""']*";
            if (Regex.IsMatch(dataString, jsPattern, RegexOptions.IgnoreCase))
            {
                dataString = Regex.Replace(dataString, jsPattern, "", RegexOptions.IgnoreCase);
                result.WasSanitized = true;
                result.RemovedElements.Add("JavaScript URLs");
            }

            if (result.WasSanitized)
            {
                try
                {
                    result.SanitizedData = JsonSerializer.Deserialize<object>(dataString);
                    result.SanitizationSummary = $"Removed {result.RemovedElements.Count} potentially dangerous elements";
                }
                catch
                {
                    result.SanitizedData = dataString;
                }
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during data sanitization");
            throw;
        }
    }

    public async Task<AirGapValidationResult> ValidateAirGapIntegrityAsync()
    {
        try
        {
            _logger.LogInformation("Validating air-gap integrity");

            var result = new AirGapValidationResult
            {
                IsAirGapIntact = true,
                NetworkConnectionDetected = false,
                UnauthorizedDataTransferDetected = false,
                AirGapViolations = new List<string>(),
                SecurityRecommendations = new List<string>()
            };

            // Check for network interfaces (simplified check)
            try
            {
                var networkInterfaces = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces();
                var activeInterfaces = networkInterfaces.Where(ni =>
                    ni.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up &&
                    ni.NetworkInterfaceType != System.Net.NetworkInformation.NetworkInterfaceType.Loopback).ToList();

                if (activeInterfaces.Any())
                {
                    result.NetworkConnectionDetected = true;
                    result.IsAirGapIntact = false;
                    result.AirGapViolations.Add("Active network interfaces detected");
                    result.SecurityRecommendations.Add("Disable all network interfaces to maintain air-gap security");
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not check network interfaces");
                result.SecurityRecommendations.Add("Manually verify that all network interfaces are disabled");
            }

            // Check for USB storage devices (simplified check)
            try
            {
                var drives = DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Removable).ToList();
                if (drives.Any())
                {
                    result.SecurityRecommendations.Add("Removable storage devices detected - ensure they are from trusted sources");
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not check removable drives");
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during air-gap validation");
            throw;
        }
    }

    public async Task<IntegrityValidationResult> ValidateDataIntegrityAsync(string data, string expectedChecksum)
    {
        try
        {
            using var sha256 = SHA256.Create();
            var hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(data));
            var calculatedChecksum = Convert.ToHexString(hash).ToLowerInvariant();

            var result = new IntegrityValidationResult
            {
                IsIntegrityValid = calculatedChecksum.Equals(expectedChecksum, StringComparison.OrdinalIgnoreCase),
                ChecksumMatches = calculatedChecksum.Equals(expectedChecksum, StringComparison.OrdinalIgnoreCase),
                CalculatedChecksum = calculatedChecksum,
                ExpectedChecksum = expectedChecksum,
                IntegrityIssues = new List<string>()
            };

            if (!result.ChecksumMatches)
            {
                result.IntegrityIssues.Add("Checksum mismatch - data may have been tampered with");
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during data integrity validation");
            throw;
        }
    }

    public async Task<PrivacyValidationResult> ValidatePrivacyProtectionAsync(object data)
    {
        try
        {
            var result = new PrivacyValidationResult
            {
                IsPrivacyProtected = true,
                DetectedLeaks = new List<PrivacyLeak>(),
                PrivacyRecommendations = new List<string>()
            };

            var dataString = JsonSerializer.Serialize(data);

            // Check for potential private key patterns (64 hex characters)
            if (Regex.IsMatch(dataString, @"\b[a-fA-F0-9]{64}\b"))
            {
                result.IsPrivacyProtected = false;
                result.DetectedLeaks.Add(new PrivacyLeak
                {
                    LeakType = "Potential Private Key",
                    Description = "Detected 64-character hex string that could be a private key",
                    RiskLevel = PrivacyRiskLevel.Critical
                });
            }

            // Check for email addresses
            if (Regex.IsMatch(dataString, @"\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Z|a-z]{2,}\b"))
            {
                result.DetectedLeaks.Add(new PrivacyLeak
                {
                    LeakType = "Email Address",
                    Description = "Email address detected in data",
                    RiskLevel = PrivacyRiskLevel.Medium
                });
                result.PrivacyRecommendations.Add("Review data for sensitive information");
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during privacy validation");
            throw;
        }
    }

    private bool IsValidTronAddress(string address)
    {
        return !string.IsNullOrEmpty(address) &&
               address.StartsWith("T") &&
               address.Length == 34;
    }
}
