using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Common;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.ViewModels.Settings;

/// <summary>
/// ViewModel for update settings panel
/// </summary>
public partial class UpdateSettingsViewModel : ViewModelBase
{
    private readonly IUpdateService _updateService;
    private readonly INotificationService _notificationService;
    private readonly SettingsService _settingsService;
    private readonly ILoggerService _logger;
    private readonly AppSettings _appSettings;

    #region Observable Properties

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
    /// Whether we're currently checking for updates
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isCheckingForUpdates;

    /// <summary>
    /// Whether we're currently updating yt-dlp
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isUpdatingYtDlp;

    /// <summary>
    /// Update progress (0-100)
    /// </summary>
    [ObservableProperty]
    private double _updateProgress;

    /// <summary>
    /// Application version
    /// </summary>
    [ObservableProperty]
    private string _appVersion = "Unknown";

    /// <summary>
    /// Last update check time
    /// </summary>
    [ObservableProperty]
    private string _lastUpdateCheckText = "Never";

    /// <summary>
    /// Status message for the update process
    /// </summary>
    [ObservableProperty]
    private string _statusMessage = string.Empty;

    /// <summary>
    /// Whether we're not performing any update operation
    /// </summary>
    public bool IsNotBusy => !IsCheckingForUpdates && !IsUpdatingYtDlp;

    /// <summary>
    /// Text for the update button
    /// </summary>
    public string UpdateButtonText => YtDlpUpdateAvailable ? "Update Now" : "Up to Date";

    /// <summary>
    /// Version status text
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

    #region Constructor

    public UpdateSettingsViewModel(
        IUpdateService updateService,
        INotificationService notificationService,
        SettingsService settingsService,
        AppSettings appSettings,
        ILoggerService logger)
    {
        _updateService = updateService;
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

            // Update last check time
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

            // Save settings
            SaveSettings();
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

                // Refresh version info
                await CheckForUpdatesAsync();
            }
            else
            {
                StatusMessage = "Update failed. Check logs for details.";
                _logger?.LogError("yt-dlp update failed");
                _notificationService?.ShowError("Update Failed", "Failed to update yt-dlp. Check logs for details.");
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
    /// Save current settings
    /// </summary>
    [RelayCommand]
    private async Task SaveSettings()
    {
        try
        {
            _logger?.LogDebug("Saving update settings");

            // Update app settings
            _appSettings.Update.CheckForUpdatesOnStartup = CheckForUpdatesOnStartup;
            _appSettings.Update.AutoUpdateYtDlp = AutoUpdateYtDlp;
            _appSettings.Update.InstalledYtDlpVersion = InstalledYtDlpVersion == "Unknown" ? null : InstalledYtDlpVersion;
            _appSettings.Update.LatestYtDlpVersion = LatestYtDlpVersion == "Unknown" ? null : LatestYtDlpVersion;

            // Save to file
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

    /// <summary>
    /// Load settings from app settings
    /// </summary>
    private async void LoadSettings()
    {
        try
        {
            _logger?.LogDebug("Loading update settings");

            // Load from app settings
            CheckForUpdatesOnStartup = _appSettings.Update.CheckForUpdatesOnStartup;
            AutoUpdateYtDlp = _appSettings.Update.AutoUpdateYtDlp;
            InstalledYtDlpVersion = _appSettings.Update.InstalledYtDlpVersion ?? "Unknown";
            LatestYtDlpVersion = _appSettings.Update.LatestYtDlpVersion ?? "Unknown";

            // Get app version
            AppVersion = _updateService?.GetAppVersion() ?? "Unknown";

            // Update last check text
            UpdateLastCheckText();

            // Check if we need to determine update availability
            if (!string.IsNullOrEmpty(_appSettings.Update.InstalledYtDlpVersion) &&
                !string.IsNullOrEmpty(_appSettings.Update.LatestYtDlpVersion))
            {
                YtDlpUpdateAvailable = string.Compare(
                    _appSettings.Update.InstalledYtDlpVersion.TrimStart('v', 'V'),
                    _appSettings.Update.LatestYtDlpVersion.TrimStart('v', 'V'),
                    StringComparison.OrdinalIgnoreCase) < 0;
            }

            // Auto-check version if unknown
            if (InstalledYtDlpVersion == "Unknown" && _updateService != null)
            {
                var version = await _updateService.GetInstalledYtDlpVersionAsync();
                if (!string.IsNullOrEmpty(version))
                {
                    InstalledYtDlpVersion = version;
                    _appSettings.Update.InstalledYtDlpVersion = version;
                }
            }

            _logger?.LogDebug("Update settings loaded: CheckOnStartup={CheckOnStartup}, AutoUpdate={AutoUpdate}",
                CheckForUpdatesOnStartup, AutoUpdateYtDlp);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to load update settings");
        }
    }

    private void UpdateLastCheckText()
    {
        if (_appSettings.Update.LastYtDlpUpdateCheck.HasValue)
        {
            var lastCheck = _appSettings.Update.LastYtDlpUpdateCheck.Value;
            var elapsed = DateTime.Now - lastCheck;

            if (elapsed.TotalMinutes < 1)
            {
                LastUpdateCheckText = "Just now";
            }
            else if (elapsed.TotalHours < 1)
            {
                LastUpdateCheckText = $"{(int)elapsed.TotalMinutes} minutes ago";
            }
            else if (elapsed.TotalDays < 1)
            {
                LastUpdateCheckText = $"{(int)elapsed.TotalHours} hours ago";
            }
            else
            {
                LastUpdateCheckText = lastCheck.ToString("g");
            }
        }
        else
        {
            LastUpdateCheckText = "Never";
        }
    }

    #endregion
}
