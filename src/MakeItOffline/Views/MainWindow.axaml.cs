using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.ViewModels;
using MakeItOffline.Avalonia.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MakeItOffline.Avalonia.Views;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel? _viewModel;

    private bool _quitting;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += OnWindowLoaded;
        Activated += (_, _) => UpdateForeground();
        Deactivated += (_, _) => UpdateForeground();
        KeyDown += OnWindowKeyDown;
    }

    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.K && e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            var searchBox = this.FindControl<TextBox>("GlobalSearchBox");
            if (searchBox is { IsEffectivelyVisible: true })
            {
                searchBox.Focus();
                searchBox.SelectAll();
                e.Handled = true;
                return;
            }

            // In Archival Deck and Studio layouts, GlobalSearchBox is hidden; jump to Library's SearchBox instead.
            var viewModel = DataContext as MainWindowViewModel ?? _viewModel;
            if (viewModel != null)
            {
                if (!viewModel.IsLibraryActive)
                    viewModel.NavigateToLibraryCommand.Execute(null);

                Dispatcher.UIThread.Post(() =>
                {
                    var librarySearch = this.GetVisualDescendants()
                        .OfType<TextBox>()
                        .FirstOrDefault(t => t.Name == "SearchBox" && t.IsEffectivelyVisible);
                    if (librarySearch != null)
                    {
                        librarySearch.Focus();
                        librarySearch.SelectAll();
                    }
                }, DispatcherPriority.Input);
                e.Handled = true;
            }
        }
    }

    private void CloseThemeFlyout_Click(object? sender, RoutedEventArgs e) =>
        Dispatcher.UIThread.Post(
            () => this.FindControl<Button>("ThemeSwitcherButton")?.Flyout?.Hide(),
            DispatcherPriority.Background);

    private void CloseLayoutFlyout_Click(object? sender, RoutedEventArgs e) =>
        Dispatcher.UIThread.Post(
            () => this.FindControl<Button>("LayoutSwitcherButton")?.Flyout?.Hide(),
            DispatcherPriority.Background);

    /// <summary>Whether the window is shown and focused; read from any thread by the OS notifications.</summary>
    public static bool IsInForeground => _isInForeground;

    private static volatile bool _isInForeground;

    private static TrayViewModel? Tray => App.ServiceProvider?.GetService<TrayViewModel>();

    /// <summary>Closing the window keeps the app running in the tray (for the command line's 'close').</summary>
    public bool ClosesToTray => !_quitting && Tray?.ShouldHideOnClose == true;

    private void UpdateForeground() =>
        _isInForeground = IsVisible && IsActive && WindowState != WindowState.Minimized;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == WindowStateProperty || change.Property == IsVisibleProperty)
            UpdateForeground();
        if (change.Property == WindowStateProperty && WindowState == WindowState.Minimized && Tray?.ShouldHideOnMinimize == true)
        {
            Serilog.Log.Information("Window minimised to the tray");
            Hide();
            ShowTrayNoticeOnce();
        }
    }

    /// <summary>
    /// The user closing the window (not the app quitting) hides it to the tray when Close to tray is on and there is
    /// a tray; quitting (tray menu, File → Exit, the system shutting down) always closes it.
    /// </summary>
    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (e.CloseReason == WindowCloseReason.WindowClosing && ClosesToTray)
        {
            e.Cancel = true;
            Serilog.Log.Information("Window closed to the tray; the app keeps running");
            Hide();
            ShowTrayNoticeOnce();
            return;
        }

        base.OnClosing(e);
    }

    /// <summary>The first time the window goes to the tray, a notice says the app is still running there.</summary>
    private static void ShowTrayNoticeOnce()
    {
        var settingsService = App.ServiceProvider?.GetService<SettingsService>();
        if (settingsService == null || settingsService.Settings.Window.TrayNoticeShown)
            return;
        settingsService.Settings.Window.TrayNoticeShown = true;
        settingsService.SaveSettings();
        var notice = new AppNotification
        {
            Type = NotificationType.Info,
            Title = "Still running in the tray",
            Message = "Make-It-Offline keeps downloading. Click its tray icon to show the window; Quit is in its menu.",
            AutoDismissSeconds = 15
        };
        App.ServiceProvider?.GetService<INotificationService>()?.Show(notice);
        App.ServiceProvider?.GetService<Services.DesktopNotifications.DesktopNotificationGate>()?.ShowNow(
            new Services.DesktopNotifications.DesktopNotification(Services.DesktopNotifications.AppEvent.DownloadFinished, notice.Title, notice.Message));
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

    private async void ImportFromTartube_Click(object? sender, RoutedEventArgs e) => await ShowImportWizardAsync();

    /// <summary>The Tartube import wizard, from File → Import from Tartube or the welcome screen.</summary>
    public async System.Threading.Tasks.Task ShowImportWizardAsync()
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
        // File → Exit quits, also with Close to tray on
        _quitting = true;
        Close();
    }

    private async void About_Click(object? sender, RoutedEventArgs e)
    {
        var updateService = App.ServiceProvider?.GetService<IUpdateService>();
        var settings = App.ServiceProvider?.GetService<Models.AppSettings>();

        var aboutViewModel = new AboutDialogViewModel(updateService, settings);
        var aboutDialog = new AboutDialog(aboutViewModel);

        await aboutDialog.ShowDialog(this);
    }
}
