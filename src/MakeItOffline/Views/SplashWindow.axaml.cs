using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using MakeItOffline.Avalonia.ViewModels;
using System;
using System.Threading.Tasks;

namespace MakeItOffline.Avalonia.Views;

public partial class SplashWindow : Window
{
    public SplashWindow()
    {
        InitializeComponent();
#if DEBUG
        this.AttachDevTools();
#endif
    }

    public SplashWindow(SplashViewModel viewModel) : this()
    {
        DataContext = viewModel;
    }

    /// <summary>
    /// Transitions to the main window and closes the splash screen
    /// </summary>
    public async Task TransitionToMainWindowAsync(Window mainWindow)
    {
        // Close splash and show main window immediately to avoid ghost borders
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            // Hide splash first
            Hide();

            // Show main window
            mainWindow.Show();

            // Then close splash
            Close();
        });
    }
}
