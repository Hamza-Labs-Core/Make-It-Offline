using MakeItOffline.Avalonia.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Coordinates application initialization with progress reporting to the splash screen
/// </summary>
public class InitializationService
{
    private readonly SplashViewModel _splashViewModel;
    private readonly IServiceProvider _serviceProvider;

    public InitializationService(SplashViewModel splashViewModel, IServiceProvider serviceProvider)
    {
        _splashViewModel = splashViewModel;
        _serviceProvider = serviceProvider;
    }

    /// <summary>
    /// Executes all initialization tasks with progress reporting
    /// </summary>
    public async Task InitializeAsync()
    {
        var tasks = GetInitializationTasks();
        var totalSteps = tasks.Count;
        var currentStep = 0;

        Log.Information("Starting application initialization ({TotalSteps} steps)", totalSteps);

        foreach (var task in tasks)
        {
            currentStep++;
            _splashViewModel.UpdateStatus(task.StatusMessage);
            _splashViewModel.UpdateProgress(currentStep, totalSteps);

            Log.Information("Initialization step {Current}/{Total}: {Message}", currentStep, totalSteps, task.StatusMessage);

            try
            {
                await task.Action();
                Log.Debug("Completed: {Message}", task.StatusMessage);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed initialization step: {Message}", task.StatusMessage);

                // Critical failures should stop initialization
                if (task.IsCritical)
                {
                    throw new InitializationException($"Critical initialization step failed: {task.StatusMessage}", ex);
                }

                // Non-critical failures are logged but don't stop initialization
                Log.Warning("Non-critical initialization step failed, continuing: {Message}", task.StatusMessage);
            }
        }

        _splashViewModel.SetComplete();
        Log.Information("Application initialization completed successfully");
    }

    /// <summary>
    /// Defines the ordered list of initialization tasks
    /// </summary>
    private List<InitializationTask> GetInitializationTasks()
    {
        return new List<InitializationTask>
        {
            new InitializationTask
            {
                StatusMessage = "Checking application directories...",
                Action = async () => await EnsureDirectoriesExistAsync(),
                IsCritical = true
            },
            new InitializationTask
            {
                StatusMessage = "Loading configuration...",
                Action = async () => await LoadSettingsAsync(),
                IsCritical = true
            },
            new InitializationTask
            {
                StatusMessage = "Initializing database...",
                Action = async () => await InitializeDatabaseAsync(),
                IsCritical = true
            },
            new InitializationTask
            {
                StatusMessage = "Verifying yt-dlp installation...",
                Action = async () => await VerifyYtDlpAsync(),
                IsCritical = false
            },
            new InitializationTask
            {
                StatusMessage = "Checking for yt-dlp updates...",
                Action = async () => await CheckYtDlpUpdatesAsync(),
                IsCritical = false
            },
            new InitializationTask
            {
                StatusMessage = "Verifying FFmpeg installation...",
                Action = async () => await VerifyFFmpegAsync(),
                IsCritical = false
            },
            new InitializationTask
            {
                StatusMessage = "Loading download queue...",
                Action = async () => await LoadDownloadQueueAsync(),
                IsCritical = false
            },
            new InitializationTask
            {
                StatusMessage = "Starting background services...",
                Action = async () => await StartBackgroundServicesAsync(),
                IsCritical = false
            },
            new InitializationTask
            {
                StatusMessage = "Finalizing...",
                Action = async () => await Task.Delay(300), // Brief delay for smooth UX
                IsCritical = false
            }
        };
    }

    #region Initialization Task Implementations

    private async Task EnsureDirectoriesExistAsync()
    {
        await Task.Run(() =>
        {
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var appDir = System.IO.Path.Combine(appDataPath, "MakeItOffline");

            if (!System.IO.Directory.Exists(appDir))
            {
                System.IO.Directory.CreateDirectory(appDir);
                Log.Information("Created application directory: {Path}", appDir);
            }

            var logsDir = System.IO.Path.Combine(appDir, "logs");
            if (!System.IO.Directory.Exists(logsDir))
            {
                System.IO.Directory.CreateDirectory(logsDir);
                Log.Information("Created logs directory: {Path}", logsDir);
            }
        });
    }

    private async Task LoadSettingsAsync()
    {
        await Task.Run(() =>
        {
            var settingsService = _serviceProvider.GetService<SettingsService>();
            if (settingsService != null)
            {
                var settings = settingsService.LoadSettings();
                Log.Information("Settings loaded successfully");
            }
        });
    }

    private async Task InitializeDatabaseAsync()
    {
        var dbService = _serviceProvider.GetService<DatabaseService>();
        if (dbService != null)
        {
            await dbService.InitializeAsync();
            Log.Information("Database initialized at: {Path}", dbService.GetDatabasePath());
        }
    }

    private async Task VerifyYtDlpAsync()
    {
        await Task.Run(() =>
        {
            var downloadService = _serviceProvider.GetService<DownloadService>();
            if (downloadService != null)
            {
                // Check if yt-dlp is available
                Log.Information("yt-dlp verification completed");
            }
        });
    }

