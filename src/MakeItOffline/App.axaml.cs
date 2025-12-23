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

            // Initialize database
            InitializeDatabaseAsync().Wait();

            // Resolve MainWindow with DI
            var mainWindow = ServiceProvider.GetRequiredService<MainWindow>();
            desktop.MainWindow = mainWindow;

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

        // Load and register AppSettings
        var settingsService = new SettingsService();
        var appSettings = settingsService.LoadSettingsAsync().Result;
        services.AddSingleton(appSettings);

        // Register DbContext and Repositories
        services.AddScoped<MakeItOfflineDbContext>();
        services.AddScoped<IChannelRepository, ChannelRepository>();
        services.AddScoped<IPlaylistRepository, PlaylistRepository>();
        services.AddScoped<IVideoRepository, VideoRepository>();
        services.AddScoped<IDownloadQueueRepository, DownloadQueueRepository>();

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
        services.AddSingleton<DownloadQueueManager>();
        services.AddSingleton<SubscriptionService>();
        services.AddSingleton<BackgroundPollingService>();
        services.AddSingleton<IBatchImportService, BatchImportService>();
        services.AddSingleton<IStorageService, StorageService>();

        // Register ViewModels
        services.AddTransient<MainWindowViewModel>();
        services.AddTransient<ImportWizardViewModel>();

        // Register Views
        services.AddTransient<MainWindow>();

        return services.BuildServiceProvider();
    }

    private async System.Threading.Tasks.Task InitializeDatabaseAsync()
    {
        try
        {
            Log.Information("Initializing database...");
            var dbService = new DatabaseService();
            await dbService.InitializeAsync();
            Log.Information("Database initialized successfully at: {DatabasePath}", dbService.GetDatabasePath());
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to initialize database");
            // Log but don't crash - app can still work without persistence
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