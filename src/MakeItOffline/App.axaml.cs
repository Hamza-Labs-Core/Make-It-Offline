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

            // Resolve MainWindow with DI - show window first for responsive UI
            var mainWindow = ServiceProvider.GetRequiredService<MainWindow>();
            desktop.MainWindow = mainWindow;

            // Initialize database asynchronously after window is shown
            // Use Dispatcher to run async initialization without blocking UI
            global::Avalonia.Threading.Dispatcher.UIThread.Post(async () =>
            {
                await InitializeDatabaseAsync();

                // Start background services after database is ready
                await StartBackgroundServicesAsync();
            });

            // Log application start
            Log.Information("Application initialized successfully. Main window created with DI.");
        }

        base.OnFrameworkInitializationCompleted();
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

        // Register DbContext and Repositories
        services.AddScoped<MakeItOfflineDbContext>();
        services.AddScoped<IChannelRepository, ChannelRepository>();
        services.AddScoped<IPlaylistRepository, PlaylistRepository>();
        services.AddScoped<IVideoRepository, VideoRepository>();
        services.AddScoped<IDownloadQueueRepository, DownloadQueueRepository>();
        services.AddScoped<IScheduledDownloadRepository, ScheduledDownloadRepository>();
        services.AddScoped<IDownloadRuleRepository, DownloadRuleRepository>();

        // Register Import Services
        services.AddTransient<TartubeDataMapper>();
        services.AddTransient<ITartubeImportService, TartubeImportService>();
        services.AddTransient<TartubeImportCoordinator>();

        // Register other services
        services.AddSingleton<ILoggerService, LoggerService>();
        services.AddSingleton<DatabaseService>();
        services.AddSingleton<DownloadService>();
        services.AddSingleton<SettingsService>();
        services.AddSingleton<IDownloadThrottleService, DownloadThrottleService>();
        services.AddSingleton<IBatchImportService, BatchImportService>();
        services.AddSingleton<IStorageService, StorageService>();

        // Register queue manager and subscription service with interfaces
        services.AddSingleton<DownloadQueueManager>();
        services.AddSingleton<IDownloadQueueManager>(sp => sp.GetRequiredService<DownloadQueueManager>());
        services.AddSingleton<SubscriptionService>();
        services.AddSingleton<ISubscriptionService>(sp => sp.GetRequiredService<SubscriptionService>());

        // Register background/scheduler services
        services.AddSingleton<BackgroundPollingService>();
        services.AddSingleton<AutoDownloadService>();
        services.AddSingleton<IDownloadRuleService, DownloadRuleService>();
        services.AddSingleton<SchedulerService>();

        // Register ViewModels
        services.AddTransient<MainWindowViewModel>();
        services.AddTransient<ImportWizardViewModel>();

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