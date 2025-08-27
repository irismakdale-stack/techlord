#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using NBitcoin;
using TronColdWallet.Crypto;

namespace TronColdWallet.Services;

/// <summary>
/// Production-ready security service implementation with comprehensive security measures.
/// </summary>
public class SecurityService : ISecurityService
{
    private readonly ILogger<SecurityService> _logger;
    private static readonly char[] PasswordChars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789".ToCharArray();
    private static readonly char[] PasswordSymbols = "!@#$%^&*()_+-=[]{}|;:,.<>?".ToCharArray();

    public SecurityService(ILogger<SecurityService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<PasswordStrengthResult> ValidatePasswordStrengthAsync(string password)
    {
        await Task.CompletedTask; // Make async for consistency

        if (string.IsNullOrEmpty(password))
        {
            return new PasswordStrengthResult
            {
                Strength = PasswordStrength.VeryWeak,
                Score = 0,
                Warnings = { "Password cannot be empty" }
            };
        }

        var result = new PasswordStrengthResult();
        var score = 0;

        // Length check
        if (password.Length >= 12) score += 25;
        else if (password.Length >= 8) score += 15;
        else if (password.Length >= 6) score += 5;
        else result.Warnings.Add("Password should be at least 8 characters long");

        // Character variety
        if (Regex.IsMatch(password, @"[a-z]")) score += 5;
        else result.Suggestions.Add("Add lowercase letters");

        if (Regex.IsMatch(password, @"[A-Z]")) score += 5;
        else result.Suggestions.Add("Add uppercase letters");

        if (Regex.IsMatch(password, @"[0-9]")) score += 5;
        else result.Suggestions.Add("Add numbers");

        if (Regex.IsMatch(password, @"[^a-zA-Z0-9]")) score += 10;
        else result.Suggestions.Add("Add special characters");

        // Complexity patterns
        if (!Regex.IsMatch(password, @"(.)\1{2,}")) score += 10; // No repeated characters
        else result.Warnings.Add("Avoid repeating characters");

        if (!Regex.IsMatch(password, @"(012|123|234|345|456|567|678|789|890|abc|bcd|cde|def|efg|fgh|ghi|hij|ijk|jkl|klm|lmn|mno|nop|opq|pqr|qrs|rst|stu|tuv|uvw|vwx|wxy|xyz)", RegexOptions.IgnoreCase))
            score += 10; // No sequential patterns
        else result.Warnings.Add("Avoid sequential patterns");

        // Common password check (simplified)
        var commonPasswords = new[] { "password", "123456", "qwerty", "admin", "letmein", "welcome" };
        if (!commonPasswords.Any(p => password.ToLower().Contains(p.ToLower())))
            score += 15;
        else result.Warnings.Add("Avoid common passwords or words");

        // Determine strength
        result.Score = Math.Min(100, score);
        result.Strength = result.Score switch
        {
            >= 90 => PasswordStrength.VeryStrong,
            >= 75 => PasswordStrength.Strong,
            >= 60 => PasswordStrength.Good,
            >= 40 => PasswordStrength.Fair,
            >= 20 => PasswordStrength.Weak,
            _ => PasswordStrength.VeryWeak
        };

        return result;
    }

    public async Task<string> GenerateSecurePasswordAsync(int length = 16, bool includeSymbols = true)
    {
        await Task.CompletedTask;

        if (length < 8) throw new ArgumentException("Password length must be at least 8 characters");

        var chars = PasswordChars.ToList();
        if (includeSymbols) chars.AddRange(PasswordSymbols);

        var password = new StringBuilder();
        var random = SecureRandom.GenerateBytes(length);

        // Ensure at least one character from each category
        password.Append(PasswordChars[random[0] % 26]); // lowercase
        password.Append(PasswordChars[26 + (random[1] % 26)]); // uppercase
        password.Append(PasswordChars[52 + (random[2] % 10)]); // digit
        if (includeSymbols) password.Append(PasswordSymbols[random[3] % PasswordSymbols.Length]);

        // Fill remaining positions
        var startIndex = includeSymbols ? 4 : 3;
        for (int i = startIndex; i < length; i++)
        {
            password.Append(chars[random[i] % chars.Count]);
        }

        // Shuffle the password
        var passwordArray = password.ToString().ToCharArray();
        for (int i = passwordArray.Length - 1; i > 0; i--)
        {
            int j = random[i] % (i + 1);
            (passwordArray[i], passwordArray[j]) = (passwordArray[j], passwordArray[i]);
        }

        SecureMemory.Clear(random);
        return new string(passwordArray);
    }

    public async Task<EncryptedData> EncryptDataAsync(byte[] data, string password)
    {
        await Task.CompletedTask;

        if (data == null) throw new ArgumentNullException(nameof(data));
        if (string.IsNullOrEmpty(password)) throw new ArgumentException("Password cannot be empty", nameof(password));

        var salt = SecureRandom.GenerateSalt();
        var iv = SecureRandom.GenerateIV();

        using var aes = Aes.Create();
        aes.KeySize = 256;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;

        using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, 100000, HashAlgorithmName.SHA256);
        aes.Key = pbkdf2.GetBytes(32);
        aes.IV = iv;

        using var encryptor = aes.CreateEncryptor();
        var encryptedData = encryptor.TransformFinalBlock(data, 0, data.Length);

        return new EncryptedData
        {
            Data = encryptedData,
            Salt = salt,
            IV = iv,
            Algorithm = "AES-256-CBC",
            Iterations = 100000
        };
    }

