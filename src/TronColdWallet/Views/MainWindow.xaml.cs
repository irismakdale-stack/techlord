#nullable enable
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TronColdWallet.ViewModels;

namespace TronColdWallet.Views;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        
        // Handle window controls
        SetupWindowControls();
    }

    private void SetupWindowControls()
    {
        // Make the window draggable
        MouseLeftButtonDown += (sender, e) => DragMove();
        
        // Handle window state changes
        StateChanged += MainWindow_StateChanged;
        
        // Handle close button
        Closing += MainWindow_Closing;
    }

    private void MainWindow_StateChanged(object? sender, EventArgs e)
    {
        // Update maximize button icon based on window state
        if (Template?.FindName("MaximizeButton", this) is FrameworkElement maxButton)
        {
            if (maxButton.FindName("MaximizeIcon") is TextBlock icon)
            {
                icon.Text = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
            }
        }
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        // Ensure wallet is locked before closing
        if (DataContext is MainWindowViewModel viewModel)
        {
            if (viewModel.IsWalletUnlocked)
            {
                var result = MessageBox.Show(
                    "Your wallet is currently unlocked. Do you want to lock it before closing?",
                    "Wallet Security",
                    MessageBoxButton.YesNoCancel,
                    MessageBoxImage.Question);

                switch (result)
                {
                    case MessageBoxResult.Yes:
                        viewModel.LockWalletCommand.Execute(null);
                        break;
                    case MessageBoxResult.Cancel:
                        e.Cancel = true;
                        return;
                }
            }
        }
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        
        // Set up window chrome for custom title bar
        var chrome = new System.Windows.Shell.WindowChrome
        {
            CaptionHeight = 40,
            CornerRadius = new CornerRadius(8),
            GlassFrameThickness = new Thickness(0),
            NonClientFrameEdges = System.Windows.Shell.NonClientFrameEdges.None,
            ResizeBorderThickness = new Thickness(8),
            UseAeroCaptionButtons = false
        };
        
        System.Windows.Shell.WindowChrome.SetWindowChrome(this, chrome);
    }
}
