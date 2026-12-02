using System;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MakeItOffline.Avalonia.Models;

/// <summary>
/// Application settings model
/// </summary>
public partial class AppSettings : ObservableObject
{
    /// <summary>
    /// Take over all values of other settings. Everyone who holds this object sees the new values.
    /// </summary>
    public void CopyFrom(AppSettings other)
    {
        foreach (var property in typeof(AppSettings).GetProperties())
        {
            if (property is { CanRead: true, CanWrite: true })
            {
                property.SetValue(this, property.GetValue(other));
            }
        }
    }

    [ObservableProperty]
    private string _downloadFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Make-It-Offline");

    [ObservableProperty]
    private int _maxConcurrentDownloads = 3;

    /// <summary>
    /// Delay in milliseconds between starting downloads
    /// Default: 1000ms (1 second)
    /// </summary>
    [ObservableProperty]
    private int _delayBetweenDownloadsMs = 1000;

    /// <summary>
    /// Maximum concurrent downloads per domain (e.g., youtube.com)
    /// Default: 2
    /// </summary>
    [ObservableProperty]
    private int _perDomainConcurrentLimit = 2;

    /// <summary>Stop each batch of downloads (Download All, a schedule run) after this many videos; 0 = no limit.</summary>
    [ObservableProperty]
    private int _batchStopAfterVideos;

    /// <summary>Stop each batch after this much was downloaded, in <see cref="BatchStopSizeUnit"/>; 0 = no limit.</summary>
    [ObservableProperty]
    private int _batchStopAfterSize;

    /// <summary>"MB" or "GB", for <see cref="BatchStopAfterSize"/>.</summary>
    [ObservableProperty]
    private string _batchStopSizeUnit = "MB";

    /// <summary>Stop each batch this many minutes after it was queued; 0 = no limit.</summary>
    [ObservableProperty]
    private int _batchStopAfterMinutes;

    /// <summary>
    /// A download waits (the queue pauses) when the drive it goes to has less free space than this, in GB; 0 = off.
    /// </summary>
    [ObservableProperty]
    private double _pauseDownloadsBelowFreeGb = 2;

    /// <summary>Delete downloaded videos older than <see cref="AutoDeleteOlderThanDays"/> (off by default).</summary>
    [ObservableProperty]
    private bool _autoDeleteEnabled;

    /// <summary>Age, in days since the download, after which auto-delete removes a video's files.</summary>
    [ObservableProperty]
    private int _autoDeleteOlderThanDays = 30;

    /// <summary>Auto-delete only videos marked watched.</summary>
    [ObservableProperty]
    private bool _autoDeleteOnlyWatched;

    /// <summary>Auto-delete never removes favourites (on by default). Archived videos are never removed.</summary>
    [ObservableProperty]
    private bool _autoDeleteKeepFavorites = true;

    /// <summary>When auto-delete last ran by itself (UTC), so it runs once a day.</summary>
    [ObservableProperty]
    private DateTime? _autoDeleteLastRunUtc;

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
    /// Stop checking a channel address after this many videos already in the library in a row (newest come first).
    /// 0 checks every entry.
    /// </summary>
    [ObservableProperty]
    private int _stopCheckAfterKnownVideos;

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

    /// <summary>
    /// Automatically resume incomplete downloads on startup
    /// Default: true
    /// </summary>
    [ObservableProperty]
    private bool _autoResumeEnabled = true;

    /// <summary>
    /// Keep partial download (.part) files when downloads fail or are cancelled
    /// If true, partial files are preserved for future resume attempts
    /// If false, partial files are cleaned up on failure/cancellation
    /// Default: true
    /// </summary>
    [ObservableProperty]
    private bool _keepPartialDownloads = true;

    /// <summary>
    /// Bandwidth limiting settings for download throttling
    /// </summary>
    [ObservableProperty]
    private BandwidthSettings _bandwidth = new BandwidthSettings();

    /// <summary>
    /// Proxy configuration for downloads
    /// </summary>
    [ObservableProperty]
    private ProxySettings _proxy = new ProxySettings();

    [ObservableProperty]
    private string _vpnGateways = string.Empty;

    /// <summary>
    /// Managed WireGuard/WireProxy VPN routes imported via Settings (private .conf files are stored locally, not here).
    /// </summary>
    [ObservableProperty]
    private System.Collections.Generic.List<ManagedVpnRoute> _managedVpnRoutes = new();

    /// <summary>
    /// Countries Proton pool connections may exit from, e.g. "US, CA, GB". Empty means every country.
    /// </summary>
    [ObservableProperty]
    private string _vpnCountries = string.Empty;

    /// <summary>
    /// Clipboard monitoring settings for automatic URL detection
    /// </summary>
    [ObservableProperty]
    private ClipboardMonitorSettings _clipboardMonitor = new ClipboardMonitorSettings();

    /// <summary>
    /// Tracks whether the welcome screen has been shown to the user
    /// Default: false (show welcome screen on first run)
    /// </summary>
    [ObservableProperty]
    private bool _hasShownWelcomeScreen = false;

    /// <summary>
    /// Active theme ID
    /// Default: "ClassicDark"
    /// </summary>
    [ObservableProperty]
    private string _theme = "ClassicDark";

    /// <summary>
    /// Download-specific settings including authentication and format selection
    /// </summary>
    [ObservableProperty]
    private DownloadSettings _download = new DownloadSettings();

    /// <summary>
    /// Update-related settings including yt-dlp update checks
    /// </summary>
    [ObservableProperty]
    private UpdateSettings _update = new UpdateSettings();

    /// <summary>
    /// Automatic database backups
    /// </summary>
    [ObservableProperty]
    private BackupSettings _backup = new BackupSettings();
}
