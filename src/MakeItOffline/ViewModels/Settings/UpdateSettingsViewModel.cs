using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia.Controls.ApplicationLifetimes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Common;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.ViewModels.Settings;

/// <summary>
/// ViewModel for update settings panel (yt-dlp and Make-It-Offline self-updates).
/// </summary>
public partial class UpdateSettingsViewModel : ViewModelBase
{
    private readonly IUpdateService _updateService;
    private readonly IAppUpdateService? _appUpdateService;
    private readonly INotificationService _notificationService;
    private readonly SettingsService _settingsService;
    private readonly ILoggerService _logger;
    private readonly AppSettings _appSettings;
    private AppUpdateCheckResult? _latestAppCheckResult;

    #region yt-dlp Observable Properties

    /// <summary>
    /// Check for yt-dlp updates on application startup
    /// </summary>
    [ObservableProperty]
    private bool _checkForUpdatesOnStartup = true;

    /// <summary>
    /// Automatically update yt-dlp when an update is available
    /// </summary>
    [ObservableProperty]
    private bool _autoUpdateYtDlp;

    /// <summary>
    /// Currently installed yt-dlp version
    /// </summary>
    [ObservableProperty]
    private string _installedYtDlpVersion = "Unknown";

    /// <summary>
    /// Latest available yt-dlp version
    /// </summary>
    [ObservableProperty]
    private string _latestYtDlpVersion = "Unknown";

