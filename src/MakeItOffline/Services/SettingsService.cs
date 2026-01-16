using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for persisting application settings to JSON file
/// </summary>
public class SettingsService
{
    private readonly string _settingsPath;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly ILoggerService _logger;

    public SettingsService()
    {
        _logger = LoggerService.ForContext<SettingsService>();
        var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var appFolder = Path.Combine(appDataPath, "Make-It-Offline");
        Directory.CreateDirectory(appFolder);

        _settingsPath = Path.Combine(appFolder, "settings.json");

        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };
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
                var settings = JsonSerializer.Deserialize<AppSettings>(json, _jsonOptions);
                return settings ?? new AppSettings();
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
                var settings = JsonSerializer.Deserialize<AppSettings>(json, _jsonOptions);
                return settings ?? new AppSettings();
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

            var json = JsonSerializer.Serialize(settings, _jsonOptions);
            await File.WriteAllTextAsync(_settingsPath, json);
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
    /// Get the path to the settings file
    /// </summary>
    public string GetSettingsPath() => _settingsPath;
}
