using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;
using TronColdWallet.Services;
using TronColdWallet.ViewModels;

namespace TronColdWallet.Tests;

/// <summary>
/// Tests for balance update functionality and real-time UI updates.
/// </summary>
public class BalanceUpdateTests : IDisposable
{
    private readonly ServiceProvider _serviceProvider;
    private readonly IBalanceService _balanceService;
    private readonly IWalletService _walletService;
    private readonly IDialogService _dialogService;
    private readonly ILogger<WalletManagementViewModel> _logger;

    public BalanceUpdateTests()
    {
        var services = new ServiceCollection();
        
        // Add logging
        services.AddLogging(builder => builder.AddConsole());
        
        // Add services
        services.AddSingleton<IBalanceService, BalanceService>();
        services.AddSingleton<IWalletService, WalletService>();
        services.AddSingleton<IDialogService, DialogService>();
        
        _serviceProvider = services.BuildServiceProvider();
        
        _balanceService = _serviceProvider.GetRequiredService<IBalanceService>();
        _walletService = _serviceProvider.GetRequiredService<IWalletService>();
        _dialogService = _serviceProvider.GetRequiredService<IDialogService>();
        _logger = _serviceProvider.GetRequiredService<ILogger<WalletManagementViewModel>>();
    }

    [Fact]
    public async Task BalanceService_ShouldFireUpdateEvent_WhenBalanceIsUpdated()
    {
        // Arrange
        const string testAddress = "TTestAddress123456789";
        const decimal initialTrx = 100m;
        const decimal initialUsdt = 50m;
        const decimal updatedTrx = 150m;
        const decimal updatedUsdt = 75m;
        
        var eventFired = false;
        decimal receivedTrx = 0;
        decimal receivedUsdt = 0;
        
        _balanceService.BalanceUpdated += (sender, args) =>
        {
            if (args.WalletAddress == testAddress)
            {
                eventFired = true;
                receivedTrx = args.NewTrxBalance;
                receivedUsdt = args.NewUsdtBalance;
            }
        };

        // Act - Set initial balance
        await _balanceService.UpdateBalancesAsync(testAddress, initialTrx, initialUsdt, isManual: true);
        
        // Reset event flag
        eventFired = false;
        
        // Update balance
        await _balanceService.UpdateBalancesAsync(testAddress, updatedTrx, updatedUsdt, isManual: true);

        // Assert
        Assert.True(eventFired, "BalanceUpdated event should have been fired");
        Assert.Equal(updatedTrx, receivedTrx);
        Assert.Equal(updatedUsdt, receivedUsdt);
    }

    [Fact]
    public async Task WalletManagementViewModel_ShouldUpdateBalanceProperties_WhenBalanceServiceFiresEvent()
    {
        // Arrange
        const string testAddress = "TTestAddress123456789";
        const decimal updatedTrx = 200m;
        const decimal updatedUsdt = 100m;
        
        // Create a wallet first
        await _walletService.CreateWalletAsync("test123", testAddress);
        
        var viewModel = new WalletManagementViewModel(_walletService, _balanceService, _dialogService, _logger);
        
        // Wait a bit for initial load
        await Task.Delay(100);
        
        // Act - Update balance through service
        await _balanceService.UpdateBalancesAsync(testAddress, updatedTrx, updatedUsdt, isManual: true);
        
        // Wait a bit for event processing
        await Task.Delay(100);

        // Assert
        Assert.Equal(updatedTrx, viewModel.TrxBalance);
        Assert.Equal(updatedUsdt, viewModel.UsdtBalance);
        
        // Cleanup
        viewModel.Dispose();
    }

    public void Dispose()
    {
        _serviceProvider?.Dispose();
    }
}
