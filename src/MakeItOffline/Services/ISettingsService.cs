using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for managing application settings
/// </summary>
public interface ISettingsService
{
    /// <summary>
    /// Load settings from storage
    /// </summary>
    Task<AppSettings> LoadSettingsAsync();

    /// <summary>
    /// Save settings to storage
    /// </summary>
    Task SaveSettingsAsync(AppSettings settings);

    /// <summary>
    /// Reset settings to defaults
    /// </summary>
    Task ResetToDefaultsAsync();
}
