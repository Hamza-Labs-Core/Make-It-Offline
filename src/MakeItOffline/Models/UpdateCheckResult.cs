using System;

namespace MakeItOffline.Avalonia.Models;

/// <summary>
/// Result of an update check operation
/// </summary>
public class UpdateCheckResult
{
    /// <summary>
    /// Whether an update is available
    /// </summary>
    public bool UpdateAvailable { get; init; }

    /// <summary>
    /// Currently installed version
    /// </summary>
    public string? CurrentVersion { get; init; }

    /// <summary>
    /// Latest available version
    /// </summary>
    public string? LatestVersion { get; init; }

    /// <summary>
    /// URL to download the update
    /// </summary>
    public string? DownloadUrl { get; init; }

    /// <summary>
    /// Release notes for the new version
    /// </summary>
    public string? ReleaseNotes { get; init; }

    /// <summary>
    /// Release date of the new version
    /// </summary>
    public DateTime? ReleaseDate { get; init; }

    /// <summary>
    /// Error message if the check failed
    /// </summary>
    public string? ErrorMessage { get; init; }

    /// <summary>
    /// Whether the check was successful
    /// </summary>
    public bool Success => string.IsNullOrEmpty(ErrorMessage);

    /// <summary>
    /// Creates a successful result indicating no update available
    /// </summary>
    public static UpdateCheckResult NoUpdateAvailable(string currentVersion) => new()
    {
        UpdateAvailable = false,
        CurrentVersion = currentVersion,
        LatestVersion = currentVersion
    };

    /// <summary>
    /// Creates a successful result indicating an update is available
    /// </summary>
    public static UpdateCheckResult Available(string currentVersion, string latestVersion, string? downloadUrl = null, string? releaseNotes = null, DateTime? releaseDate = null) => new()
    {
        UpdateAvailable = true,
        CurrentVersion = currentVersion,
        LatestVersion = latestVersion,
        DownloadUrl = downloadUrl,
        ReleaseNotes = releaseNotes,
        ReleaseDate = releaseDate
    };

    /// <summary>
    /// Creates a failed result with an error message
    /// </summary>
    public static UpdateCheckResult Failed(string errorMessage) => new()
    {
        UpdateAvailable = false,
        ErrorMessage = errorMessage
    };
}
