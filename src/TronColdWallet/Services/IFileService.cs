#nullable enable
using System;
using System.Threading.Tasks;

namespace TronColdWallet.Services;

/// <summary>
/// Service interface for secure file operations.
/// </summary>
public interface IFileService
{
    /// <summary>
    /// Ensures the application data directory exists.
    /// </summary>
    /// <returns>Data directory path</returns>
    Task<string> EnsureDataDirectoryAsync();

    /// <summary>
    /// Securely saves data to a file with encryption.
    /// </summary>
    /// <param name="filePath">File path</param>
    /// <param name="data">Data to save</param>
    /// <param name="password">Encryption password</param>
    Task SaveSecureFileAsync(string filePath, byte[] data, string password);

    /// <summary>
    /// Securely loads data from an encrypted file.
    /// </summary>
    /// <param name="filePath">File path</param>
    /// <param name="password">Decryption password</param>
    /// <returns>Decrypted data</returns>
    Task<byte[]> LoadSecureFileAsync(string filePath, string password);

    /// <summary>
    /// Saves text data to a file.
    /// </summary>
    /// <param name="filePath">File path</param>
    /// <param name="content">Text content</param>
    Task SaveTextFileAsync(string filePath, string content);

    /// <summary>
    /// Loads text data from a file.
    /// </summary>
    /// <param name="filePath">File path</param>
    /// <returns>Text content</returns>
    Task<string> LoadTextFileAsync(string filePath);

    /// <summary>
    /// Saves JSON data to a file.
    /// </summary>
    /// <param name="filePath">File path</param>
    /// <param name="data">Object to serialize</param>
    Task SaveJsonFileAsync<T>(string filePath, T data);

    /// <summary>
    /// Loads JSON data from a file.
    /// </summary>
    /// <param name="filePath">File path</param>
    /// <returns>Deserialized object</returns>
    Task<T?> LoadJsonFileAsync<T>(string filePath);

    /// <summary>
    /// Checks if a file exists.
    /// </summary>
    /// <param name="filePath">File path</param>
    /// <returns>True if file exists</returns>
    Task<bool> FileExistsAsync(string filePath);

    /// <summary>
    /// Deletes a file securely by overwriting it before deletion.
    /// </summary>
    /// <param name="filePath">File path</param>
    Task SecureDeleteFileAsync(string filePath);

    /// <summary>
    /// Creates a backup of a file.
    /// </summary>
    /// <param name="filePath">Original file path</param>
    /// <param name="backupPath">Backup file path (optional, auto-generated if null)</param>
    /// <returns>Backup file path</returns>
    Task<string> CreateBackupAsync(string filePath, string? backupPath = null);

    /// <summary>
    /// Gets the default wallet file path.
    /// </summary>
    /// <returns>Default wallet file path</returns>
    Task<string> GetDefaultWalletFilePathAsync();

    /// <summary>
    /// Gets the transaction history file path.
    /// </summary>
    /// <returns>Transaction history file path</returns>
    Task<string> GetTransactionHistoryFilePathAsync();

    /// <summary>
    /// Gets the application settings file path.
    /// </summary>
    /// <returns>Settings file path</returns>
    Task<string> GetSettingsFilePathAsync();

    /// <summary>
    /// Validates file path security (prevents path traversal attacks).
    /// </summary>
    /// <param name="filePath">File path to validate</param>
    /// <returns>True if path is safe</returns>
    Task<bool> ValidateFilePathAsync(string filePath);

    /// <summary>
    /// Gets available disk space for the data directory.
    /// </summary>
    /// <returns>Available space in bytes</returns>
    Task<long> GetAvailableDiskSpaceAsync();

    /// <summary>
    /// Exports data to a portable format.
    /// </summary>
    /// <param name="data">Data to export</param>
    /// <param name="filePath">Export file path</param>
    /// <param name="format">Export format</param>
    Task ExportDataAsync(object data, string filePath, ExportFormat format = ExportFormat.Json);

    /// <summary>
    /// Imports data from a portable format.
    /// </summary>
    /// <param name="filePath">Import file path</param>
    /// <param name="format">Import format</param>
    /// <returns>Imported data</returns>
    Task<T?> ImportDataAsync<T>(string filePath, ExportFormat format = ExportFormat.Json);
}

/// <summary>
/// Export/import formats.
/// </summary>
public enum ExportFormat
{
    Json,
    Xml,
    Binary,
    EncryptedJson
}
