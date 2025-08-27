#nullable enable
using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using TronColdWallet.Models;
using TronColdWallet.Services;
using TronColdWallet.ViewModels;
using Xunit;

namespace TronColdWallet.Tests;

/// <summary>
/// Debug test specifically for Create Wallet button functionality.
/// </summary>
public class CreateWalletButtonDebugTest
{
    private readonly ServiceProvider _serviceProvider;
    private readonly Mock<ILogger<MainWindowViewModel>> _mockLogger;
    private readonly Mock<IDialogService> _mockDialogService;
    private readonly Mock<IWalletService> _mockWalletService;

    public CreateWalletButtonDebugTest()
    {
        _mockLogger = new Mock<ILogger<MainWindowViewModel>>();
        _mockDialogService = new Mock<IDialogService>();
        _mockWalletService = new Mock<IWalletService>();

        var services = new ServiceCollection();
        SetupServices(services);
        _serviceProvider = services.BuildServiceProvider();
    }

    private void SetupServices(ServiceCollection services)
    {
        // Register mocked services
        services.AddSingleton(_mockDialogService.Object);
        services.AddSingleton(_mockWalletService.Object);
        services.AddSingleton(_mockLogger.Object);

        // Register ViewModels
        services.AddTransient<WalletManagementViewModel>();
        services.AddTransient<TransactionViewModel>();
        services.AddTransient<SettingsViewModel>();

        // Mock logger for other ViewModels
        services.AddSingleton<ILogger<WalletManagementViewModel>>(new Mock<ILogger<WalletManagementViewModel>>().Object);
        services.AddSingleton<ILogger<TransactionViewModel>>(new Mock<ILogger<TransactionViewModel>>().Object);
        services.AddSingleton<ILogger<SettingsViewModel>>(new Mock<ILogger<SettingsViewModel>>().Object);
    }

    [Fact]
    public void CreateWalletButton_WhenNoWallet_ShouldBeEnabled()
    {
        // Arrange
        _mockWalletService.Setup(w => w.HasWalletAsync()).ReturnsAsync(false);
        _mockWalletService.Setup(w => w.IsWalletUnlockedAsync()).ReturnsAsync(false);
        
        var viewModel = new MainWindowViewModel(_mockWalletService.Object, _mockDialogService.Object, _mockLogger.Object, _serviceProvider);
        
        // Simulate no wallet state
        viewModel.HasWallet = false;

        // Act & Assert
        Assert.True(viewModel.CreateWalletCommand.CanExecute(null));
        Assert.False(viewModel.HasWallet);
    }

    [Fact]
    public void CreateWalletButton_WhenWalletExists_ShouldBeDisabled()
    {
        // Arrange
        _mockWalletService.Setup(w => w.HasWalletAsync()).ReturnsAsync(true);
        _mockWalletService.Setup(w => w.IsWalletUnlockedAsync()).ReturnsAsync(false);
        
        var viewModel = new MainWindowViewModel(_mockWalletService.Object, _mockDialogService.Object, _mockLogger.Object, _serviceProvider);
        
        // Simulate wallet exists state
        viewModel.HasWallet = true;

        // Act & Assert
        Assert.False(viewModel.CreateWalletCommand.CanExecute(null));
        Assert.True(viewModel.HasWallet);
    }

    [Fact]
    public async Task CreateWalletCommand_Execute_CallsDialogService()
    {
        // Arrange
        _mockWalletService.Setup(w => w.HasWalletAsync()).ReturnsAsync(false);
        _mockWalletService.Setup(w => w.IsWalletUnlockedAsync()).ReturnsAsync(false);
        
        var viewModel = new MainWindowViewModel(_mockWalletService.Object, _mockDialogService.Object, _mockLogger.Object, _serviceProvider);
        viewModel.HasWallet = false;

        _mockDialogService.Setup(d => d.ShowWalletCreationDialogAsync())
            .ReturnsAsync(new WalletCreationResult { Success = false });

        // Act
        viewModel.CreateWalletCommand.Execute(null);

        // Allow async operation to complete
        await Task.Delay(100);

        // Assert
        _mockDialogService.Verify(d => d.ShowWalletCreationDialogAsync(), Times.Once);
    }

    [Fact]
    public async Task CreateWalletCommand_Execute_WithSuccessfulCreation_UpdatesState()
    {
        // Arrange
        _mockWalletService.Setup(w => w.HasWalletAsync()).ReturnsAsync(false);
        _mockWalletService.Setup(w => w.IsWalletUnlockedAsync()).ReturnsAsync(false);
        
        var viewModel = new MainWindowViewModel(_mockWalletService.Object, _mockDialogService.Object, _mockLogger.Object, _serviceProvider);
        viewModel.HasWallet = false;

        _mockDialogService.Setup(d => d.ShowWalletCreationDialogAsync())
            .ReturnsAsync(new WalletCreationResult { Success = true, WalletName = "Test Wallet" });
        
        _mockDialogService.Setup(d => d.ShowSuccessAsync(It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Act
        viewModel.CreateWalletCommand.Execute(null);

        // Allow async operation to complete
        await Task.Delay(200);

        // Assert
        _mockDialogService.Verify(d => d.ShowWalletCreationDialogAsync(), Times.Once);
        _mockDialogService.Verify(d => d.ShowSuccessAsync("Wallet Created", It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public void CreateWalletCommand_Execute_WhenDisabled_DoesNotExecute()
    {
        // Arrange
        _mockWalletService.Setup(w => w.HasWalletAsync()).ReturnsAsync(true);
        _mockWalletService.Setup(w => w.IsWalletUnlockedAsync()).ReturnsAsync(false);
        
        var viewModel = new MainWindowViewModel(_mockWalletService.Object, _mockDialogService.Object, _mockLogger.Object, _serviceProvider);
        viewModel.HasWallet = true; // Wallet exists, so button should be disabled

        // Act
        var canExecute = viewModel.CreateWalletCommand.CanExecute(null);
        
        // Try to execute anyway (this should not call the dialog)
        if (canExecute)
        {
            viewModel.CreateWalletCommand.Execute(null);
        }

        // Assert
        Assert.False(canExecute);
        _mockDialogService.Verify(d => d.ShowWalletCreationDialogAsync(), Times.Never);
    }

    [Fact]
    public void CommandStateRefresh_WhenHasWalletChanges_UpdatesCreateWalletCommand()
    {
        // Arrange
        var viewModel = new MainWindowViewModel(_mockWalletService.Object, _mockDialogService.Object, _mockLogger.Object, _serviceProvider);
        
        // Initially no wallet
        viewModel.HasWallet = false;
        var initialCanExecute = viewModel.CreateWalletCommand.CanExecute(null);
        
        // Act - Change to has wallet
        viewModel.HasWallet = true;
        var afterChangeCanExecute = viewModel.CreateWalletCommand.CanExecute(null);

        // Assert
        Assert.True(initialCanExecute);
        Assert.False(afterChangeCanExecute);
    }

    public void Dispose()
    {
        _serviceProvider?.Dispose();
    }
}
