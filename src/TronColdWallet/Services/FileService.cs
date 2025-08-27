#nullable enable
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace TronColdWallet.Services;

/// <summary>
/// Production-ready file service implementation for secure file operations.
/// </summary>
public class FileService : IFileService
{
    private readonly ILogger<FileService> _logger;
    private readonly ISecurityService _securityService;
    private readonly AppSettings _appSettings;
    private readonly string _dataDirectory;

    public FileService(
        ILogger<FileService> logger,
        ISecurityService securityService,
        IOptions<AppSettings> appSettings)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _securityService = securityService ?? throw new ArgumentNullException(nameof(securityService));
        _appSettings = appSettings?.Value ?? throw new ArgumentNullException(nameof(appSettings));
        
        _dataDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, _appSettings.DataDirectory);
    }

    public Task<string> EnsureDataDirectoryAsync()
    {
        try
        {
            if (!Directory.Exists(_dataDirectory))
            {
                Directory.CreateDirectory(_dataDirectory);
                _logger.LogInformation("Created data directory: {Directory}", _dataDirectory);
            }
            return Task.FromResult(_dataDirectory);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create data directory");
            throw;
        }
    }

    public async Task SaveSecureFileAsync(string filePath, byte[] data, string password)
    {
        try
        {
            if (!await ValidateFilePathAsync(filePath))
                throw new ArgumentException("Invalid file path", nameof(filePath));

            await EnsureDataDirectoryAsync();

            var encryptedData = await _securityService.EncryptDataAsync(data, password);
            var json = JsonSerializer.Serialize(encryptedData, new JsonSerializerOptions { WriteIndented = true });
            
            var directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                Directory.CreateDirectory(directory);

            await File.WriteAllTextAsync(filePath, json);
            _logger.LogDebug("Secure file saved: {FilePath}", filePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save secure file: {FilePath}", filePath);
            throw;
        }
    }

    public async Task<byte[]> LoadSecureFileAsync(string filePath, string password)
    {
        try
        {
            if (!await FileExistsAsync(filePath))
                throw new FileNotFoundException("File not found", filePath);

            var json = await File.ReadAllTextAsync(filePath);
            var encryptedData = JsonSerializer.Deserialize<EncryptedData>(json);
            
            if (encryptedData == null)
                throw new InvalidDataException("Invalid encrypted file format");

            var decryptedData = await _securityService.DecryptDataAsync(encryptedData, password);
            _logger.LogDebug("Secure file loaded: {FilePath}", filePath);
            
            return decryptedData;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load secure file: {FilePath}", filePath);
            throw;
        }
    }

    public async Task SaveTextFileAsync(string filePath, string content)
    {
        try
        {
            if (!await ValidateFilePathAsync(filePath))
                throw new ArgumentException("Invalid file path", nameof(filePath));

            var directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                Directory.CreateDirectory(directory);

            await File.WriteAllTextAsync(filePath, content);
            _logger.LogDebug("Text file saved: {FilePath}", filePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save text file: {FilePath}", filePath);
            throw;
        }
    }

    public async Task<string> LoadTextFileAsync(string filePath)
    {
        try
        {
            if (!await FileExistsAsync(filePath))
                throw new FileNotFoundException("File not found", filePath);

            var content = await File.ReadAllTextAsync(filePath);
            _logger.LogDebug("Text file loaded: {FilePath}", filePath);
            return content;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load text file: {FilePath}", filePath);
            throw;
        }
    }

    public async Task SaveJsonFileAsync<T>(string filePath, T data)
    {
        try
        {
            var json = JsonSerializer.Serialize(data, new JsonSerializerOptions 
            { 
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });
            await SaveTextFileAsync(filePath, json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save JSON file: {FilePath}", filePath);
            throw;
        }
    }

    public async Task<T?> LoadJsonFileAsync<T>(string filePath)
    {
        try
        {
            var json = await LoadTextFileAsync(filePath);
            return JsonSerializer.Deserialize<T>(json, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load JSON file: {FilePath}", filePath);
            throw;
        }
    }

    public async Task<bool> FileExistsAsync(string filePath)
    {
        await Task.CompletedTask;
        return File.Exists(filePath);
    }

    public async Task SecureDeleteFileAsync(string filePath)
    {
        try
        {
            if (!await FileExistsAsync(filePath))
                return;

            // Overwrite file with random data multiple times
            var fileInfo = new FileInfo(filePath);
            var fileSize = fileInfo.Length;

            using (var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Write))
            {
                var buffer = new byte[4096];
                
                // Overwrite with random data 3 times
                for (int pass = 0; pass < 3; pass++)
                {
                    fileStream.Seek(0, SeekOrigin.Begin);
                    for (long written = 0; written < fileSize; written += buffer.Length)
                    {
                        var bytesToWrite = (int)Math.Min(buffer.Length, fileSize - written);
                        RandomNumberGenerator.Fill(buffer.AsSpan(0, bytesToWrite));
                        await fileStream.WriteAsync(buffer, 0, bytesToWrite);
                    }
                    await fileStream.FlushAsync();
                }
            }

            // Delete the file
            File.Delete(filePath);
            _logger.LogInformation("File securely deleted: {FilePath}", filePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to securely delete file: {FilePath}", filePath);
            throw;
        }
    }

    public async Task<string> CreateBackupAsync(string filePath, string? backupPath = null)
    {
        try
        {
            if (!await FileExistsAsync(filePath))
                throw new FileNotFoundException("Source file not found", filePath);

            backupPath ??= $"{filePath}.backup.{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}";

            using var sourceStream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
            using var destinationStream = new FileStream(backupPath, FileMode.Create, FileAccess.Write);
            await sourceStream.CopyToAsync(destinationStream);

            _logger.LogInformation("Backup created: {BackupPath}", backupPath);
            return backupPath;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create backup");
            throw;
        }
    }

    public async Task<string> GetDefaultWalletFilePathAsync()
    {
        await EnsureDataDirectoryAsync();
        return Path.Combine(_dataDirectory, "wallet.dat");
    }

    public async Task<string> GetTransactionHistoryFilePathAsync()
    {
        await EnsureDataDirectoryAsync();
        return Path.Combine(_dataDirectory, "transactions.json");
    }

    public async Task<string> GetSettingsFilePathAsync()
    {
        await EnsureDataDirectoryAsync();
        return Path.Combine(_dataDirectory, "settings.json");
    }

    public async Task<bool> ValidateFilePathAsync(string filePath)
    {
        await Task.CompletedTask;

        if (string.IsNullOrWhiteSpace(filePath))
            return false;

        try
        {
            // Check for path traversal attacks
            var fullPath = Path.GetFullPath(filePath);
            var dataPath = Path.GetFullPath(_dataDirectory);
            
            // Allow files in data directory or user-specified absolute paths
            return fullPath.StartsWith(dataPath, StringComparison.OrdinalIgnoreCase) || 
                   Path.IsPathRooted(filePath);
        }
        catch
        {
            return false;
        }
    }

    public async Task<long> GetAvailableDiskSpaceAsync()
    {
        try
        {
            await EnsureDataDirectoryAsync();
            var drive = new DriveInfo(Path.GetPathRoot(_dataDirectory) ?? "C:");
            return drive.AvailableFreeSpace;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get available disk space");
            return 0;
        }
    }

    public async Task ExportDataAsync(object data, string filePath, ExportFormat format = ExportFormat.Json)
    {
        try
        {
            string content = format switch
            {
                ExportFormat.Json => JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }),
                ExportFormat.Xml => throw new NotImplementedException("XML export not implemented"),
                ExportFormat.Binary => throw new NotImplementedException("Binary export not implemented"),
                ExportFormat.EncryptedJson => throw new NotImplementedException("Encrypted JSON export requires password"),
                _ => throw new ArgumentException("Unsupported export format", nameof(format))
            };

            await SaveTextFileAsync(filePath, content);
            _logger.LogInformation("Data exported: {FilePath}, Format: {Format}", filePath, format);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export data");
            throw;
        }
    }

    public async Task<T?> ImportDataAsync<T>(string filePath, ExportFormat format = ExportFormat.Json)
    {
        try
        {
            var content = await LoadTextFileAsync(filePath);
            
            T? result = format switch
            {
                ExportFormat.Json => JsonSerializer.Deserialize<T>(content),
                ExportFormat.Xml => throw new NotImplementedException("XML import not implemented"),
                ExportFormat.Binary => throw new NotImplementedException("Binary import not implemented"),
                ExportFormat.EncryptedJson => throw new NotImplementedException("Encrypted JSON import requires password"),
                _ => throw new ArgumentException("Unsupported import format", nameof(format))
            };

            _logger.LogInformation("Data imported: {FilePath}, Format: {Format}", filePath, format);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import data");
            throw;
        }
    }
}
