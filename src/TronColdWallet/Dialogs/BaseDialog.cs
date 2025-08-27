#nullable enable
using System;
using System.Windows;

namespace TronColdWallet.Dialogs;

/// <summary>
/// Base class for all application dialogs that ensures proper resource inheritance.
/// </summary>
public abstract class BaseDialog : Window
{
    protected BaseDialog()
    {
        InitializeResources();
        InitializeDialog();
    }

    /// <summary>
    /// Initializes the dialog's resource dictionaries to inherit from the application.
    /// </summary>
    private void InitializeResources()
    {
        try
        {
            // Ensure the dialog has access to application resources
            if (Application.Current?.Resources != null)
            {
                // Create a new resource dictionary that merges application resources
                var resourceDictionary = new ResourceDictionary();
                
                // Merge application resources
                resourceDictionary.MergedDictionaries.Add(Application.Current.Resources);
                
                // Merge specific style dictionaries
                var styleResources = new ResourceDictionary();
                styleResources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Styles/Colors.xaml") });
                styleResources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Styles/Typography.xaml") });
                styleResources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Styles/Buttons.xaml") });
                styleResources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Styles/TextBoxes.xaml") });
                styleResources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Styles/Controls.xaml") });
                
                resourceDictionary.MergedDictionaries.Add(styleResources);
                
                // Set the dialog's resources
                Resources = resourceDictionary;
            }
        }
        catch (Exception ex)
        {
            // Fallback: If resource loading fails, at least set basic properties
            Background = System.Windows.Media.Brushes.White;
            FontFamily = new System.Windows.Media.FontFamily("Segoe UI");
            FontSize = 14;
            
            // Log the error if possible
            System.Diagnostics.Debug.WriteLine($"Failed to load dialog resources: {ex.Message}");
        }
    }

    /// <summary>
    /// Initializes common dialog properties.
    /// </summary>
    private void InitializeDialog()
    {
        // Set common dialog properties
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        ResizeMode = ResizeMode.NoResize;
        
        // Set owner to main window if available
        if (Application.Current?.MainWindow != null && Application.Current.MainWindow != this)
        {
            Owner = Application.Current.MainWindow;
        }
    }

    /// <summary>
    /// Shows the dialog and returns the result.
    /// </summary>
    /// <returns>True if the dialog was accepted, false otherwise.</returns>
    public new bool? ShowDialog()
    {
        try
        {
            return base.ShowDialog();
        }
        catch (Exception ex)
        {
            // Handle any dialog display errors gracefully
            System.Diagnostics.Debug.WriteLine($"Error showing dialog: {ex.Message}");
            MessageBox.Show($"Error displaying dialog: {ex.Message}", "Dialog Error", 
                MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
    }
}
