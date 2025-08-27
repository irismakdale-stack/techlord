#nullable enable
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace TronColdWallet.Models;

/// <summary>
/// Result of password input dialog.
/// </summary>
public class PasswordInputResult
{
    public bool Success { get; set; }
    public string? Password { get; set; }
    public string? ConfirmPassword { get; set; }
}

/// <summary>
/// Result of text input dialog.
/// </summary>
public class TextInputResult
{
    public bool Success { get; set; }
    public string? Text { get; set; }
}

/// <summary>
/// Result of wallet creation dialog.
/// </summary>
public class WalletCreationResult
{
    public bool Success { get; set; }
    public string? WalletName { get; set; }
    public string? Password { get; set; }
    public string? Description { get; set; }
    public bool UseHdWallet { get; set; } = true;
}

/// <summary>
/// Result of wallet import dialog.
/// </summary>
public class WalletImportResult
{
    public bool Success { get; set; }
    public string? WalletName { get; set; }
    public string? Password { get; set; }
    public string? Description { get; set; }
    public string? ImportData { get; set; }
    public WalletImportType ImportType { get; set; }
}

/// <summary>
/// Result of transaction creation dialog.
/// </summary>
public class TransactionCreationResult
{
    public bool Success { get; set; }
    public string? ToAddress { get; set; }
    public decimal Amount { get; set; }
    public decimal FeeLimit { get; set; }
    public string? Memo { get; set; }
    public TransactionType TransactionType { get; set; }
}

/// <summary>
/// Wallet import type enumeration.
/// </summary>
public enum WalletImportType
{
    Mnemonic,
    PrivateKey,
    File
}

/// <summary>
/// Transaction type enumeration.
/// </summary>
public enum TransactionType
{
    TRX,
    USDT
}

/// <summary>
/// Export format enumeration.
/// </summary>
public enum ExportFormat
{
    Json,
    Xml,
    Binary,
    EncryptedJson
}

/// <summary>
/// Result of file dialog operations.
/// </summary>
public class FileDialogResult
{
    public bool Success { get; set; }
    public string? FilePath { get; set; }
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Result of input dialog operations.
/// </summary>
public class InputDialogResult
{
    public bool Success { get; set; }
    public string Input { get; set; } = "";
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Progress dialog interface.
/// </summary>
public interface IProgressDialog : IDisposable
{
    Task UpdateMessageAsync(string message);
    Task UpdateProgressAsync(int percentage);
    Task CloseAsync();
}

/// <summary>
/// Wallet status changed event arguments.
/// </summary>
public class WalletStatusChangedEventArgs : EventArgs
{
    public bool HasWallet { get; set; }
    public bool IsUnlocked { get; set; }
    public string? WalletAddress { get; set; }
}

/// <summary>
/// Transaction created event arguments.
/// </summary>
public class TransactionCreatedEventArgs : EventArgs
{
    public required TronColdWallet.Core.Models.TronTransaction Transaction { get; set; }
}

/// <summary>
/// Transaction signed event arguments.
/// </summary>
public class TransactionSignedEventArgs : EventArgs
{
    public required TronColdWallet.Core.Models.TronTransaction Transaction { get; set; }
}

/// <summary>
/// Password strength enumeration.
/// </summary>
public enum PasswordStrength
{
    VeryWeak = 0,
    Weak = 1,
    Fair = 2,
    Good = 3,
    Strong = 4,
    VeryStrong = 5
}

/// <summary>
/// Password strength validation result.
/// </summary>
public class PasswordStrengthResult
{
    public PasswordStrength Strength { get; set; }
    public int Score { get; set; }
    public List<string> Issues { get; set; } = new();
    public List<string> Suggestions { get; set; } = new();
}

/// <summary>
/// Security severity enumeration.
/// </summary>
public enum SecuritySeverity
{
    Low = 0,
    Medium = 1,
    High = 2,
    Critical = 3
}

/// <summary>
/// Security issue class.
/// </summary>
public class SecurityIssue
{
    public required string Title { get; set; }
    public required string Description { get; set; }
    public SecuritySeverity Severity { get; set; }
    public string? Recommendation { get; set; }
}

/// <summary>
/// Security recommendation class.
/// </summary>
public class SecurityRecommendation
{
    public required string Title { get; set; }
    public required string Description { get; set; }
    public SecuritySeverity Priority { get; set; }
    public bool IsImplemented { get; set; }
}

/// <summary>
/// Security audit result.
/// </summary>
public class SecurityAuditResult
{
    public int Score { get; set; }
    public bool Passed { get; set; }
    public List<SecurityIssue> Issues { get; set; } = new();
    public List<SecurityRecommendation> Recommendations { get; set; } = new();
    public DateTime AuditDate { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Security environment check result.
/// </summary>
public class SecurityEnvironmentResult
{
    public bool IsSecure { get; set; }
    public List<SecurityIssue> Issues { get; set; } = new();
    public List<SecurityIssue> Warnings { get; set; } = new();
    public DateTime CheckDate { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Validation result class.
/// </summary>
public class ValidationResult
{
    public bool IsValid { get; set; }
    public string? ErrorMessage { get; set; }

    public static ValidationResult Success() => new() { IsValid = true };
    public static ValidationResult Failure(string errorMessage) => new() { IsValid = false, ErrorMessage = errorMessage };
}

/// <summary>
/// Encrypted data structure.
/// </summary>
public class EncryptedData
{
    public required byte[] Data { get; set; }
    public required byte[] Salt { get; set; }
    public required byte[] IV { get; set; }
    public int Iterations { get; set; }
    public string Algorithm { get; set; } = "AES-256-CBC";
}
