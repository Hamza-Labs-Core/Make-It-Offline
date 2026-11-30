using System.Collections.Generic;

namespace MakeItOffline.Avalonia.Models;

/// <summary>
/// Download-specific settings including authentication and format selection
/// </summary>
public class DownloadSettings
{
    /// <summary>
    /// Browser to extract cookies from for authentication.
    /// Helps bypass YouTube's "Sign in to confirm you're not a bot" detection.
    /// Valid options: none, chrome, firefox, edge, brave, opera, vivaldi
    /// Default: none (disabled)
    /// </summary>
    public string CookiesFromBrowser { get; set; } = "none";

    /// <summary>
    /// Browser profile name to use when extracting cookies (optional).
    /// If empty or null, uses the default browser profile.
    /// Example: "Profile 1", "Default", etc.
    /// </summary>
    public string? BrowserProfile { get; set; }

    /// <summary>
    /// Save thumbnail image sidecar files (.jpg/.webp) alongside downloaded videos.
    /// Default: true
    /// </summary>
    public bool WriteThumbnail { get; set; } = true;

    /// <summary>
    /// Save yt-dlp metadata sidecar files (.info.json) alongside downloaded videos.
    /// Default: true
    /// </summary>
    public bool WriteInfoJson { get; set; } = true;

    /// <summary>
    /// Save the video description as a .description file alongside downloaded videos, like Tartube.
    /// Default: true
    /// </summary>
    public bool WriteDescription { get; set; } = true;

    /// <summary>
    /// Save every creator-made subtitle (any language, no auto-generated ones) as subtitle files
    /// alongside downloaded videos. Subtitle settings or a profile with its own languages take precedence.
    /// Default: true
    /// </summary>
    public bool WriteSubtitles { get; set; } = true;

    /// <summary>
    /// When a video has dubbed audio tracks in other languages, save each as a separate audio file
    /// next to the video (e.g. Title.en.m4a). Default: true
    /// </summary>
    public bool DownloadDubs { get; set; } = true;

    /// <summary>
    /// Build yt-dlp cookie authentication options
    /// </summary>
    /// <returns>yt-dlp command line options for cookie authentication</returns>
    public List<string> ToYtDlpOptions()
    {
        var options = new List<string>();

        if (string.IsNullOrEmpty(CookiesFromBrowser) || CookiesFromBrowser == "none")
        {
            return options;
        }

        // Add --cookies-from-browser option
        options.Add("--cookies-from-browser");

        // Format: browser[:profile] (e.g., "chrome" or "chrome:Profile 1")
        if (!string.IsNullOrEmpty(BrowserProfile))
        {
            options.Add($"{CookiesFromBrowser}:{BrowserProfile}");
        }
        else
        {
            options.Add(CookiesFromBrowser);
        }

        return options;
    }

    /// <summary>
    /// Get a user-friendly description of cookie settings
    /// </summary>
    public string GetDescription()
    {
        if (string.IsNullOrEmpty(CookiesFromBrowser) || CookiesFromBrowser == "none")
        {
            return "Cookie authentication disabled";
        }

        var browserName = CookiesFromBrowser switch
        {
            "chrome" => "Google Chrome",
            "firefox" => "Mozilla Firefox",
            "edge" => "Microsoft Edge",
            "brave" => "Brave Browser",
            "opera" => "Opera Browser",
            "vivaldi" => "Vivaldi Browser",
            _ => CookiesFromBrowser
        };

        if (!string.IsNullOrEmpty(BrowserProfile))
        {
            return $"Using cookies from {browserName} ({BrowserProfile})";
        }

        return $"Using cookies from {browserName}";
    }

    /// <summary>
    /// Validate cookie settings
    /// </summary>
    /// <returns>True if settings are valid</returns>
    public bool Validate()
    {
        if (string.IsNullOrEmpty(CookiesFromBrowser) || CookiesFromBrowser == "none")
        {
            return true; // Disabled is valid
        }

        var validBrowsers = new HashSet<string>
        {
            "chrome", "firefox", "edge", "brave", "opera", "vivaldi"
        };

        return validBrowsers.Contains(CookiesFromBrowser.ToLower());
    }

    /// <summary>
    /// Clone these settings
    /// </summary>
    public DownloadSettings Clone()
    {
        return new DownloadSettings
        {
            CookiesFromBrowser = CookiesFromBrowser,
            BrowserProfile = BrowserProfile,
            WriteThumbnail = WriteThumbnail,
            WriteInfoJson = WriteInfoJson,
            WriteDescription = WriteDescription,
            WriteSubtitles = WriteSubtitles,
            DownloadDubs = DownloadDubs
        };
    }
}
