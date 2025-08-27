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
/// Integration tests for button functionality across the application.
/// </summary>
public class ButtonFunctionalityIntegrationTests
{
    private readonly ServiceProvider _serviceProvider;
    private readonly Mock<ILogger<MainWindowViewModel>> _mockLogger;
    private readonly Mock<IDialogService> _mockDialogService;
    private readonly Mock<IWalletService> _mockWalletService;

    public ButtonFunctionalityIntegrationTests()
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
    public void MainWindowViewModel_AllCommands_CanBeExecuted()
    {
        // Arrange
        var viewModel = new MainWindowViewModel(_mockWalletService.Object, _mockDialogService.Object, _mockLogger.Object, _serviceProvider);

        // Act & Assert - Test that all commands can be executed without throwing exceptions
        Assert.True(viewModel.NavigateToWalletCommand.CanExecute(null));
        Assert.True(viewModel.NavigateToSettingsCommand.CanExecute(null));
        Assert.True(viewModel.RefreshCommand.CanExecute(null));

        // Test commands that depend on wallet state
        viewModel.HasWallet = false;
        Assert.True(viewModel.CreateWalletCommand.CanExecute(null));
        Assert.False(viewModel.NavigateToDashboardCommand.CanExecute(null));
        Assert.False(viewModel.NavigateToTransactionCommand.CanExecute(null));
        Assert.False(viewModel.NavigateToSecurityCommand.CanExecute(null));

        viewModel.HasWallet = true;
        Assert.False(viewModel.CreateWalletCommand.CanExecute(null));
        Assert.True(viewModel.NavigateToDashboardCommand.CanExecute(null));
        Assert.True(viewModel.NavigateToTransactionCommand.CanExecute(null));
        Assert.True(viewModel.NavigateToSecurityCommand.CanExecute(null));

        viewModel.IsWalletUnlocked = true;
        Assert.True(viewModel.LockWalletCommand.CanExecute(null));
    }

    [Fact]
    public void NavigateToWalletCommand_Execute_DoesNotThrow()
    {
        // Arrange
        var viewModel = new MainWindowViewModel(_mockWalletService.Object, _mockDialogService.Object, _mockLogger.Object, _serviceProvider);

        // Act & Assert
        var exception = Record.Exception(() => viewModel.NavigateToWalletCommand.Execute(null));
        Assert.Null(exception);
        Assert.Equal("Wallet Management", viewModel.CurrentPageTitle);
    }

    [Fact]
    public void NavigateToSettingsCommand_Execute_DoesNotThrow()
    {
        // Arrange
        var viewModel = new MainWindowViewModel(_mockWalletService.Object, _mockDialogService.Object, _mockLogger.Object, _serviceProvider);

        // Act & Assert
        var exception = Record.Exception(() => viewModel.NavigateToSettingsCommand.Execute(null));
        Assert.Null(exception);
        Assert.Equal("Settings", viewModel.CurrentPageTitle);
    }

    [Fact]
    public void NavigateToDashboardCommand_Execute_WithWallet_DoesNotThrow()
    {
        // Arrange
        var viewModel = new MainWindowViewModel(_mockWalletService.Object, _mockDialogService.Object, _mockLogger.Object, _serviceProvider);
        viewModel.HasWallet = true;

        // Act & Assert
        var exception = Record.Exception(() => viewModel.NavigateToDashboardCommand.Execute(null));
        Assert.Null(exception);
        Assert.Equal("Dashboard", viewModel.CurrentPageTitle);
    }

    [Fact]
    public void NavigateToTransactionCommand_Execute_WithWallet_DoesNotThrow()
    {
        // Arrange
        var viewModel = new MainWindowViewModel(_mockWalletService.Object, _mockDialogService.Object, _mockLogger.Object, _serviceProvider);
        viewModel.HasWallet = true;

        // Act & Assert
        var exception = Record.Exception(() => viewModel.NavigateToTransactionCommand.Execute(null));
        Assert.Null(exception);
        Assert.Equal("Transactions", viewModel.CurrentPageTitle);
    }

    [Fact]
    public void NavigateToSecurityCommand_Execute_WithWallet_DoesNotThrow()
    {
        // Arrange
        var viewModel = new MainWindowViewModel(_mockWalletService.Object, _mockDialogService.Object, _mockLogger.Object, _serviceProvider);
        viewModel.HasWallet = true;

        // Act & Assert
        var exception = Record.Exception(() => viewModel.NavigateToSecurityCommand.Execute(null));
        Assert.Null(exception);
        Assert.Equal("Security", viewModel.CurrentPageTitle);
    }

    [Fact]
    public void RefreshCommand_Execute_DoesNotThrow()
    {
        // Arrange
        var viewModel = new MainWindowViewModel(_mockWalletService.Object, _mockDialogService.Object, _mockLogger.Object, _serviceProvider);

        // Act & Assert
        var exception = Record.Exception(() => viewModel.RefreshCommand.Execute(null));
        Assert.Null(exception);
    }

    [Fact]
    public async Task CreateWalletCommand_Execute_CallsDialogService()
    {
        // Arrange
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
    public async Task LockWalletCommand_Execute_CallsWalletService()
    {
        // Arrange
        var viewModel = new MainWindowViewModel(_mockWalletService.Object, _mockDialogService.Object, _mockLogger.Object, _serviceProvider);
        viewModel.IsWalletUnlocked = true;

        // Act
        viewModel.LockWalletCommand.Execute(null);

        // Allow async operation to complete
        await Task.Delay(100);

        // Assert
        _mockWalletService.Verify(w => w.LockWalletAsync(), Times.Once);
    }

    [Fact]
    public void PropertyChanges_TriggerCommandStateRefresh()
    {
        // Arrange
        var viewModel = new MainWindowViewModel(_mockWalletService.Object, _mockDialogService.Object, _mockLogger.Object, _serviceProvider);
        var initialCanExecuteDashboard = viewModel.NavigateToDashboardCommand.CanExecute(null);
        var initialCanExecuteCreate = viewModel.CreateWalletCommand.CanExecute(null);

        // Act - Change HasWallet property
        viewModel.HasWallet = !viewModel.HasWallet;

        // Assert - Command states should have changed
        var newCanExecuteDashboard = viewModel.NavigateToDashboardCommand.CanExecute(null);
        var newCanExecuteCreate = viewModel.CreateWalletCommand.CanExecute(null);

        Assert.NotEqual(initialCanExecuteDashboard, newCanExecuteDashboard);
        Assert.NotEqual(initialCanExecuteCreate, newCanExecuteCreate);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _serviceProvider?.Dispose();
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}
