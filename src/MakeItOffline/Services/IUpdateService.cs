using System;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for checking and applying updates to yt-dlp and the application
/// </summary>
public interface IUpdateService
{
    /// <summary>
    /// Gets the currently installed yt-dlp version
    /// </summary>
    /// <returns>The version string, or null if yt-dlp is not installed or version could not be determined</returns>
    Task<string?> GetInstalledYtDlpVersionAsync();

    /// <summary>
    /// Checks if a yt-dlp update is available
    /// </summary>
    /// <returns>Update check result with version information</returns>
    Task<UpdateCheckResult> CheckYtDlpUpdateAsync();

    /// <summary>
    /// Updates yt-dlp to the latest version
    /// </summary>
    /// <param name="progress">Optional progress reporter (0-100)</param>
    /// <returns>True if update was successful</returns>
    Task<bool> UpdateYtDlpAsync(IProgress<double>? progress = null);

    /// <summary>
    /// Gets the application version
    /// </summary>
    /// <returns>The version string</returns>
    string GetAppVersion();
}
