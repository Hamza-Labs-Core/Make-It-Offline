using Avalonia.Controls;
using Avalonia.Interactivity;
using MakeItOffline.Avalonia.ViewModels;
using MakeItOffline.Avalonia.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MakeItOffline.Avalonia.Views;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel? _viewModel;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += OnWindowLoaded;
    }

    // Constructor for DI
    public MainWindow(MainWindowViewModel viewModel) : this()
    {
        _viewModel = viewModel;
        DataContext = viewModel;
    }

    private void OnWindowLoaded(object? sender, RoutedEventArgs e)
    {
        // Initialize clipboard monitoring if ViewModel is available
        if (_viewModel != null && App.ServiceProvider != null)
        {
            var clipboardService = App.ServiceProvider.GetService<IClipboardMonitorService>();
            var queueManager = App.ServiceProvider.GetService<IDownloadQueueManager>();
            var subscriptionService = App.ServiceProvider.GetService<ISubscriptionService>();
            var notificationLogger = App.ServiceProvider.GetService<ILogger<ClipboardNotificationViewModel>>();

            if (clipboardService != null && queueManager != null && subscriptionService != null && notificationLogger != null)
            {
                _viewModel.InitializeClipboardMonitoring(clipboardService, queueManager, subscriptionService, notificationLogger);
            }
        }
    }

    private async void ImportFromTartube_Click(object? sender, RoutedEventArgs e)
    {
        // Resolve ImportWizardViewModel from DI container
        var importViewModel = App.ServiceProvider?.GetRequiredService<ImportWizardViewModel>();

        var importWizard = new ImportWizardView
        {
            DataContext = importViewModel
        };

        // Store reference and connect background service (if MainWindowViewModel is available)
        if (_viewModel != null && importViewModel != null)
        {
            _viewModel.SetImportWizardWindow(importWizard);
            importViewModel.SetBackgroundImportService(_viewModel.GetBackgroundImportService());
        }

        await importWizard.ShowDialog(this);
    }

    private void Exit_Click(object? sender, RoutedEventArgs e)
    {
        Close();
    }

    private void About_Click(object? sender, RoutedEventArgs e)
    {
        // About dialog placeholder
    }
}
