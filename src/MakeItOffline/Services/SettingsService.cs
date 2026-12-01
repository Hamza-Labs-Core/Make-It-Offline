using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for persisting application settings to JSON file
/// </summary>
public class SettingsService : ISettingsService
{
    private readonly string _settingsPath;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly ILoggerService _logger;

    /// <summary>
    /// Gets the current application settings instance
    /// </summary>
    public AppSettings Settings { get; private set; }

    public SettingsService()
        : this(null)
    {
    }

    public SettingsService(string? customSettingsPath)
    {
        _logger = LoggerService.ForContext<SettingsService>();
        if (string.IsNullOrWhiteSpace(customSettingsPath))
        {
            var appDataPath = AppPaths.RoamingRoot;
            var appFolder = Path.Combine(appDataPath, "Make-It-Offline");
            Directory.CreateDirectory(appFolder);
            _settingsPath = Path.Combine(appFolder, "settings.json");
        }
        else
        {
            var directory = Path.GetDirectoryName(customSettingsPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }
            _settingsPath = customSettingsPath;
        }

        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        // Load settings on construction
        Settings = LoadSettings();
    }

    /// <summary>
    /// Load settings from file synchronously, or return defaults if file doesn't exist.
    /// Use this for startup when async is not possible.
    /// </summary>
    public AppSettings LoadSettings()
    {
        try
        {
            if (File.Exists(_settingsPath))
            {
                var json = File.ReadAllText(_settingsPath);
                return Migrate(JsonSerializer.Deserialize<AppSettings>(json, _jsonOptions) ?? new AppSettings());
            }
        }
        catch (Exception ex)
        {
            // Log error but return defaults
            _logger.LogError(ex, "Error loading settings from: {SettingsPath}", _settingsPath);
        }

        return new AppSettings();
    }

    /// <summary>
    /// Load settings from file, or return defaults if file doesn't exist
    /// </summary>
    public async Task<AppSettings> LoadSettingsAsync()
    {
        try
        {
            if (File.Exists(_settingsPath))
            {
                var json = await File.ReadAllTextAsync(_settingsPath);
                return Migrate(JsonSerializer.Deserialize<AppSettings>(json, _jsonOptions) ?? new AppSettings());
            }
        }
        catch (Exception ex)
        {
            // Log error but return defaults
            _logger.LogError(ex, "Error loading settings from: {SettingsPath}", _settingsPath);
        }

        return new AppSettings();
    }

    /// <summary>
    /// Save settings to file synchronously.
    /// Use this when immediate save is needed (e.g., theme changes).
    /// </summary>
    public void SaveSettings()
    {
        try
        {
            var directory = Path.GetDirectoryName(_settingsPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            Settings.CopySubtitleChoiceToOldSwitch();
            var json = JsonSerializer.Serialize(Settings, _jsonOptions);
            File.WriteAllText(_settingsPath, json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving settings to: {SettingsPath}", _settingsPath);
            throw;
        }
    }

    /// <summary>
    /// Save settings to file
    /// </summary>
    public async Task SaveSettingsAsync(AppSettings settings)
    {
        try
        {
            var directory = Path.GetDirectoryName(_settingsPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // The old subtitle switch is written as a copy of the new one, for older builds
            settings.CopySubtitleChoiceToOldSwitch();
            var json = JsonSerializer.Serialize(settings, _jsonOptions);
            await File.WriteAllTextAsync(_settingsPath, json);

            // Keep the same object: other services hold on to it
            if (!ReferenceEquals(Settings, settings))
            {
                Settings.CopyFrom(settings);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving settings to: {SettingsPath}", _settingsPath);
            throw;
        }
    }

    /// <summary>
    /// Reset settings to defaults
    /// </summary>
    public async Task ResetToDefaultsAsync()
    {
        var defaults = new AppSettings();
        await SaveSettingsAsync(defaults);
    }

    /// <summary>
    /// Settings read from an older file, with their old choices moved to where they are kept now.
    /// </summary>
    private AppSettings Migrate(AppSettings settings)
    {
        var wasSaving = settings.Download?.WriteSubtitles;
        if (settings.MigrateSubtitleChoices())
        {
            _logger.LogInformation("Subtitle settings moved to Settings → Subtitles: Save={Save}, AllLanguages={All}, Languages={Languages}, OldSaveAll={OldSaveAll}",
                settings.Subtitle.AutoDownload, settings.Subtitle.DownloadAllLanguages,
                string.Join(",", settings.Subtitle.PreferredLanguages), wasSaving ?? false);
        }

        return settings;
    }

    /// <summary>
    /// Get the path to the settings file
    /// </summary>
    public string GetSettingsPath() => _settingsPath;
}
