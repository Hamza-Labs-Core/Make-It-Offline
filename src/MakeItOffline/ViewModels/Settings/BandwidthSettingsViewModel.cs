using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.ViewModels.Settings;

/// <summary>
/// ViewModel for bandwidth settings panel
/// </summary>
public partial class BandwidthSettingsViewModel : ViewModelBase
{
    private readonly ISettingsService _settingsService;
    private readonly ILoggerService _logger;
    private BandwidthSettings _settings;

    #region Observable Properties

    /// <summary>
    /// Enable bandwidth limiting
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SettingsDescription))]
    [NotifyPropertyChangedFor(nameof(SpeedDisplay))]
    private bool _limitEnabled;

    /// <summary>
    /// Bandwidth limit in KB/s
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SettingsDescription))]
    [NotifyPropertyChangedFor(nameof(SpeedDisplay))]
    private int _limitKbps = 1024;

    /// <summary>
    /// Enable time-based scheduling
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SettingsDescription))]
    [NotifyPropertyChangedFor(nameof(IsWithinSchedule))]
    [NotifyPropertyChangedFor(nameof(ScheduleStatusDisplay))]
    private bool _scheduleEnabled;

    /// <summary>
    /// Schedule start time
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SettingsDescription))]
    [NotifyPropertyChangedFor(nameof(IsWithinSchedule))]
    [NotifyPropertyChangedFor(nameof(ScheduleStatusDisplay))]
    private TimeSpan _scheduleStart;

    /// <summary>
    /// Schedule end time
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SettingsDescription))]
    [NotifyPropertyChangedFor(nameof(IsWithinSchedule))]
    [NotifyPropertyChangedFor(nameof(ScheduleStatusDisplay))]
    private TimeSpan _scheduleEnd;

    /// <summary>
    /// User-friendly speed display (e.g., "2.0 MB/s")
    /// </summary>
    public string SpeedDisplay
    {
        get
        {
            if (LimitKbps >= 1024)
            {
                var mbps = LimitKbps / 1024.0;
                return $"{mbps:F1} MB/s";
            }
            else
            {
                return $"{LimitKbps:F1} KB/s";
            }
        }
    }

    /// <summary>
    /// User-friendly description of current settings
    /// </summary>
    public string SettingsDescription
    {
        get
        {
            if (!LimitEnabled)
            {
                return "Bandwidth limiting is disabled. Downloads will use full available bandwidth.";
            }

            var description = $"Downloads limited to {SpeedDisplay}";

            if (ScheduleEnabled)
            {
                var startTime = ScheduleStart.ToString(@"hh\:mm");
                var endTime = ScheduleEnd.ToString(@"hh\:mm");
                description += $", active from {startTime} to {endTime}";

                if (ScheduleStart > ScheduleEnd)
                {
                    description += " (crosses midnight)";
                }
            }
            else
            {
                description += " at all times";
            }

            return description + ".";
        }
    }

    /// <summary>
    /// Check if current time is within schedule window
    /// </summary>
    public bool IsWithinSchedule
    {
        get
        {
            if (!ScheduleEnabled || !LimitEnabled)
            {
                return false;
            }

            var now = DateTime.Now.TimeOfDay;

            // Handle schedule that crosses midnight
            if (ScheduleStart > ScheduleEnd)
            {
                return now >= ScheduleStart || now <= ScheduleEnd;
            }
            else
            {
                return now >= ScheduleStart && now <= ScheduleEnd;
            }
        }
    }

    /// <summary>
    /// Display status of whether we're within schedule
    /// </summary>
    public string ScheduleStatusDisplay
    {
        get
        {
            if (IsWithinSchedule)
            {
                return "Bandwidth limiting is currently active (within scheduled window)";
            }
            else if (ScheduleEnabled && LimitEnabled)
            {
                return "Bandwidth limiting is currently inactive (outside scheduled window)";
            }

            return string.Empty;
        }
    }

    #endregion

    #region Constructor

    public BandwidthSettingsViewModel(ISettingsService settingsService, ILoggerService logger)
    {
        _settingsService = settingsService;
        _logger = logger;
        _settings = new BandwidthSettings();

        LoadSettings();
    }

    #endregion

    #region Commands

    /// <summary>
    /// Set speed to a specific value (for quick presets)
    /// </summary>
    [RelayCommand]
    private void SetSpeed(string kbpsString)
    {
        if (int.TryParse(kbpsString, out var kbps))
        {
            LimitKbps = kbps;
            _logger.LogDebug("Bandwidth limit set to {Kbps} KB/s via preset button", kbps);
        }
    }

    /// <summary>
    /// Reset all settings to defaults
    /// </summary>
    [RelayCommand]
    private void ResetToDefaults()
    {
        _logger.LogInformation("Resetting bandwidth settings to defaults");

        LimitEnabled = false;
        LimitKbps = 1024;
        ScheduleEnabled = false;
        ScheduleStart = TimeSpan.Zero;
        ScheduleEnd = TimeSpan.Zero;
    }

    /// <summary>
    /// Save current settings
    /// </summary>
    [RelayCommand]
    private async Task Save()
    {
        try
        {
            _logger.LogInformation("Saving bandwidth settings: LimitEnabled={LimitEnabled}, LimitKbps={LimitKbps}, ScheduleEnabled={ScheduleEnabled}",
                LimitEnabled, LimitKbps, ScheduleEnabled);

            // Update settings object
            _settings.LimitEnabled = LimitEnabled;
            _settings.LimitKbps = LimitKbps;
            _settings.ScheduleEnabled = ScheduleEnabled;
            _settings.ScheduleStart = ScheduleStart;
            _settings.ScheduleEnd = ScheduleEnd;

            // Get current app settings
            var appSettings = await _settingsService.LoadSettingsAsync();
            appSettings.Bandwidth = _settings;

            // Save to file
            await _settingsService.SaveSettingsAsync(appSettings);

            _logger.LogInformation("Bandwidth settings saved successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save bandwidth settings");
        }
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Load settings from settings service
    /// </summary>
    private async void LoadSettings()
    {
        try
        {
            _logger.LogDebug("Loading bandwidth settings");

            var appSettings = await _settingsService.LoadSettingsAsync();
            _settings = appSettings.Bandwidth ?? new BandwidthSettings();

            // Update UI properties
            LimitEnabled = _settings.LimitEnabled;
            LimitKbps = _settings.LimitKbps;
            ScheduleEnabled = _settings.ScheduleEnabled;
            ScheduleStart = _settings.ScheduleStart;
            ScheduleEnd = _settings.ScheduleEnd;

            _logger.LogDebug("Bandwidth settings loaded: LimitEnabled={LimitEnabled}, LimitKbps={LimitKbps}",
                LimitEnabled, LimitKbps);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load bandwidth settings");
        }
    }

    #endregion
}
