#nullable enable
using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NBitcoin;
using TronColdWallet.Core.Models;
using TronColdWallet.Crypto;

namespace TronColdWallet.Services;

/// <summary>
/// Production-ready wallet service implementation for TRON cold wallet operations.
/// </summary>
public class WalletService : IWalletService
{
    private readonly ILogger<WalletService> _logger;
    private readonly IFileService _fileService;
    private readonly ISecurityService _securityService;
    private readonly SecuritySettings _securitySettings;
    private Wallet? _currentWallet;

    public WalletService(
        ILogger<WalletService> logger,
        IFileService fileService,
        ISecurityService securityService,
        IOptions<SecuritySettings> securitySettings)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _fileService = fileService ?? throw new ArgumentNullException(nameof(fileService));
        _securityService = securityService ?? throw new ArgumentNullException(nameof(securityService));
        _securitySettings = securitySettings?.Value ?? throw new ArgumentNullException(nameof(securitySettings));
    }

    public event EventHandler<WalletStatusChangedEventArgs>? WalletStatusChanged;

    public async Task<bool> HasWalletAsync()
    {
        try
        {
            var walletPath = await _fileService.GetDefaultWalletFilePathAsync();
            return await _fileService.FileExistsAsync(walletPath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking if wallet exists");
            return false;
        }
    }

    public async Task<bool> IsWalletUnlockedAsync()
    {
        await Task.CompletedTask;
        return _currentWallet?.IsUnlocked ?? false;
    }

    public async Task<Wallet?> GetCurrentWalletAsync()
    {
        await Task.CompletedTask;
        return _currentWallet?.IsUnlocked == true ? _currentWallet : null;
    }

    public async Task<Wallet> CreateWalletAsync(string name, string password, bool useHdWallet = true, string? description = null)
    {
        try
        {
            _logger.LogInformation("Creating new wallet: {Name}, HD: {UseHD}", name, useHdWallet);

            // Validate password strength
            var passwordStrength = await _securityService.ValidatePasswordStrengthAsync(password);
            if (passwordStrength.Strength < PasswordStrength.Good)
            {
                throw new ArgumentException("Password is too weak. Please use a stronger password.");
            }

            // Create wallet
            var wallet = useHdWallet 
                ? Wallet.CreateNewHD(name, description)
                : Wallet.CreateNew(name, description);

            // Save encrypted wallet
            await SaveWalletAsync(wallet, password);

            _currentWallet = wallet;
            OnWalletStatusChanged();

            _logger.LogInformation("Wallet created successfully: {Address}", wallet.Address);
            return wallet;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create wallet");
            throw;
        }
    }

    public async Task<Wallet> ImportWalletFromPrivateKeyAsync(string name, byte[] privateKey, string password, string? description = null)
    {
        try
        {
            _logger.LogInformation("Importing wallet from private key: {Name}", name);

            if (!TronCryptography.IsValidPrivateKey(privateKey))
                throw new ArgumentException("Invalid private key");

            var wallet = Wallet.FromPrivateKey(name, privateKey, description);
            await SaveWalletAsync(wallet, password);

            _currentWallet = wallet;
            OnWalletStatusChanged();

            _logger.LogInformation("Wallet imported successfully: {Address}", wallet.Address);
            return wallet;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import wallet from private key");
            throw;
        }
        finally
        {
            // Clear sensitive data
            if (privateKey != null)
                SecureMemory.Clear(privateKey);
        }
    }

    public async Task<Wallet> ImportWalletFromMnemonicAsync(string name, string mnemonic, string password, string? description = null)
    {
        try
        {
            _logger.LogInformation("Importing wallet from mnemonic: {Name}", name);

            if (!await _securityService.ValidateMnemonicAsync(mnemonic))
                throw new ArgumentException("Invalid mnemonic phrase");

            var wallet = Wallet.FromMnemonic(name, mnemonic, description);
            await SaveWalletAsync(wallet, password);

            _currentWallet = wallet;
            OnWalletStatusChanged();

            _logger.LogInformation("Wallet imported successfully: {Address}", wallet.Address);
            return wallet;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import wallet from mnemonic");
            throw;
        }
    }

    public async Task<bool> UnlockWalletAsync(string password)
    {
        try
        {
            if (_currentWallet?.IsUnlocked == true)
                return true;

            var walletPath = await _fileService.GetDefaultWalletFilePathAsync();
            if (!await _fileService.FileExistsAsync(walletPath))
                return false;

            var decryptedBytes = await _fileService.LoadSecureFileAsync(walletPath, password);
            var json = System.Text.Encoding.UTF8.GetString(decryptedBytes);
            var walletData = EncryptedWalletData.FromJson(json);
            
            if (walletData == null)
                return false;

            _currentWallet = Wallet.FromEncryptedData(walletData);
            var unlocked = _currentWallet.Unlock(password);

            if (unlocked)
            {
                OnWalletStatusChanged();
                _logger.LogInformation("Wallet unlocked successfully");
            }

            return unlocked;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to unlock wallet");
            return false;
        }
    }

    public async Task LockWalletAsync()
    {
        try
        {
            _currentWallet?.Lock();
            OnWalletStatusChanged();
            _logger.LogInformation("Wallet locked");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error locking wallet");
        }
        await Task.CompletedTask;
    }

    public async Task<bool> ChangePasswordAsync(string currentPassword, string newPassword)
    {
        try
        {
            if (_currentWallet?.IsUnlocked != true)
                return false;

            // Validate new password
            var passwordStrength = await _securityService.ValidatePasswordStrengthAsync(newPassword);
            if (passwordStrength.Strength < PasswordStrength.Good)
                throw new ArgumentException("New password is too weak");

            // Re-encrypt with new password
            await SaveWalletAsync(_currentWallet, newPassword);
            
            _logger.LogInformation("Wallet password changed successfully");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to change wallet password");
            return false;
        }
    }

    public async Task ExportWalletAsync(string filePath, string password)
    {
        try
        {
            if (_currentWallet?.IsUnlocked != true)
                throw new InvalidOperationException("Wallet must be unlocked to export");

            var encryptedData = _currentWallet.Encrypt(password);
            var json = encryptedData.ToJson();
            await _fileService.SaveTextFileAsync(filePath, json);

            _logger.LogInformation("Wallet exported to: {FilePath}", filePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export wallet");
            throw;
        }
    }

    public async Task<Wallet> ImportWalletFromFileAsync(string filePath, string password)
    {
        try
        {
            var json = await _fileService.LoadTextFileAsync(filePath);
            var encryptedData = EncryptedWalletData.FromJson(json);
            
            var wallet = Wallet.FromEncryptedData(encryptedData);
            if (!wallet.Unlock(password))
                throw new ArgumentException("Invalid password for imported wallet");

            await SaveWalletAsync(wallet, password);
            _currentWallet = wallet;
            OnWalletStatusChanged();

            _logger.LogInformation("Wallet imported from file: {Address}", wallet.Address);
            return wallet;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import wallet from file");
            throw;
        }
    }

    public async Task<string?> GetMnemonicPhraseAsync()
    {
        await Task.CompletedTask;
        return _currentWallet?.IsUnlocked == true ? _currentWallet.MnemonicPhrase : null;
    }

    public async Task<byte[]?> GetPrivateKeyAsync()
    {
        await Task.CompletedTask;
        return _currentWallet?.IsUnlocked == true ? _currentWallet.GetPrivateKey() : null;
    }

    public async Task<string?> GetWalletAddressAsync()
    {
        await Task.CompletedTask;
        return _currentWallet?.Address;
    }

    public async Task<bool> ValidatePasswordAsync(string password)
    {
        try
        {
            var walletPath = await _fileService.GetDefaultWalletFilePathAsync();
            if (!await _fileService.FileExistsAsync(walletPath))
                return false;

            var encryptedData = await _fileService.LoadSecureFileAsync(walletPath, password);
            return encryptedData != null;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> DeleteWalletAsync(string password)
    {
        try
        {
            if (!await ValidatePasswordAsync(password))
                return false;

            var walletPath = await _fileService.GetDefaultWalletFilePathAsync();
            await _fileService.SecureDeleteFileAsync(walletPath);

            _currentWallet?.Dispose();
            _currentWallet = null;
            OnWalletStatusChanged();

            _logger.LogInformation("Wallet deleted successfully");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete wallet");
            return false;
        }
    }

    private async Task SaveWalletAsync(Wallet wallet, string password)
    {
        var encryptedData = wallet.Encrypt(password);
        var json = encryptedData.ToJson();
        var jsonBytes = System.Text.Encoding.UTF8.GetBytes(json);

        var walletPath = await _fileService.GetDefaultWalletFilePathAsync();
        await _fileService.SaveSecureFileAsync(walletPath, jsonBytes, password);
    }

    public async Task<DateTime?> GetWalletCreationDateAsync()
    {
        try
        {
            var walletPath = Path.Combine(await _fileService.EnsureDataDirectoryAsync(), "wallet.dat");
            if (File.Exists(walletPath))
            {
                return File.GetCreationTime(walletPath);
            }
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get wallet creation date");
            return null;
        }
    }



    private void OnWalletStatusChanged()
    {
        WalletStatusChanged?.Invoke(this, new WalletStatusChangedEventArgs
        {
            HasWallet = _currentWallet != null,
            IsUnlocked = _currentWallet?.IsUnlocked ?? false,
            WalletAddress = _currentWallet?.Address
        });
    }
}
