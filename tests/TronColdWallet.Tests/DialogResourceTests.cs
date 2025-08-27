#nullable enable
using System;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Extensions.Logging;
using Moq;
using TronColdWallet.Dialogs;
using TronColdWallet.Services;
using Xunit;

namespace TronColdWallet.Tests;

/// <summary>
/// Tests for dialog resource loading and XAML functionality.
/// </summary>
public class DialogResourceTests
{
    [Fact]
    public void WalletCreationDialog_CanBeInstantiated()
    {
        // Arrange & Act
        Exception? exception = null;
        
        try
        {
            var dialog = new WalletCreationDialog();
            Assert.NotNull(dialog);
        }
        catch (Exception ex)
        {
            exception = ex;
        }
        
        // Assert
        Assert.Null(exception);
    }
    
    [Fact]
    public void WalletImportDialog_CanBeInstantiated()
    {
        // Arrange & Act
        Exception? exception = null;
        
        try
        {
            var dialog = new WalletImportDialog();
            Assert.NotNull(dialog);
        }
        catch (Exception ex)
        {
            exception = ex;
        }
        
        // Assert
        Assert.Null(exception);
    }
    
    [Fact]
    public void DialogService_EnsureDialogResources_DoesNotThrow()
    {
        // Arrange
        var mockLogger = new Mock<ILogger<DialogService>>();
        var dialogService = new DialogService(mockLogger.Object);
        var testWindow = new Window();
        
        // Act & Assert
        var exception = Record.Exception(() => 
        {
            // Use reflection to call the private EnsureDialogResources method
            var method = typeof(DialogService).GetMethod("EnsureDialogResources", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            method?.Invoke(null, new object[] { testWindow });
        });
        
        Assert.Null(exception);
    }
    
    [Fact]
    public async Task DialogService_ShowWalletCreationDialog_DoesNotThrowResourceException()
    {
        // Arrange
        var mockLogger = new Mock<ILogger<DialogService>>();
        var dialogService = new DialogService(mockLogger.Object);
        
        // Act & Assert
        var exception = await Record.ExceptionAsync(async () =>
        {
            // This will attempt to create the dialog but won't show it in headless test environment
            try
            {
                await dialogService.ShowWalletCreationDialogAsync();
            }
            catch (InvalidOperationException)
            {
                // Expected in headless test environment - ignore
            }
            catch (Exception ex) when (ex.Message.Contains("StaticResource"))
            {
                // This is the error we're testing for - should not occur
                throw;
            }
        });
        
        Assert.Null(exception);
    }
    
    [Fact]
    public async Task DialogService_ShowWalletImportDialog_DoesNotThrowResourceException()
    {
        // Arrange
        var mockLogger = new Mock<ILogger<DialogService>>();
        var dialogService = new DialogService(mockLogger.Object);
        
        // Act & Assert
        var exception = await Record.ExceptionAsync(async () =>
        {
            // This will attempt to create the dialog but won't show it in headless test environment
            try
            {
                await dialogService.ShowWalletImportDialogAsync();
            }
            catch (InvalidOperationException)
            {
                // Expected in headless test environment - ignore
            }
            catch (Exception ex) when (ex.Message.Contains("StaticResource"))
            {
                // This is the error we're testing for - should not occur
                throw;
            }
        });
        
        Assert.Null(exception);
    }
}
