#nullable enable
using System;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using TronColdWallet.Helpers;
using TronColdWallet.Services;
using TronColdWallet.ViewModels;
using Xunit;

namespace TronColdWallet.Tests;

/// <summary>
/// Tests for button functionality and command execution.
/// </summary>
public class ButtonFunctionalityTests
{
    private readonly Mock<ILogger<MainWindowViewModel>> _mockLogger;
    private readonly Mock<IServiceProvider> _mockServiceProvider;
    private readonly Mock<IDialogService> _mockDialogService;
    private readonly Mock<IWalletService> _mockWalletService;

    public ButtonFunctionalityTests()
    {
        _mockLogger = new Mock<ILogger<MainWindowViewModel>>();
        _mockServiceProvider = new Mock<IServiceProvider>();
        _mockDialogService = new Mock<IDialogService>();
        _mockWalletService = new Mock<IWalletService>();
    }

    [Fact]
    public void RelayCommand_CanExecute_ReturnsTrue_WhenNoCanExecuteProvided()
    {
        // Arrange
        var executed = false;
        var command = new RelayCommand(() => executed = true);

        // Act
        var canExecute = command.CanExecute(null);

        // Assert
        Assert.True(canExecute);
    }

    [Fact]
    public void RelayCommand_Execute_CallsAction()
    {
        // Arrange
        var executed = false;
        var command = new RelayCommand(() => executed = true);

        // Act
        command.Execute(null);

        // Assert
        Assert.True(executed);
    }

    [Fact]
    public void RelayCommand_CanExecute_ReturnsCorrectValue_WhenCanExecuteProvided()
    {
        // Arrange
        var canExecuteValue = false;
        var command = new RelayCommand(() => { }, () => canExecuteValue);

        // Act & Assert
        Assert.False(command.CanExecute(null));

        canExecuteValue = true;
        // Note: In real scenario, CanExecuteChanged would be raised
        Assert.True(command.CanExecute(null));
    }

    [Fact]
    public void RelayCommand_RaiseCanExecuteChanged_DoesNotThrow()
    {
        // Arrange
        var command = new RelayCommand(() => { });

        // Act & Assert
        var exception = Record.Exception(() => command.RaiseCanExecuteChanged());
        Assert.Null(exception);
    }

    [Fact]
    public void RelayCommand_Generic_CanExecute_ReturnsTrue_WhenNoCanExecuteProvided()
    {
        // Arrange
        var executed = false;
        var command = new RelayCommand<string>((param) => executed = true);

        // Act
        var canExecute = command.CanExecute("test");

        // Assert
        Assert.True(canExecute);
    }

    [Fact]
    public void RelayCommand_Generic_Execute_CallsActionWithParameter()
    {
        // Arrange
        string? receivedParam = null;
        var command = new RelayCommand<string>((param) => receivedParam = param);

        // Act
        command.Execute("test");

        // Assert
        Assert.Equal("test", receivedParam);
    }

    [Fact]
    public void MainWindowViewModel_Commands_AreNotNull()
    {
        // Arrange
        SetupMockServiceProvider();
        var viewModel = new MainWindowViewModel(_mockWalletService.Object, _mockDialogService.Object, _mockLogger.Object, _mockServiceProvider.Object);

        // Act & Assert
        Assert.NotNull(viewModel.NavigateToDashboardCommand);
        Assert.NotNull(viewModel.NavigateToWalletCommand);
        Assert.NotNull(viewModel.NavigateToTransactionCommand);
        Assert.NotNull(viewModel.NavigateToSecurityCommand);
        Assert.NotNull(viewModel.NavigateToSettingsCommand);
        Assert.NotNull(viewModel.CreateWalletCommand);
        Assert.NotNull(viewModel.LockWalletCommand);
        Assert.NotNull(viewModel.RefreshCommand);
    }

    [Fact]
    public void MainWindowViewModel_NavigateToSettingsCommand_CanExecute()
    {
        // Arrange
        SetupMockServiceProvider();
        var viewModel = new MainWindowViewModel(_mockWalletService.Object, _mockDialogService.Object, _mockLogger.Object, _mockServiceProvider.Object);

        // Act
        var canExecute = viewModel.NavigateToSettingsCommand.CanExecute(null);

        // Assert
        Assert.True(canExecute);
    }

    [Fact]
    public void MainWindowViewModel_CreateWalletCommand_CanExecute_WhenNoWallet()
    {
        // Arrange
        SetupMockServiceProvider();
        var viewModel = new MainWindowViewModel(_mockWalletService.Object, _mockDialogService.Object, _mockLogger.Object, _mockServiceProvider.Object);
        viewModel.HasWallet = false;

        // Act
        var canExecute = viewModel.CreateWalletCommand.CanExecute(null);

        // Assert
        Assert.True(canExecute);
    }

    [Fact]
    public void MainWindowViewModel_CreateWalletCommand_CannotExecute_WhenHasWallet()
    {
        // Arrange
        SetupMockServiceProvider();
        var viewModel = new MainWindowViewModel(_mockWalletService.Object, _mockDialogService.Object, _mockLogger.Object, _mockServiceProvider.Object);
        viewModel.HasWallet = true;

        // Act
        var canExecute = viewModel.CreateWalletCommand.CanExecute(null);

        // Assert
        Assert.False(canExecute);
    }

    [Fact]
    public void MainWindowViewModel_NavigateToDashboardCommand_CannotExecute_WhenNoWallet()
    {
        // Arrange
        SetupMockServiceProvider();
        var viewModel = new MainWindowViewModel(_mockWalletService.Object, _mockDialogService.Object, _mockLogger.Object, _mockServiceProvider.Object);
        viewModel.HasWallet = false;

        // Act
        var canExecute = viewModel.NavigateToDashboardCommand.CanExecute(null);

        // Assert
        Assert.False(canExecute);
    }

    [Fact]
    public void MainWindowViewModel_LockWalletCommand_CanExecute_WhenWalletUnlocked()
    {
        // Arrange
        SetupMockServiceProvider();
        var viewModel = new MainWindowViewModel(_mockWalletService.Object, _mockDialogService.Object, _mockLogger.Object, _mockServiceProvider.Object);
        viewModel.IsWalletUnlocked = true;

        // Act
        var canExecute = viewModel.LockWalletCommand.CanExecute(null);

        // Assert
        Assert.True(canExecute);
    }

    private void SetupMockServiceProvider()
    {
        _mockServiceProvider.Setup(sp => sp.GetService(typeof(IDialogService)))
            .Returns(_mockDialogService.Object);
        _mockServiceProvider.Setup(sp => sp.GetService(typeof(IWalletService)))
            .Returns(_mockWalletService.Object);
        _mockServiceProvider.Setup(sp => sp.GetService(typeof(WalletManagementViewModel)))
            .Returns(new Mock<WalletManagementViewModel>().Object);
        _mockServiceProvider.Setup(sp => sp.GetService(typeof(SettingsViewModel)))
            .Returns(new Mock<SettingsViewModel>().Object);
    }
}
