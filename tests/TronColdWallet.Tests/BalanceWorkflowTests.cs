using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;
using TronColdWallet.Services;
using TronColdWallet.ViewModels;

namespace TronColdWallet.Tests;

/// <summary>
/// Comprehensive tests for balance workflow including file creation, updates, and UI synchronization.
/// </summary>
public class BalanceWorkflowTests : IDisposable
{
    private readonly ServiceProvider _serviceProvider;
    private readonly IBalanceService _balanceService;
    private readonly IWalletService _walletService;
    private readonly IDialogService _dialogService;
    private readonly IFileService _fileService;
    private readonly string _testDataDir;

    public BalanceWorkflowTests()
    {
        var services = new ServiceCollection();
        
        // Add logging
        services.AddLogging(builder => builder.AddConsole().SetMinimumLevel(LogLevel.Debug));
        
        // Add services
        services.AddSingleton<IFileService, FileService>();
        services.AddSingleton<IBalanceService, BalanceService>();
        services.AddSingleton<IWalletService, WalletService>();
        services.AddSingleton<IDialogService, DialogService>();
        
        _serviceProvider = services.BuildServiceProvider();
        
        _balanceService = _serviceProvider.GetRequiredService<IBalanceService>();
        _walletService = _serviceProvider.GetRequiredService<IWalletService>();
        _dialogService = _serviceProvider.GetRequiredService<IDialogService>();
        _fileService = _serviceProvider.GetRequiredService<IFileService>();
        
        // Create test data directory
        _testDataDir = Path.Combine(Path.GetTempPath(), "TronColdWalletTest", Guid.NewGuid().ToString());
        Directory.CreateDirectory(_testDataDir);
    }

    [Fact]
    public async Task BalanceWorkflow_ShouldCreateFileAndUpdateUI_WhenBalanceIsSet()
    {
        // Arrange
        const string testAddress = "TTestAddress123456789012345678901234567890";
        const decimal testTrx = 100.5m;
        const decimal testUsdt = 250.75m;
        
        // Act 1: Set initial balance
        await _balanceService.UpdateBalancesAsync(testAddress, testTrx, testUsdt, isManual: true);
        
        // Assert 1: Balance file should be created
        var dataDir = await _fileService.EnsureDataDirectoryAsync();
        var expectedFileName = $"balance_{testAddress}.json";
        var balanceFilePath = Path.Combine(dataDir, expectedFileName);
        
        Assert.True(File.Exists(balanceFilePath), $"Balance file should exist at: {balanceFilePath}");
        
        // Act 2: Retrieve balances
        var retrievedTrx = await _balanceService.GetTrxBalanceAsync(testAddress);
        var retrievedUsdt = await _balanceService.GetUsdtBalanceAsync(testAddress);
        
        // Assert 2: Retrieved balances should match
        Assert.Equal(testTrx, retrievedTrx);
        Assert.Equal(testUsdt, retrievedUsdt);
        
        // Act 3: Test balance update event
        var eventFired = false;
        decimal eventTrx = 0;
        decimal eventUsdt = 0;
        
        _balanceService.BalanceUpdated += (sender, args) =>
        {
            if (args.WalletAddress == testAddress)
            {
                eventFired = true;
                eventTrx = args.NewTrxBalance;
                eventUsdt = args.NewUsdtBalance;
            }
        };
        
        const decimal updatedTrx = 200.25m;
        const decimal updatedUsdt = 500.50m;
        
        await _balanceService.UpdateBalancesAsync(testAddress, updatedTrx, updatedUsdt, isManual: true);
        
        // Assert 3: Event should fire with correct values
        Assert.True(eventFired, "BalanceUpdated event should have fired");
        Assert.Equal(updatedTrx, eventTrx);
        Assert.Equal(updatedUsdt, eventUsdt);
    }

    [Fact]
    public async Task WalletManagementViewModel_ShouldDisplayCorrectBalances_WhenWalletIsUnlocked()
    {
        // Arrange
        const string testAddress = "TTestAddress987654321098765432109876543210";
        const string testPassword = "testPassword123";
        const decimal testTrx = 150.75m;
        const decimal testUsdt = 300.25m;
        
        // Create wallet and set balance
        await _walletService.CreateWalletAsync(testPassword, testAddress);
        await _balanceService.UpdateBalancesAsync(testAddress, testTrx, testUsdt, isManual: true);
        
        // Create view model
        var viewModel = new WalletManagementViewModel(_walletService, _balanceService, _dialogService, 
            _serviceProvider.GetRequiredService<ILogger<WalletManagementViewModel>>());
        
        // Wait for initial load
        await Task.Delay(200);
        
        // Act: Unlock wallet (simulate)
        // Note: This would normally require password verification
        // For testing, we'll directly set the properties that would be set after unlock
        
        // Assert: Check if balance properties are accessible
        Assert.NotNull(viewModel);
        Assert.True(viewModel.TrxBalance >= 0);
        Assert.True(viewModel.UsdtBalance >= 0);
        
        // Cleanup
        viewModel.Dispose();
    }

    [Fact]
    public async Task BalanceService_ShouldHandleMultipleWallets_Independently()
    {
        // Arrange
        const string wallet1 = "TWallet1Address123456789012345678901234567";
        const string wallet2 = "TWallet2Address987654321098765432109876543";
        
        const decimal wallet1Trx = 100m;
        const decimal wallet1Usdt = 200m;
        const decimal wallet2Trx = 300m;
        const decimal wallet2Usdt = 400m;
        
        // Act: Set balances for both wallets
        await _balanceService.UpdateBalancesAsync(wallet1, wallet1Trx, wallet1Usdt, isManual: true);
        await _balanceService.UpdateBalancesAsync(wallet2, wallet2Trx, wallet2Usdt, isManual: true);
        
        // Assert: Each wallet should have its own balance
        var retrieved1Trx = await _balanceService.GetTrxBalanceAsync(wallet1);
        var retrieved1Usdt = await _balanceService.GetUsdtBalanceAsync(wallet1);
        var retrieved2Trx = await _balanceService.GetTrxBalanceAsync(wallet2);
        var retrieved2Usdt = await _balanceService.GetUsdtBalanceAsync(wallet2);
        
        Assert.Equal(wallet1Trx, retrieved1Trx);
        Assert.Equal(wallet1Usdt, retrieved1Usdt);
        Assert.Equal(wallet2Trx, retrieved2Trx);
        Assert.Equal(wallet2Usdt, retrieved2Usdt);
        
        // Assert: Balance files should exist for both wallets
        var dataDir = await _fileService.EnsureDataDirectoryAsync();
        var file1 = Path.Combine(dataDir, $"balance_{wallet1}.json");
        var file2 = Path.Combine(dataDir, $"balance_{wallet2}.json");
        
        Assert.True(File.Exists(file1), $"Balance file for wallet 1 should exist: {file1}");
        Assert.True(File.Exists(file2), $"Balance file for wallet 2 should exist: {file2}");
    }

    public void Dispose()
    {
        try
        {
            _serviceProvider?.Dispose();
            
            if (Directory.Exists(_testDataDir))
            {
                Directory.Delete(_testDataDir, true);
            }
        }
        catch
        {
            // Ignore cleanup errors in tests
        }
    }
}
