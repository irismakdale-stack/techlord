#nullable enable
using System;
using System.Windows;
using System.Windows.Controls;
using Serilog;
using TronColdWallet.ViewModels;

namespace TronColdWallet.Views;

/// <summary>
/// Interaction logic for TransactionView.xaml
/// </summary>
public partial class TransactionView : UserControl
{
    public TransactionView()
    {
        InitializeComponent();
        this.Initialized += OnInitialized;
        this.Loaded += OnLoaded;
        this.Unloaded += OnUnloaded;
    }

    public TransactionView(TransactionViewModel viewModel) : this()
    {
        DataContext = viewModel;
    }

    private void OnInitialized(object? sender, EventArgs e)
    {
        try { Log.Information("TransactionView Initialized"); } catch { }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        try { Log.Information("TransactionView Loaded"); } catch { }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        try { Log.Information("TransactionView Unloaded"); } catch { }
    }
}