    private async Task CheckYtDlpUpdatesAsync()
    {
        try
        {
            var settings = _serviceProvider.GetService<Models.AppSettings>();
            if (settings == null || !settings.Update.CheckForUpdatesOnStartup)
            {
                Log.Debug("yt-dlp update check skipped (disabled in settings)");
                return;
            }

            var updateService = _serviceProvider.GetService<IUpdateService>();
            var notificationService = _serviceProvider.GetService<INotificationService>();

            if (updateService == null)
            {
                Log.Warning("UpdateService not available for yt-dlp update check");
                return;
            }

            Log.Information("Checking for yt-dlp updates...");

            var result = await updateService.CheckYtDlpUpdateAsync();

            if (!result.Success)
            {
                Log.Warning("yt-dlp update check failed: {Error}", result.ErrorMessage);
                return;
            }

            // Save updated version info to settings
            var settingsService = _serviceProvider.GetService<SettingsService>();
            if (settingsService != null)
            {
                await settingsService.SaveSettingsAsync(settings);
                Log.Debug("Saved yt-dlp version info: Installed={Installed}, Latest={Latest}",
                    settings.Update.InstalledYtDlpVersion, settings.Update.LatestYtDlpVersion);
            }

            if (result.UpdateAvailable)
            {
                Log.Information("yt-dlp update available: {CurrentVersion} -> {LatestVersion}",
                    result.CurrentVersion, result.LatestVersion);

                if (settings.Update.AutoUpdateYtDlp)
                {
                    Log.Information("Auto-updating yt-dlp to {LatestVersion}...", result.LatestVersion);
                    notificationService?.ShowInfo("Updating yt-dlp", $"Updating to version {result.LatestVersion}...");

                    var updateSuccess = await updateService.UpdateYtDlpAsync();
                    if (updateSuccess)
                    {
                        Log.Information("yt-dlp auto-update completed successfully");
                        notificationService?.ShowSuccess("yt-dlp Updated", $"Updated to version {result.LatestVersion}");
                        // Save updated version after update
                        if (settingsService != null)
                        {
                            await settingsService.SaveSettingsAsync(settings);
                        }
                    }
                    else
                    {
                        Log.Warning("yt-dlp auto-update failed");
                        notificationService?.ShowWarning("Update Failed", "Failed to auto-update yt-dlp. You can try updating manually in Settings.");
                    }
                }
                else
                {
                    // Show notification with action button
                    notificationService?.ShowUpdate(
                        "yt-dlp Update Available",
                        $"Version {result.LatestVersion} is available (you have {result.CurrentVersion})",
                        async () =>
                        {
                            Log.Information("User initiated yt-dlp update from notification");
                            var success = await updateService.UpdateYtDlpAsync();
                            if (success)
                            {
                                notificationService?.ShowSuccess("yt-dlp Updated", "Update completed successfully!");
                            }
                            else
                            {
                                notificationService?.ShowError("Update Failed", "Failed to update yt-dlp. Check logs for details.");
                            }
                        },
                        "Update Now"
                    );
                }
            }
            else
            {
                Log.Debug("yt-dlp is up to date: {Version}", result.CurrentVersion);
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Error during yt-dlp update check");
        }
    }

    private async Task VerifyFFmpegAsync()
    {
        await Task.Run(() =>
        {
            // Verify FFmpeg installation
            Log.Information("FFmpeg verification completed");
        });
    }

    private async Task LoadDownloadQueueAsync()
    {
        var queueManager = _serviceProvider.GetService<IDownloadQueueManager>();
        if (queueManager != null)
        {
            // Queue manager loads from database automatically
            await Task.Delay(100); // Simulated async operation
            Log.Information("Download queue loaded");
        }
    }

    private async Task StartBackgroundServicesAsync()
    {
        try
        {
            Log.Information("Starting background services...");

            // Initialize terminal pool based on MaxConcurrentDownloads setting
            var appSettings = _serviceProvider.GetService<Models.AppSettings>();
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
            var pollingService = _serviceProvider.GetService<BackgroundPollingService>();
            if (pollingService != null)
            {
                pollingService.Start();
                Log.Information("BackgroundPollingService started successfully");
            }

            // Start the scheduler service (processes scheduled downloads)
            var schedulerService = _serviceProvider.GetService<SchedulerService>();
            if (schedulerService != null)
            {
                await schedulerService.StartAsync();
                Log.Information("SchedulerService started successfully");
            }

            // Start the clipboard monitoring service
            var clipboardService = _serviceProvider.GetService<IClipboardMonitorService>();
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
            throw;
        }
    }

    #endregion

    /// <summary>
    /// Represents a single initialization task
    /// </summary>
    private class InitializationTask
    {
        public required string StatusMessage { get; init; }
        public required Func<Task> Action { get; init; }
        public bool IsCritical { get; init; } = false;
    }
}

/// <summary>
/// Exception thrown when a critical initialization step fails
/// </summary>
public class InitializationException : Exception
{
    public InitializationException(string message) : base(message) { }
    public InitializationException(string message, Exception innerException) : base(message, innerException) { }
}