    /// <summary>
    /// Whether a yt-dlp update is available
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UpdateButtonText))]
    [NotifyPropertyChangedFor(nameof(VersionStatusText))]
    private bool _ytDlpUpdateAvailable;

    /// <summary>
    /// Whether we're currently checking for yt-dlp updates
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    [NotifyCanExecuteChangedFor(nameof(CheckForUpdatesCommand))]
    [NotifyCanExecuteChangedFor(nameof(UpdateYtDlpCommand))]
    private bool _isCheckingForUpdates;

    /// <summary>
    /// Whether we're currently updating yt-dlp
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    [NotifyCanExecuteChangedFor(nameof(CheckForUpdatesCommand))]
    [NotifyCanExecuteChangedFor(nameof(UpdateYtDlpCommand))]
    private bool _isUpdatingYtDlp;

    /// <summary>
    /// yt-dlp update progress (0-100)
    /// </summary>
    [ObservableProperty]
    private double _updateProgress;

    /// <summary>
    /// Last yt-dlp update check time
    /// </summary>
    [ObservableProperty]
    private string _lastUpdateCheckText = "Never";

    /// <summary>
    /// Status message for the yt-dlp update process
    /// </summary>
    [ObservableProperty]
    private string _statusMessage = string.Empty;

    /// <summary>
    /// Whether we're not performing any yt-dlp update operation
    /// </summary>
    public bool IsNotBusy => !IsCheckingForUpdates && !IsUpdatingYtDlp;

    /// <summary>
    /// Text for the yt-dlp update button
    /// </summary>
    public string UpdateButtonText => YtDlpUpdateAvailable ? "Update Now" : "Up to Date";

    /// <summary>
    /// Version status text for yt-dlp
    /// </summary>
    public string VersionStatusText
    {
        get
        {
            if (YtDlpUpdateAvailable)
            {
                return $"Update available: {LatestYtDlpVersion}";
            }
            return InstalledYtDlpVersion == "Unknown" ? "Version check needed" : "You're up to date";
        }
    }

    #endregion

    #region Application Self-Update Observable Properties

    /// <summary>
    /// Application version
    /// </summary>
    [ObservableProperty]
    private string _appVersion = "Unknown";

    /// <summary>
    /// Latest known application version
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AppVersionStatusText))]
    private string _latestAppVersion = "Unknown";

    /// <summary>
    /// Last time an application update check ran
    /// </summary>
    [ObservableProperty]
    private string _lastAppUpdateCheckText = "Never";

    /// <summary>
    /// Check for Make-It-Offline application updates on startup
    /// </summary>
    [ObservableProperty]
    private bool _checkForAppUpdatesOnStartup = true;

    /// <summary>
    /// Include beta/prerelease builds when checking for application updates
    /// </summary>
    [ObservableProperty]
    private bool _includePrereleases = true;

    /// <summary>
    /// Whether an application update is available to download
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AppVersionStatusText))]
    private bool _appUpdateAvailable;

    /// <summary>
    /// Whether a verified application update is staged and ready to apply on restart
    /// </summary>
    [ObservableProperty]
    private bool _appUpdateReadyToRestart;

    /// <summary>
    /// Whether we're currently checking for application updates
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAppNotBusy))]
    [NotifyCanExecuteChangedFor(nameof(CheckForAppUpdatesCommand))]
    [NotifyCanExecuteChangedFor(nameof(DownloadAppUpdateCommand))]
    private bool _isCheckingAppUpdate;

    /// <summary>
    /// Whether we're currently downloading/verifying/extracting an application update
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAppNotBusy))]
    [NotifyCanExecuteChangedFor(nameof(CheckForAppUpdatesCommand))]
    [NotifyCanExecuteChangedFor(nameof(DownloadAppUpdateCommand))]
    private bool _isDownloadingAppUpdate;

    /// <summary>
    /// Application update download/extract progress (0-100)
    /// </summary>
    [ObservableProperty]
    private double _appUpdateProgress;

    /// <summary>
    /// Status text for the application update workflow
    /// </summary>
    [ObservableProperty]
    private string _appUpdateStatusMessage = string.Empty;

    /// <summary>
    /// Release page URL for the latest discovered release
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAppReleasePageUrl))]
    private string? _appReleasePageUrl;

    public bool HasAppReleasePageUrl => !string.IsNullOrWhiteSpace(AppReleasePageUrl);

    public bool IsAppNotBusy => !IsCheckingAppUpdate && !IsDownloadingAppUpdate;

    public string AppVersionStatusText => AppUpdateAvailable
        ? $"Update available: {LatestAppVersion}"
        : "You're up to date";

    #endregion

    #region Constructors

    public UpdateSettingsViewModel(
        IUpdateService updateService,
        INotificationService notificationService,
        SettingsService settingsService,
        AppSettings appSettings,
        ILoggerService logger,
        IAppUpdateService? appUpdateService = null)
    {
        _updateService = updateService;
        _appUpdateService = appUpdateService;
        _notificationService = notificationService;
        _settingsService = settingsService;
        _appSettings = appSettings;
        _logger = logger;

        LoadSettings();
    }

    /// <summary>
    /// Parameterless constructor for design-time
    /// </summary>
    public UpdateSettingsViewModel()
    {
        _updateService = null!;
        _appUpdateService = null;
        _notificationService = null!;
        _settingsService = null!;
        _appSettings = new AppSettings();
        _logger = null!;
    }

    #endregion

    #region Commands

    /// <summary>
    /// Check for yt-dlp updates
    /// </summary>
    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private async Task CheckForUpdatesAsync()
    {
        try
        {
            IsCheckingForUpdates = true;
            StatusMessage = "Checking for updates...";
            _logger?.LogInformation("Checking for yt-dlp updates");

            var result = await _updateService.CheckYtDlpUpdateAsync();

            if (!result.Success)
            {
                StatusMessage = result.ErrorMessage ?? "Failed to check for updates";
                _logger?.LogWarning("yt-dlp update check failed: {Error}", result.ErrorMessage);
                _notificationService?.ShowWarning("Update Check Failed", result.ErrorMessage ?? "Could not check for updates");
                return;
            }

            InstalledYtDlpVersion = result.CurrentVersion ?? "Unknown";
            LatestYtDlpVersion = result.LatestVersion ?? "Unknown";
            YtDlpUpdateAvailable = result.UpdateAvailable;

            _appSettings.Update.LastYtDlpUpdateCheck = DateTime.Now;
            UpdateLastCheckText();

            if (result.UpdateAvailable)
            {
                StatusMessage = $"Update available: {result.LatestVersion}";
                _logger?.LogInformation("yt-dlp update available: {CurrentVersion} -> {LatestVersion}",
                    result.CurrentVersion, result.LatestVersion);
            }
            else
            {
                StatusMessage = "You're up to date!";
                _logger?.LogInformation("yt-dlp is up to date: {Version}", result.CurrentVersion);
            }

            await SaveSettings();
        }
        catch (Exception ex)
        {
            StatusMessage = "Error checking for updates";
            _logger?.LogError(ex, "Error checking for yt-dlp updates");
            _notificationService?.ShowError("Update Check Error", ex.Message);
        }
        finally
        {
            IsCheckingForUpdates = false;
        }
    }

    /// <summary>
    /// Update yt-dlp to the latest version
    /// </summary>
    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private async Task UpdateYtDlpAsync()
    {
        try
        {
            IsUpdatingYtDlp = true;
            UpdateProgress = 0;
            StatusMessage = "Updating yt-dlp...";
            _logger?.LogInformation("Starting yt-dlp update");

            using var progress = new OperationProgress<double>(p => UpdateProgress = p);
            var success = await _updateService.UpdateYtDlpAsync(progress);

            if (success)
            {
                StatusMessage = "Update completed successfully!";
                _logger?.LogInformation("yt-dlp update completed successfully");
                _notificationService?.ShowSuccess("Update Complete", "yt-dlp has been updated successfully");

                await CheckForUpdatesAsync();
            }
            else
            {
                StatusMessage = "Update failed. See the update output in Queue → Terminal.";
                _logger?.LogError("yt-dlp update failed");
                UpdateService.ShowUpdateFailure(_notificationService, _updateService);
            }
        }
        catch (Exception ex)
        {
            StatusMessage = "Error during update";
            _logger?.LogError(ex, "Error updating yt-dlp");
            _notificationService?.ShowError("Update Error", ex.Message);
        }
        finally
        {
            IsUpdatingYtDlp = false;
            UpdateProgress = 0;
        }
    }

    /// <summary>
    /// Check GitHub Releases for a newer Make-It-Offline version
    /// </summary>
    [RelayCommand(CanExecute = nameof(IsAppNotBusy))]
    private async Task CheckForAppUpdatesAsync()
    {
        if (_appUpdateService == null)
        {
            AppUpdateStatusMessage = "Application update service is not configured.";
            return;
        }

        try
        {
            IsCheckingAppUpdate = true;
            AppUpdateStatusMessage = "Checking for Make-It-Offline updates...";
            _appSettings.Update.IncludePrereleases = IncludePrereleases;

            var result = await _appUpdateService.CheckForUpdatesAsync();
            _latestAppCheckResult = result;

            if (!result.Success)
            {
                AppUpdateStatusMessage = result.ErrorMessage ?? "Failed to check for application updates.";
                _logger?.LogWarning("App update check failed: {Error}", AppUpdateStatusMessage);
                _notificationService?.ShowWarning("App Update Check Failed", AppUpdateStatusMessage);
                return;
            }

            AppVersion = result.CurrentVersion ?? AppVersion;
            LatestAppVersion = result.LatestVersion ?? AppVersion;
            AppReleasePageUrl = result.ReleasePageUrl;
            _appSettings.Update.LastAppUpdateCheck = DateTime.Now;
            UpdateLastAppCheckText();

            if (_appUpdateService.StagedUpdate != null &&
                string.Equals(_appUpdateService.StagedUpdate.Version, result.LatestVersion, StringComparison.OrdinalIgnoreCase))
            {
                AppUpdateAvailable = false;
                AppUpdateReadyToRestart = true;
                AppUpdateStatusMessage = $"Version {result.LatestVersion} is verified and ready to install.";
            }
            else if (result.UpdateAvailable)
            {
                AppUpdateAvailable = result.CanDownloadInApp;
                AppUpdateReadyToRestart = false;
                AppUpdateStatusMessage = result.CanDownloadInApp
                    ? $"Update available: {result.LatestVersion}"
                    : $"Update {result.LatestVersion} is available on GitHub (no automatic package for this platform).";
            }
            else
            {
                AppUpdateAvailable = false;
                AppUpdateReadyToRestart = false;
                AppUpdateStatusMessage = "You're running the latest version!";
            }

            await SaveSettings();
        }
        catch (Exception ex)
        {
            AppUpdateStatusMessage = "Error checking for application updates.";
            _logger?.LogError(ex, "Error checking for application updates");
            _notificationService?.ShowError("App Update Check Error", ex.Message);
        }
        finally
        {
            IsCheckingAppUpdate = false;
        }
    }

    /// <summary>
    /// Download, verify SHA-256 checksum, and stage the application update
    /// </summary>
    [RelayCommand(CanExecute = nameof(IsAppNotBusy))]
    private async Task DownloadAppUpdateAsync()
    {
        if (_appUpdateService == null)
        {
            AppUpdateStatusMessage = "Application update service is not configured.";
            return;
        }

        if (_latestAppCheckResult == null || !_latestAppCheckResult.UpdateAvailable)
        {
            await CheckForAppUpdatesAsync();
            if (_latestAppCheckResult == null || !_latestAppCheckResult.UpdateAvailable)
                return;
        }

        try
        {
            IsDownloadingAppUpdate = true;
            AppUpdateProgress = 0;
            AppUpdateStatusMessage = $"Downloading {_latestAppCheckResult.LatestVersion}...";

            using var progress = new OperationProgress<AppUpdateDownloadProgress>(p =>
            {
                AppUpdateProgress = p.Percentage;
                AppUpdateStatusMessage = $"{p.Stage} ({p.Percentage:F0}%)";
            });

            var staged = await _appUpdateService.DownloadAndStageUpdateAsync(_latestAppCheckResult, progress);
            if (staged != null)
            {
                AppUpdateAvailable = false;
                AppUpdateReadyToRestart = true;
                AppUpdateStatusMessage = $"Version {staged.Version} verified and ready. Restart to finish updating.";
                _notificationService?.ShowSuccess("Update Ready", $"Make-It-Offline {staged.Version} is ready to install.");
            }
            else
            {
                AppUpdateStatusMessage = _appUpdateService.LastErrorMessage ?? "Update failed. See Queue → Terminal for output.";
                AppUpdateService.ShowAppUpdateFailure(_notificationService, _appUpdateService);
            }
        }
        catch (Exception ex)
        {
            AppUpdateStatusMessage = $"Error downloading update: {ex.Message}";
            _logger?.LogError(ex, "Error downloading application update");
            AppUpdateService.ShowAppUpdateFailure(_notificationService, _appUpdateService, ex.Message);
        }
        finally
        {
            IsDownloadingAppUpdate = false;
        }
    }

    /// <summary>
    /// Launch staged updater and shut down the current process
    /// </summary>
    [RelayCommand]
    private void RestartAndApplyAppUpdate()
    {
        if (_appUpdateService?.StagedUpdate is not { } staged)
        {
            AppUpdateStatusMessage = "No staged update is ready to install.";
            AppUpdateReadyToRestart = false;
            return;
        }

        if (global::Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            if (!_appUpdateService.LaunchUpdateAndShutdown(staged, () => desktop.Shutdown(), out var error))
            {
                AppUpdateStatusMessage = error ?? "Could not launch the updater.";
                AppUpdateService.ShowAppUpdateFailure(_notificationService, _appUpdateService, AppUpdateStatusMessage);
            }
        }
    }

    /// <summary>
    /// Open the GitHub release page in the default browser
    /// </summary>
    [RelayCommand]
    private void OpenAppReleasePage()
    {
        var url = AppUpdateService.IsSafeReleaseUrl(AppReleasePageUrl)
            ? AppReleasePageUrl!
            : "https://github.com/Hamza-Labs-Core/Make-It-Offline/releases";

        try
        {
            SystemShell.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            _logger?.LogWarning("Failed to open release page {Url}: {Error}", url, ex.Message);
        }
    }

    /// <summary>
    /// Save current settings
    /// </summary>
    [RelayCommand]
    private async Task SaveSettings()
    {
        try
        {
            _logger?.LogDebug("Saving update settings");

            _appSettings.Update.CheckForUpdatesOnStartup = CheckForUpdatesOnStartup;
            _appSettings.Update.AutoUpdateYtDlp = AutoUpdateYtDlp;
            _appSettings.Update.InstalledYtDlpVersion = InstalledYtDlpVersion == "Unknown" ? null : InstalledYtDlpVersion;
            _appSettings.Update.LatestYtDlpVersion = LatestYtDlpVersion == "Unknown" ? null : LatestYtDlpVersion;
            _appSettings.Update.CheckForAppUpdatesOnStartup = CheckForAppUpdatesOnStartup;
            _appSettings.Update.IncludePrereleases = IncludePrereleases;
            _appSettings.Update.LatestAppVersion = LatestAppVersion == "Unknown" ? null : LatestAppVersion;

            if (_settingsService != null)
            {
                await _settingsService.SaveSettingsAsync(_appSettings);
            }

            _logger?.LogInformation("Update settings saved");
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to save update settings");
        }
    }

    #endregion

    #region Private Methods

    private async void LoadSettings()
    {
        try
        {
            _logger?.LogDebug("Loading update settings");

            CheckForUpdatesOnStartup = _appSettings.Update.CheckForUpdatesOnStartup;
            AutoUpdateYtDlp = _appSettings.Update.AutoUpdateYtDlp;
            InstalledYtDlpVersion = _appSettings.Update.InstalledYtDlpVersion ?? "Unknown";
            LatestYtDlpVersion = _appSettings.Update.LatestYtDlpVersion ?? "Unknown";

            CheckForAppUpdatesOnStartup = _appSettings.Update.CheckForAppUpdatesOnStartup;
            IncludePrereleases = _appSettings.Update.IncludePrereleases;
            AppVersion = _appUpdateService?.GetCurrentVersion() ?? _updateService?.GetAppVersion() ?? "Unknown";
            LatestAppVersion = _appSettings.Update.LatestAppVersion ?? AppVersion;

            UpdateLastCheckText();
            UpdateLastAppCheckText();

            if (_appUpdateService?.StagedUpdate is { } staged)
            {
                AppUpdateAvailable = false;
                AppUpdateReadyToRestart = true;
                AppUpdateStatusMessage = $"Version {staged.Version} is verified and ready to install.";
            }

            if (!string.IsNullOrEmpty(_appSettings.Update.InstalledYtDlpVersion) &&
                !string.IsNullOrEmpty(_appSettings.Update.LatestYtDlpVersion))
            {
                YtDlpUpdateAvailable = string.Compare(
                    _appSettings.Update.InstalledYtDlpVersion.TrimStart('v', 'V'),
                    _appSettings.Update.LatestYtDlpVersion.TrimStart('v', 'V'),
                    StringComparison.OrdinalIgnoreCase) < 0;
            }

            if (InstalledYtDlpVersion == "Unknown" && _updateService != null)
            {
                var version = await _updateService.GetInstalledYtDlpVersionAsync();
                if (!string.IsNullOrEmpty(version))
                {
                    InstalledYtDlpVersion = version;
                    _appSettings.Update.InstalledYtDlpVersion = version;
                }
            }

            _logger?.LogDebug("Update settings loaded: CheckOnStartup={CheckOnStartup}, AutoUpdate={AutoUpdate}, AppCheckOnStartup={AppCheckOnStartup}",
                CheckForUpdatesOnStartup, AutoUpdateYtDlp, CheckForAppUpdatesOnStartup);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to load update settings");
        }
    }

    private void UpdateLastCheckText()
    {
        LastUpdateCheckText = FormatRelativeCheckTime(_appSettings.Update.LastYtDlpUpdateCheck);
    }

    private void UpdateLastAppCheckText()
    {
        LastAppUpdateCheckText = FormatRelativeCheckTime(_appSettings.Update.LastAppUpdateCheck);
    }

    private static string FormatRelativeCheckTime(DateTime? timestamp)
    {
        if (!timestamp.HasValue)
            return "Never";

        var elapsed = DateTime.Now - timestamp.Value;
        if (elapsed.TotalMinutes < 1)
            return "Just now";
        if (elapsed.TotalHours < 1)
            return $"{(int)elapsed.TotalMinutes} minutes ago";
        if (elapsed.TotalDays < 1)
            return $"{(int)elapsed.TotalHours} hours ago";
        return timestamp.Value.ToString("g");
    }

    #endregion
}
