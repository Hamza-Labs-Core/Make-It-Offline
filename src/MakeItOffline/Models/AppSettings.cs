using System;
using System.IO;

namespace MakeItOffline.Avalonia.Models;

/// <summary>
/// Application settings model
/// </summary>
public class AppSettings
{
    public string DownloadFolder { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Make-It-Offline");

    public int MaxConcurrentDownloads { get; set; } = 3;

    public string PreferredQuality { get; set; } = "best";

    public bool AutomaticallyDownloadSubtitles { get; set; } = false;

    public bool DarkMode { get; set; } = true;

    public string YtDlpPath { get; set; } = "yt-dlp";

    public string FFmpegPath { get; set; } = "ffmpeg";

    /// <summary>
    /// Interval in minutes for checking subscriptions for new videos
    /// Default: 30 minutes
    /// </summary>
    public int SubscriptionPollingIntervalMinutes { get; set; } = 30;

    /// <summary>
    /// Log level for application logging
    /// Valid values: Debug, Verbose, Information, Warning, Error, Fatal
    /// Default: Information
    /// </summary>
    public string LogLevel { get; set; } = "Information";

    /// <summary>
    /// Splunk logging configuration
    /// </summary>
    public SplunkSettings Splunk { get; set; } = new SplunkSettings();

    /// <summary>
    /// Subtitle download and management settings
    /// </summary>
    public SubtitleSettings Subtitle { get; set; } = new SubtitleSettings();

    /// <summary>
    /// Translation settings for subtitle translation feature
    /// </summary>
    public TranslationSettings Translation { get; set; } = new TranslationSettings();
}
