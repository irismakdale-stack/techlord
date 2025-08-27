#nullable enable
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace TronColdWallet.Services;

/// <summary>
/// Service interface for security operations and validation.
/// </summary>
public interface ISecurityService
{
    /// <summary>
    /// Validates password strength.
    /// </summary>
    /// <param name="password">Password to validate</param>
    /// <returns>Password strength result</returns>
    Task<PasswordStrengthResult> ValidatePasswordStrengthAsync(string password);

    /// <summary>
    /// Generates a secure random password.
    /// </summary>
    /// <param name="length">Password length</param>
    /// <param name="includeSymbols">Whether to include symbols</param>
    /// <returns>Generated password</returns>
    Task<string> GenerateSecurePasswordAsync(int length = 16, bool includeSymbols = true);

    /// <summary>
    /// Encrypts data using AES encryption.
    /// </summary>
    /// <param name="data">Data to encrypt</param>
    /// <param name="password">Encryption password</param>
    /// <returns>Encrypted data with salt and IV</returns>
    Task<EncryptedData> EncryptDataAsync(byte[] data, string password);

    /// <summary>
    /// Decrypts data using AES encryption.
    /// </summary>
    /// <param name="encryptedData">Encrypted data with salt and IV</param>
    /// <param name="password">Decryption password</param>
    /// <returns>Decrypted data</returns>
    Task<byte[]> DecryptDataAsync(EncryptedData encryptedData, string password);

    /// <summary>
    /// Securely wipes data from memory.
    /// </summary>
    /// <param name="data">Data to wipe</param>
    Task SecureWipeAsync(byte[] data);

    /// <summary>
    /// Validates a mnemonic phrase.
    /// </summary>
    /// <param name="mnemonic">Mnemonic phrase to validate</param>
    /// <returns>True if mnemonic is valid</returns>
    Task<bool> ValidateMnemonicAsync(string mnemonic);

    /// <summary>
    /// Validates a private key.
    /// </summary>
    /// <param name="privateKey">Private key to validate</param>
    /// <returns>True if private key is valid</returns>
    Task<bool> ValidatePrivateKeyAsync(string privateKey);

    /// <summary>
    /// Validates a TRON address.
    /// </summary>
    /// <param name="address">Address to validate</param>
    /// <returns>True if address is valid</returns>
    Task<bool> ValidateTronAddressAsync(string address);

    /// <summary>
    /// Checks if the application is running in a secure environment.
    /// </summary>
    /// <returns>Security environment check result</returns>
    Task<SecurityEnvironmentResult> CheckSecurityEnvironmentAsync();

    /// <summary>
    /// Generates a secure backup verification code.
    /// </summary>
    /// <param name="data">Data to generate code for</param>
    /// <returns>Verification code</returns>
    Task<string> GenerateBackupVerificationCodeAsync(byte[] data);

    /// <summary>
    /// Verifies a backup verification code.
    /// </summary>
    /// <param name="data">Original data</param>
    /// <param name="verificationCode">Code to verify</param>
    /// <returns>True if code is valid</returns>
    Task<bool> VerifyBackupCodeAsync(byte[] data, string verificationCode);

    /// <summary>
    /// Creates a secure hash of data.
    /// </summary>
    /// <param name="data">Data to hash</param>
    /// <param name="salt">Optional salt</param>
    /// <returns>Hash result</returns>
    Task<HashResult> CreateSecureHashAsync(byte[] data, byte[]? salt = null);

    /// <summary>
    /// Verifies a secure hash.
    /// </summary>
    /// <param name="data">Original data</param>
    /// <param name="hashResult">Hash to verify</param>
    /// <returns>True if hash is valid</returns>
    Task<bool> VerifySecureHashAsync(byte[] data, HashResult hashResult);

    /// <summary>
    /// Gets security recommendations for the current environment.
    /// </summary>
    /// <returns>List of security recommendations</returns>
    Task<IEnumerable<SecurityRecommendation>> GetSecurityRecommendationsAsync();

    /// <summary>
    /// Performs a security audit of the application state.
    /// </summary>
    /// <returns>Security audit result</returns>
    Task<SecurityAuditResult> PerformSecurityAuditAsync();
}

/// <summary>
/// Password strength validation result.
/// </summary>
public class PasswordStrengthResult
{
    public PasswordStrength Strength { get; set; }
    public int Score { get; set; } // 0-100
    public List<string> Suggestions { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
}

/// <summary>
/// Password strength levels.
/// </summary>
public enum PasswordStrength
{
    VeryWeak,
    Weak,
    Fair,
    Good,
    Strong,
    VeryStrong
}

/// <summary>
/// Encrypted data container.
/// </summary>
public class EncryptedData
{
    public byte[] Data { get; set; } = Array.Empty<byte>();
    public byte[] Salt { get; set; } = Array.Empty<byte>();
    public byte[] IV { get; set; } = Array.Empty<byte>();
    public string Algorithm { get; set; } = "AES-256-CBC";
    public int Iterations { get; set; } = 100000;
}

/// <summary>
/// Security environment check result.
/// </summary>
public class SecurityEnvironmentResult
{
    public bool IsSecure { get; set; }
    public List<SecurityIssue> Issues { get; set; } = new();
    public List<SecurityWarning> Warnings { get; set; } = new();
}

/// <summary>
/// Security issue.
/// </summary>
public class SecurityIssue
{
    public SecurityIssueType Type { get; set; }
    public string Description { get; set; } = string.Empty;
    public SecuritySeverity Severity { get; set; }
    public string? Recommendation { get; set; }
}

/// <summary>
/// Security warning.
/// </summary>
public class SecurityWarning
{
    public string Description { get; set; } = string.Empty;
    public string? Recommendation { get; set; }
}

/// <summary>
/// Security issue types.
/// </summary>
public enum SecurityIssueType
{
    NetworkConnection,
    DebuggerAttached,
    VirtualMachine,
    UnsecureMemory,
    WeakEncryption,
    FilePermissions,
    ProcessMonitoring
}

/// <summary>
/// Security severity levels.
/// </summary>
public enum SecuritySeverity
{
    Low,
    Medium,
    High,
    Critical
}

/// <summary>
/// Hash result container.
/// </summary>
public class HashResult
{
    public byte[] Hash { get; set; } = Array.Empty<byte>();
    public byte[] Salt { get; set; } = Array.Empty<byte>();
    public string Algorithm { get; set; } = "SHA-256";
    public int Iterations { get; set; } = 1;
}

/// <summary>
/// Security recommendation.
/// </summary>
public class SecurityRecommendation
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public SecurityPriority Priority { get; set; }
    public string? ActionText { get; set; }
    public Action? Action { get; set; }
}

/// <summary>
/// Security priority levels.
/// </summary>
public enum SecurityPriority
{
    Low,
    Medium,
    High,
    Critical
}

/// <summary>
/// Security audit result.
/// </summary>
public class SecurityAuditResult
{
    public bool Passed { get; set; }
    public int Score { get; set; } // 0-100
    public List<SecurityIssue> Issues { get; set; } = new();
    public List<SecurityRecommendation> Recommendations { get; set; } = new();
    public DateTime AuditTime { get; set; } = DateTime.UtcNow;
}