    public async Task<byte[]> DecryptDataAsync(EncryptedData encryptedData, string password)
    {
        await Task.CompletedTask;

        if (encryptedData == null) throw new ArgumentNullException(nameof(encryptedData));
        if (string.IsNullOrEmpty(password)) throw new ArgumentException("Password cannot be empty", nameof(password));

        using var aes = Aes.Create();
        aes.KeySize = 256;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;

        using var pbkdf2 = new Rfc2898DeriveBytes(password, encryptedData.Salt, encryptedData.Iterations, HashAlgorithmName.SHA256);
        aes.Key = pbkdf2.GetBytes(32);
        aes.IV = encryptedData.IV;

        using var decryptor = aes.CreateDecryptor();
        return decryptor.TransformFinalBlock(encryptedData.Data, 0, encryptedData.Data.Length);
    }

    public async Task SecureWipeAsync(byte[] data)
    {
        await Task.CompletedTask;
        if (data != null) SecureMemory.Clear(data);
    }

    public async Task<bool> ValidateMnemonicAsync(string mnemonic)
    {
        await Task.CompletedTask;

        if (string.IsNullOrWhiteSpace(mnemonic)) return false;

        try
        {
            var words = mnemonic.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length != 12 && words.Length != 15 && words.Length != 18 && words.Length != 21 && words.Length != 24)
                return false;

            // Use NBitcoin to validate mnemonic
            var mnemonicObj = new Mnemonic(mnemonic, Wordlist.English);
            return mnemonicObj.IsValidChecksum;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> ValidatePrivateKeyAsync(string privateKey)
    {
        await Task.CompletedTask;

        if (string.IsNullOrWhiteSpace(privateKey)) return false;

        try
        {
            // Remove common prefixes
            var cleanKey = privateKey.Trim();
            if (cleanKey.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                cleanKey = cleanKey[2..];

            // Check length (64 hex characters = 32 bytes)
            if (cleanKey.Length != 64) return false;

            // Convert to bytes and validate
            var keyBytes = Convert.FromHexString(cleanKey);
            return TronCryptography.IsValidPrivateKey(keyBytes);
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> ValidateTronAddressAsync(string address)
    {
        await Task.CompletedTask;
        return TronAddress.IsValidAddress(address);
    }

    public async Task<SecurityEnvironmentResult> CheckSecurityEnvironmentAsync()
    {
        await Task.CompletedTask;

        var result = new SecurityEnvironmentResult { IsSecure = true };

        try
        {
            // Check for network connections
            if (NetworkInterface.GetIsNetworkAvailable())
            {
                result.Warnings.Add(new SecurityWarning
                {
                    Description = "Network connection detected",
                    Recommendation = "Disconnect from the internet for maximum security"
                });
            }

            // Check for debugger
            if (Debugger.IsAttached)
            {
                result.Issues.Add(new SecurityIssue
                {
                    Type = SecurityIssueType.DebuggerAttached,
                    Description = "Debugger is attached to the process",
                    Severity = SecuritySeverity.High,
                    Recommendation = "Run without debugger in production"
                });
                result.IsSecure = false;
            }

            // Check for virtual machine (simplified detection)
            var isVM = await DetectVirtualMachineAsync();
            if (isVM)
            {
                result.Warnings.Add(new SecurityWarning
                {
                    Description = "Running in virtual machine environment",
                    Recommendation = "Consider using dedicated hardware for maximum security"
                });
            }

            _logger.LogInformation("Security environment check completed. Secure: {IsSecure}, Issues: {IssueCount}, Warnings: {WarningCount}",
                result.IsSecure, result.Issues.Count, result.Warnings.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during security environment check");
            result.Issues.Add(new SecurityIssue
            {
                Type = SecurityIssueType.ProcessMonitoring,
                Description = "Failed to complete security check",
                Severity = SecuritySeverity.Medium
            });
        }

        return result;
    }

    public async Task<string> GenerateBackupVerificationCodeAsync(byte[] data)
    {
        await Task.CompletedTask;

        if (data == null) throw new ArgumentNullException(nameof(data));

        var hash = TronCryptography.Sha256(data);
        var code = Convert.ToHexString(hash)[..8].ToUpperInvariant();
        
        // Format as XXXX-XXXX for readability
        return $"{code[..4]}-{code[4..]}";
    }

    public async Task<bool> VerifyBackupCodeAsync(byte[] data, string verificationCode)
    {
        await Task.CompletedTask;

        if (data == null || string.IsNullOrEmpty(verificationCode)) return false;

        var expectedCode = await GenerateBackupVerificationCodeAsync(data);
        return string.Equals(expectedCode, verificationCode.Replace("-", "").ToUpperInvariant(), StringComparison.OrdinalIgnoreCase);
    }

    public async Task<HashResult> CreateSecureHashAsync(byte[] data, byte[]? salt = null)
    {
        await Task.CompletedTask;

        if (data == null) throw new ArgumentNullException(nameof(data));

        salt ??= SecureRandom.GenerateSalt();
        var combined = new byte[data.Length + salt.Length];
        Array.Copy(data, combined, data.Length);
        Array.Copy(salt, 0, combined, data.Length, salt.Length);

        var hash = TronCryptography.Sha256(combined);

        return new HashResult
        {
            Hash = hash,
            Salt = salt,
            Algorithm = "SHA-256"
        };
    }

    public async Task<bool> VerifySecureHashAsync(byte[] data, HashResult hashResult)
    {
        await Task.CompletedTask;

        if (data == null || hashResult == null) return false;

        var expectedHash = await CreateSecureHashAsync(data, hashResult.Salt);
        return expectedHash.Hash.SequenceEqual(hashResult.Hash);
    }

    public async Task<IEnumerable<SecurityRecommendation>> GetSecurityRecommendationsAsync()
    {
        await Task.CompletedTask;

        var recommendations = new List<SecurityRecommendation>
        {
            new()
            {
                Title = "Use Offline Environment",
                Description = "Always use this wallet on a computer that is permanently disconnected from the internet.",
                Priority = SecurityPriority.Critical
            },
            new()
            {
                Title = "Secure Storage",
                Description = "Store wallet files on encrypted external drives using VeraCrypt or similar encryption.",
                Priority = SecurityPriority.High
            },
            new()
            {
                Title = "Multiple Backups",
                Description = "Create multiple backups of your wallet and recovery phrase, store them in different secure locations.",
                Priority = SecurityPriority.High
            },
            new()
            {
                Title = "Strong Passwords",
                Description = "Use strong, unique passwords for wallet encryption. Consider using a password manager.",
                Priority = SecurityPriority.High
            },
            new()
            {
                Title = "Regular Security Audits",
                Description = "Periodically review your security setup and update practices as needed.",
                Priority = SecurityPriority.Medium
            }
        };

        return recommendations;
    }

    public async Task<SecurityAuditResult> PerformSecurityAuditAsync()
    {
        await Task.CompletedTask;

        var result = new SecurityAuditResult { Passed = true, Score = 100 };

        try
        {
            // Check environment
            var envResult = await CheckSecurityEnvironmentAsync();
            if (!envResult.IsSecure)
            {
                result.Passed = false;
                result.Score -= 30;
                result.Issues.AddRange(envResult.Issues);
            }

            // Add warnings as lower-priority issues
            foreach (var warning in envResult.Warnings)
            {
                result.Issues.Add(new SecurityIssue
                {
                    Type = SecurityIssueType.NetworkConnection,
                    Description = warning.Description,
                    Severity = SecuritySeverity.Low,
                    Recommendation = warning.Recommendation
                });
                result.Score -= 5;
            }

            // Get recommendations
            result.Recommendations.AddRange(await GetSecurityRecommendationsAsync());

            result.Score = Math.Max(0, result.Score);
            _logger.LogInformation("Security audit completed. Score: {Score}, Passed: {Passed}", result.Score, result.Passed);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during security audit");
            result.Passed = false;
            result.Score = 0;
        }

        return result;
    }

    private async Task<bool> DetectVirtualMachineAsync()
    {
        await Task.CompletedTask;

        try
        {
            // Simple VM detection based on common VM indicators
            var computerName = Environment.MachineName.ToLowerInvariant();
            var vmIndicators = new[] { "vmware", "vbox", "virtual", "qemu", "kvm", "xen" };
            
            return vmIndicators.Any(indicator => computerName.Contains(indicator));
        }
        catch
        {
            return false;
        }
    }
}
