using System;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MakeItOffline.Avalonia.Models;

/// <summary>
/// Application settings model
/// </summary>
public partial class AppSettings : ObservableObject
{
    [ObservableProperty]
    private string _downloadFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Make-It-Offline");

    [ObservableProperty]
    private int _maxConcurrentDownloads = 3;

    [ObservableProperty]
    private string _preferredQuality = "best";

    [ObservableProperty]
    private bool _automaticallyDownloadSubtitles = false;

    [ObservableProperty]
    private bool _darkMode = true;

    [ObservableProperty]
    private string _ytDlpPath = "yt-dlp";

    [ObservableProperty]
    private string _fFmpegPath = "ffmpeg";

    /// <summary>
    /// Interval in minutes for checking subscriptions for new videos
    /// Default: 30 minutes
    /// </summary>
    [ObservableProperty]
    private int _subscriptionPollingIntervalMinutes = 30;

    /// <summary>
    /// Log level for application logging
    /// Valid values: Debug, Verbose, Information, Warning, Error, Fatal
    /// Default: Information
    /// </summary>
    [ObservableProperty]
    private string _logLevel = "Information";

    /// <summary>
    /// Splunk logging configuration
    /// </summary>
    [ObservableProperty]
    private SplunkSettings _splunk = new SplunkSettings();

    /// <summary>
    /// Subtitle download and management settings
    /// </summary>
    [ObservableProperty]
    private SubtitleSettings _subtitle = new SubtitleSettings();

    /// <summary>
    /// Translation settings for subtitle translation feature
    /// </summary>
    [ObservableProperty]
    private TranslationSettings _translation = new TranslationSettings();
}
