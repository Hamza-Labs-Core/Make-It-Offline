using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Services;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Threading.Tasks;

namespace MakeItOffline.Avalonia.ViewModels;

/// <summary>
/// ViewModel for the welcome screen shown on first run
/// </summary>
public partial class WelcomeViewModel : ViewModelBase
{
    private readonly SettingsService _settingsService;
    private readonly ILogger<WelcomeViewModel>? _logger;

    [ObservableProperty]
    private bool _showSetupWizard = true;

    [ObservableProperty]
    private bool _importTartubeData = false;

    [ObservableProperty]
    private bool _canMigrateFromTartube = false;

    [ObservableProperty]
    private bool _dontShowAgain = false;

    public event EventHandler<WelcomeCompletedEventArgs>? WelcomeCompleted;

    public WelcomeViewModel(SettingsService settingsService, ILogger<WelcomeViewModel>? logger = null)
    {
        _settingsService = settingsService;
        _logger = logger;

        // Check if Tartube is installed and can be migrated
        CheckTartubeInstallation();
    }

    /// <summary>
    /// Checks if Tartube is installed on the system
    /// </summary>
    private void CheckTartubeInstallation()
    {
        try
        {
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var tartubeDbPath = Path.Combine(appDataPath, "tartube", "tartube.db");

            CanMigrateFromTartube = File.Exists(tartubeDbPath);

            if (CanMigrateFromTartube)
            {
                _logger?.LogInformation("Tartube installation detected at: {Path}", tartubeDbPath);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Error checking for Tartube installation");
            CanMigrateFromTartube = false;
        }
    }

    [RelayCommand]
    private async Task GetStartedAsync()
    {
        await SavePreferencesAsync();

        WelcomeCompleted?.Invoke(this, new WelcomeCompletedEventArgs
        {
            ShowSetupWizard = ShowSetupWizard,
            ImportTartubeData = ImportTartubeData && CanMigrateFromTartube
        });
    }

    [RelayCommand]
    private async Task SkipAsync()
    {
        await SavePreferencesAsync();

        WelcomeCompleted?.Invoke(this, new WelcomeCompletedEventArgs
        {
            ShowSetupWizard = false,
            ImportTartubeData = false
        });
    }

    /// <summary>
    /// Saves user preferences from the welcome screen
    /// </summary>
    private async Task SavePreferencesAsync()
    {
        try
        {
            var settings = _settingsService.LoadSettings();

            // Mark that welcome screen has been shown
            settings.HasShownWelcomeScreen = true;

            if (DontShowAgain)
            {
                _logger?.LogInformation("User chose not to show welcome screen again");
            }

            await _settingsService.SaveSettingsAsync(settings);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to save welcome preferences");
        }
    }
}

/// <summary>
/// Event args for when the welcome screen is completed
/// </summary>
public class WelcomeCompletedEventArgs : EventArgs
{
    public bool ShowSetupWizard { get; init; }
    public bool ImportTartubeData { get; init; }
}
