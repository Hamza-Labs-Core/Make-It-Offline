using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core;
using Avalonia.Data.Core.Plugins;
using System;
using System.Linq;
using Avalonia.Markup.Xaml;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.Services.Import;
using MakeItOffline.Avalonia.ViewModels;
using MakeItOffline.Avalonia.Views;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Extensions.Logging;

namespace MakeItOffline.Avalonia;

public partial class App : Application
{
    public static ServiceProvider? ServiceProvider { get; private set; }
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Avoid duplicate validations from both Avalonia and the CommunityToolkit.
            // More info: https://docs.avaloniaui.net/docs/guides/development-guides/data-validation#manage-validationplugins
            DisableAvaloniaDataAnnotationValidation();

            // Configure DI container
            ServiceProvider = ConfigureServices();

            // Load saved theme before showing any windows
            LoadSavedTheme();

            // Show splash screen and initialize app
            ShowSplashAndInitializeAsync(desktop);

            // Log application start
            Log.Information("Application initialized successfully. Showing splash screen.");
        }

        base.OnFrameworkInitializationCompleted();
    }

    private async void ShowSplashAndInitializeAsync(IClassicDesktopStyleApplicationLifetime desktop)
    {
        try
        {
            // Create and show splash screen
            var splashViewModel = new SplashViewModel();
            var splashWindow = new SplashWindow(splashViewModel);

            // Show splash window
            splashWindow.Show();

            // Create initialization service and run initialization
            var initService = new InitializationService(splashViewModel, ServiceProvider!);
            await initService.InitializeAsync();

            // Create main window
            var mainWindow = ServiceProvider!.GetRequiredService<MainWindow>();
            desktop.MainWindow = mainWindow;

            // Initialize theme service in the main window view model
            var themeService = ServiceProvider.GetService<IThemeService>();
            if (themeService != null && mainWindow.DataContext is ViewModels.MainWindowViewModel mainViewModel)
            {
                mainViewModel.InitializeThemeService(themeService);
            }

            // Transition from splash to main window
            await splashWindow.TransitionToMainWindowAsync(mainWindow);

            // Check if we should show welcome screen (first run)
            await CheckAndShowWelcomeScreenAsync();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Fatal error during application initialization");

            // Show error and exit
            var errorViewModel = new ViewModels.ErrorDialogViewModel(
                "Initialization Failed",
                "The application failed to initialize and must close.",
                "Please check the logs for more details.",
                ex.ToString());

            var errorDialog = new Views.ErrorDialog(errorViewModel);
            await errorDialog.ShowDialog(desktop.MainWindow!);

            Environment.Exit(1);
        }
    }

    private async System.Threading.Tasks.Task CheckAndShowWelcomeScreenAsync()
    {
        try
        {
            var settingsService = ServiceProvider?.GetService<SettingsService>();
            if (settingsService == null) return;

            var settings = settingsService.LoadSettings();

            // Show welcome screen if this is the first run
            if (!settings.HasShownWelcomeScreen)
            {
                Log.Information("First run detected, showing welcome screen");

                var logger = ServiceProvider?.GetService<ILogger<WelcomeViewModel>>();
                var welcomeViewModel = new WelcomeViewModel(settingsService, logger);
                var welcomeWindow = new WelcomeWindow(welcomeViewModel);

                // Handle welcome completed event
                welcomeViewModel.WelcomeCompleted += async (sender, args) =>
                {
                    welcomeWindow.Close();

                    if (args.ShowSetupWizard)
                    {
                        Log.Information("User requested setup wizard");
                        // TODO: Show setup wizard when implemented
                    }

                    if (args.ImportTartubeData)
                    {
                        Log.Information("User requested Tartube data import");
                        // TODO: Trigger Tartube import when implemented
                    }
                };

                welcomeWindow.Show();
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error showing welcome screen");
        }
    }

    private ServiceProvider ConfigureServices()
    {
        var services = new ServiceCollection();

        // Configure logging
        services.AddLogging(builder =>
        {
            builder.ClearProviders();
            builder.AddSerilog(Log.Logger, dispose: false);
        });

        // Load and register AppSettings (synchronous to avoid deadlock on startup)
        var settingsService = new SettingsService();
        var appSettings = settingsService.LoadSettings();
        services.AddSingleton(appSettings);

        // Register DbContext Factory for thread-safe database access
        // Each repository creates its own short-lived DbContext per operation
        services.AddDbContextFactory<MakeItOfflineDbContext>(options =>
            options.UseSqlite($"Data Source={MakeItOfflineDbContext.GetDatabasePath()}"));

        // Register Repositories as Singleton (they use DbContextFactory internally)
        services.AddSingleton<IChannelRepository, ChannelRepository>();
        services.AddSingleton<IPlaylistRepository, PlaylistRepository>();
        services.AddSingleton<IVideoRepository, VideoRepository>();
        services.AddSingleton<IDownloadQueueRepository, DownloadQueueRepository>();
        services.AddSingleton<IScheduledDownloadRepository, ScheduledDownloadRepository>();
        services.AddSingleton<IDownloadRuleRepository, DownloadRuleRepository>();
        services.AddSingleton<IFolderRepository, FolderRepository>();
        services.AddSingleton<ITagRepository, TagRepository>();
        services.AddSingleton<IProfileRepository, ProfileRepository>();
        services.AddSingleton<ISiteCredentialRepository, SiteCredentialRepository>();
        services.AddSingleton<ICollectionRepository, CollectionRepository>();

        // Register Import Services
        services.AddTransient<TartubeDataMapper>();
        services.AddTransient<ITartubeImportService, TartubeImportService>();
        services.AddTransient<TartubeImportCoordinator>();

        // Register other services
        services.AddSingleton<ILoggerService, LoggerService>();
        services.AddSingleton<DatabaseService>();
        services.AddSingleton<DownloadService>();
        services.AddSingleton<SettingsService>();
        services.AddSingleton<IThemeService, ThemeService>();
        services.AddSingleton<IDownloadThrottleService, DownloadThrottleService>();
        services.AddSingleton<IBatchImportService, BatchImportService>();
        services.AddSingleton<IStorageService, StorageService>();

        // Register queue manager and subscription service with interfaces
        services.AddSingleton<DownloadQueueManager>();
        services.AddSingleton<IDownloadQueueManager>(sp => sp.GetRequiredService<DownloadQueueManager>());
        services.AddSingleton<SubscriptionService>();
        services.AddSingleton<ISubscriptionService>(sp => sp.GetRequiredService<SubscriptionService>());

        // Register clipboard monitoring service
        services.AddSingleton<Models.ClipboardMonitorSettings>(sp =>
        {
            var settings = sp.GetRequiredService<Models.AppSettings>();
            return settings.ClipboardMonitor ?? new Models.ClipboardMonitorSettings();
        });
        services.AddSingleton<IClipboardMonitorService, ClipboardMonitorService>();

        // Register background/scheduler services
        services.AddSingleton<BackgroundPollingService>();
        services.AddSingleton<AutoDownloadService>();
        services.AddSingleton<IDownloadRuleService, DownloadRuleService>();
        services.AddSingleton<SchedulerService>();
        services.AddSingleton<BackgroundJobService>();

        // Register ViewModels
        services.AddTransient<MainWindowViewModel>();
        services.AddTransient<ImportWizardViewModel>();
        services.AddTransient<ClipboardNotificationViewModel>();

        // Register Views
        services.AddTransient<MainWindow>();

        return services.BuildServiceProvider();
    }

    private async System.Threading.Tasks.Task StartBackgroundServicesAsync()
    {
        if (ServiceProvider == null) return;

        try
        {
            Log.Information("Starting background services...");

            // Initialize terminal pool based on MaxConcurrentDownloads setting
            var appSettings = ServiceProvider.GetService<Models.AppSettings>();
            if (appSettings != null)
            {
                Services.TerminalService.Instance.InitializePool(appSettings.MaxConcurrentDownloads);
                Log.Information("Terminal pool initialized with {SlotCount} slots", appSettings.MaxConcurrentDownloads);
            }
            else
            {
                // Fallback to default of 3 if settings not available
                Services.TerminalService.Instance.InitializePool(3);
                Log.Warning("AppSettings not available, terminal pool initialized with default 3 slots");
            }

            // Start the background polling service (checks subscriptions periodically)
            var pollingService = ServiceProvider.GetService<BackgroundPollingService>();
            if (pollingService != null)
            {
                pollingService.Start();
                Log.Information("BackgroundPollingService started successfully");
            }

            // Start the scheduler service (processes scheduled downloads)
            var schedulerService = ServiceProvider.GetService<SchedulerService>();
            if (schedulerService != null)
            {
                await schedulerService.StartAsync();
                Log.Information("SchedulerService started successfully");
            }

            // Start the clipboard monitoring service
            var clipboardService = ServiceProvider.GetService<IClipboardMonitorService>();
            if (clipboardService != null)
            {
                await clipboardService.StartMonitoringAsync();
                Log.Information("ClipboardMonitorService started successfully");
            }

            Log.Information("Background services started");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to start background services");
        }
    }

    private async System.Threading.Tasks.Task InitializeDatabaseAsync()
    {
        try
        {
            Log.Information("Initializing database...");
            var dbService = new DatabaseService();
            await dbService.InitializeAsync().ConfigureAwait(false);
            Log.Information("Database initialized successfully at: {DatabasePath}", dbService.GetDatabasePath());
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to initialize database");
            
            // Show error dialog to user
            await global::Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
            {
                var viewModel = new ViewModels.ErrorDialogViewModel(
                    "Database Initialization Failed",
                    "The application database could not be initialized. Some features may not work correctly.",
                    "• Try deleting the database file and restarting\n• Check if the app has write permissions\n• Database location: " + MakeItOfflineDbContext.DatabasePath,
                    $"{ex.GetType().Name}: {ex.Message}\n\n{ex.StackTrace}");
                
                var dialog = new Views.ErrorDialog(viewModel);
                dialog.Show();
            });
        }
    }

    private void LoadSavedTheme()
    {
        try
        {
            var themeService = ServiceProvider?.GetService<IThemeService>();
            var settingsService = ServiceProvider?.GetService<SettingsService>();

            if (themeService != null && settingsService != null)
            {
                var savedTheme = settingsService.Settings.Theme;
                if (!string.IsNullOrWhiteSpace(savedTheme))
                {
                    Log.Information("Loading saved theme: {ThemeName}", savedTheme);
                    themeService.SetTheme(savedTheme);
                }
                else
                {
                    Log.Information("No saved theme found, using default (ClassicDark)");
                    themeService.SetTheme("ClassicDark");
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to load saved theme, falling back to default");
        }
    }

    private void DisableAvaloniaDataAnnotationValidation()
    {
        // Get an array of plugins to remove
        var dataValidationPluginsToRemove =
            BindingPlugins.DataValidators.OfType<DataAnnotationsValidationPlugin>().ToArray();

        // remove each entry found
        foreach (var plugin in dataValidationPluginsToRemove)
        {
            BindingPlugins.DataValidators.Remove(plugin);
        }
    }
}