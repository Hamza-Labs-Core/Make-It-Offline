using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Services;
using Serilog.Extensions.Logging;

namespace MakeItOffline.Avalonia.ViewModels;

/// <summary>
/// ViewModel for the File Scanner window
/// </summary>
public partial class FileScannerViewModel : ObservableObject
{
    private readonly FileScannerService _scannerService;
    private readonly ThumbnailScannerService _thumbnailScannerService;
    private readonly ILogger<FileScannerViewModel>? _logger;
    private CancellationTokenSource? _cancellationTokenSource;

    /// <summary>
    /// Event raised when a scan completes successfully with matches
    /// </summary>
    public event EventHandler? ScanCompletedSuccessfully;

    [ObservableProperty]
    private string _downloadsPath = string.Empty;

    [ObservableProperty]
    private bool _isScanning;

    [ObservableProperty]
    private bool _scanComplete;

    [ObservableProperty]
    private bool _scanSuccessful;

    [ObservableProperty]
    private string _statusMessage = "Ready to scan";

    [ObservableProperty]
    private int _progressPercent;

    [ObservableProperty]
    private int _processedItems;

    [ObservableProperty]
    private int _totalItems;

    [ObservableProperty]
    private string? _errorMessage;

    // Results
    [ObservableProperty]
    private int _totalVideosWithoutPaths;

    [ObservableProperty]
    private int _totalFilesFound;

    [ObservableProperty]
    private int _matchedVideos;

    [ObservableProperty]
    private string _duration = string.Empty;

    [ObservableProperty]
    private int _unmatchedVideos;

    [ObservableProperty]
    private double _matchPercentage;

    // Thumbnail scan results
    [ObservableProperty]
    private bool _isScanningThumbnails;

    [ObservableProperty]
    private bool _thumbnailScanComplete;

    [ObservableProperty]
    private bool _thumbnailScanSuccessful;

    [ObservableProperty]
    private int _totalThumbnailsFound;

    [ObservableProperty]
    private int _videosWithThumbnailsUpdated;

    [ObservableProperty]
    private int _videosWithoutThumbnails;

    [ObservableProperty]
    private string _thumbnailDuration = string.Empty;

    /// <summary>
    /// Recent match log messages (live feed during scanning)
    /// </summary>
    public ObservableCollection<string> RecentMatches { get; } = new();

    public bool CanStartScan => !IsScanning && !string.IsNullOrWhiteSpace(DownloadsPath);
    public bool CanCancel => IsScanning;

    public FileScannerViewModel(ILogger<FileScannerViewModel>? logger = null)
    {
        var context = new MakeItOfflineDbContext();

        // Create loggers for services
        // FileScannerService uses Microsoft.Extensions.Logging.ILogger
        var loggerFactory = new SerilogLoggerFactory(Serilog.Log.Logger, dispose: false);
        var scannerLogger = loggerFactory.CreateLogger<FileScannerService>();

        // ThumbnailScannerService uses Serilog.ILogger directly
        var thumbnailLogger = Serilog.Log.ForContext<ThumbnailScannerService>();

        _scannerService = new FileScannerService(context, scannerLogger);
        _thumbnailScannerService = new ThumbnailScannerService(context, thumbnailLogger);
        _logger = logger;

        // Set default path
        DownloadsPath = GetDefaultTartubeDownloadsPath();
    }

    [RelayCommand(CanExecute = nameof(CanStartScan))]
    private async Task StartScan()
    {
        _logger?.LogInformation("Starting comprehensive scan (files + thumbnails). Path: {Path}", DownloadsPath);

        IsScanning = true;
        ScanComplete = false;
        ScanSuccessful = false;
        ThumbnailScanComplete = false;
        ThumbnailScanSuccessful = false;
        ErrorMessage = null;
        ProgressPercent = 0;
        ProcessedItems = 0;
        TotalItems = 0;
        MatchedVideos = 0;
        UnmatchedVideos = 0;
        MatchPercentage = 0;
        RecentMatches.Clear();

        _cancellationTokenSource = new CancellationTokenSource();

        try
        {
            // STEP 1: Scan for video files
            StatusMessage = "Step 1/2: Scanning for video files...";

            var progress = new Progress<FileScanProgress>(p =>
            {
                Dispatcher.UIThread.Post(() =>
                {
                    StatusMessage = $"Step 1/2: {p.Message}";
                    ProgressPercent = p.ProgressPercent / 2; // First half of progress
                    ProcessedItems = p.ProcessedItems;
                    TotalItems = p.TotalItems;

                    // Update real-time match log
                    if (!string.IsNullOrEmpty(p.LastMatchLog))
                    {
                        RecentMatches.Add(p.LastMatchLog);
                        // Keep only last 100 entries for detailed view
                        while (RecentMatches.Count > 100)
                        {
                            RecentMatches.RemoveAt(0);
                        }
                    }

                    // Show current directory being scanned (avoid duplicate directory entries)
                    if (!string.IsNullOrEmpty(p.CurrentDirectory))
                    {
                        var dirName = System.IO.Path.GetFileName(p.CurrentDirectory);
                        var lastEntry = RecentMatches.LastOrDefault();
                        var isDifferentDir = lastEntry == null || !lastEntry.Contains(dirName ?? "");
                        if (!string.IsNullOrEmpty(dirName) && isDifferentDir)
                        {
                            RecentMatches.Add($"📁 {dirName}/");
                            while (RecentMatches.Count > 100)
                            {
                                RecentMatches.RemoveAt(0);
                            }
                        }
                    }

                    // Update match count in real-time
                    if (p.MatchedCount > 0)
                    {
                        MatchedVideos = p.MatchedCount;
                    }
                });
            });

            RecentMatches.Add("🔍 Starting file scan...");

            FileScanResult fileResult;
            try
            {
                fileResult = await Task.Run(async () =>
                    await _scannerService.ScanAndMatchFilesAsync(
                        DownloadsPath,
                        progress,
                        _cancellationTokenSource.Token));
            }
            catch (Exception ex)
            {
                RecentMatches.Add($"❌ File scan error: {ex.Message}");
                _logger?.LogError(ex, "File scan threw exception");
                throw;
            }

            RecentMatches.Add($"✅ File scan complete: {fileResult.MatchedVideos} matched");

            // Update UI with file scan results
            ScanSuccessful = fileResult.Success;
            TotalVideosWithoutPaths = fileResult.TotalVideosWithoutPaths;
            TotalFilesFound = fileResult.TotalFilesFound;
            MatchedVideos = fileResult.MatchedVideos;
            UnmatchedVideos = fileResult.TotalVideosWithoutPaths - fileResult.MatchedVideos;
            Duration = fileResult.Duration.TotalSeconds < 1 ? "< 1s" : fileResult.Duration.ToString(@"mm\:ss");

            // Calculate match percentage
            if (fileResult.TotalVideosWithoutPaths > 0)
            {
                MatchPercentage = (double)fileResult.MatchedVideos / fileResult.TotalVideosWithoutPaths * 100;
            }

            if (!fileResult.Success)
            {
                ErrorMessage = fileResult.ErrorMessage;
                StatusMessage = "File scan failed";
                _logger?.LogError("File scan failed: {Error}", fileResult.ErrorMessage);
                return;
            }

            _logger?.LogInformation(
                "File scan completed successfully. Matched: {Matched}/{Total} ({Percentage:F1}%), Duration: {Duration}",
                fileResult.MatchedVideos, fileResult.TotalVideosWithoutPaths, MatchPercentage, fileResult.Duration);

            // STEP 2: Scan for thumbnails
            StatusMessage = "Step 2/2: Scanning for thumbnails...";
            ProgressPercent = 50; // Halfway through
            RecentMatches.Add("🖼️ Starting thumbnail scan...");

            ThumbnailScanResult thumbnailResult;
            try
            {
                thumbnailResult = await Task.Run(async () =>
                    await _thumbnailScannerService.ScanAsync(
                        DownloadsPath,
                        _cancellationTokenSource.Token));
            }
            catch (Exception ex)
            {
                RecentMatches.Add($"❌ Thumbnail scan error: {ex.Message}");
                _logger?.LogError(ex, "Thumbnail scan threw exception");
                throw;
            }

            RecentMatches.Add($"✅ Thumbnail scan complete: {thumbnailResult.VideosUpdated} updated");

            // Update UI with thumbnail scan results
            ThumbnailScanSuccessful = thumbnailResult.Success;
            TotalThumbnailsFound = thumbnailResult.TotalThumbnailsFound;
            VideosWithThumbnailsUpdated = thumbnailResult.VideosUpdated;
            VideosWithoutThumbnails = thumbnailResult.VideosNotFound;
            ThumbnailDuration = thumbnailResult.Duration.TotalSeconds < 1 ? "< 1s" : thumbnailResult.Duration.ToString(@"mm\:ss");

            if (!thumbnailResult.Success)
            {
                ErrorMessage = thumbnailResult.ErrorMessage;
                StatusMessage = "Thumbnail scan failed";
                _logger?.LogError("Thumbnail scan failed: {Error}", thumbnailResult.ErrorMessage);
                return;
            }

            _logger?.LogInformation(
                "Thumbnail scan completed successfully. Found: {Found}, Updated: {Updated}, Duration: {Duration}",
                thumbnailResult.TotalThumbnailsFound, thumbnailResult.VideosUpdated, thumbnailResult.Duration);

            // Both scans complete
            ProgressPercent = 100;
            StatusMessage = $"Scan complete! Matched {MatchedVideos} videos and {VideosWithThumbnailsUpdated} thumbnails.";

            // Raise event to notify parent window that scan completed successfully
            if (fileResult.MatchedVideos > 0 || thumbnailResult.VideosUpdated > 0)
            {
                ScanCompletedSuccessfully?.Invoke(this, EventArgs.Empty);
            }
        }
        catch (Exception ex)
        {
            ScanSuccessful = false;
            ErrorMessage = ex.Message;
            StatusMessage = "Scan failed with error";
            _logger?.LogError(ex, "Error during scan");
        }
        finally
        {
            IsScanning = false;
            ScanComplete = true;
            ThumbnailScanComplete = true;
            _cancellationTokenSource?.Dispose();
            _cancellationTokenSource = null;
        }
    }

    [RelayCommand(CanExecute = nameof(CanCancel))]
    private void CancelScan()
    {
        _logger?.LogInformation("Cancelling file scan");
        _cancellationTokenSource?.Cancel();
        StatusMessage = "Cancelling scan...";
    }

    /// <summary>
    /// Cancels the scan if currently running. Called when window is closing.
    /// </summary>
    public void CancelScanIfRunning()
    {
        if (IsScanning)
        {
            CancelScan();
        }
    }

    [RelayCommand]
    private void ViewDetails()
    {
        // TODO: Open a detailed results dialog showing all matched/unmatched files
        _logger?.LogInformation("View details requested");
    }

    partial void OnDownloadsPathChanged(string value)
    {
        StartScanCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsScanningChanged(bool value)
    {
        StartScanCommand.NotifyCanExecuteChanged();
        CancelScanCommand.NotifyCanExecuteChanged();
    }

    private static string GetDefaultTartubeDownloadsPath()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        if (OperatingSystem.IsWindows())
        {
            return System.IO.Path.Combine(home, "tartube-data", "downloads");
        }
        else if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            return System.IO.Path.Combine(home, "tartube-data", "downloads");
        }

        return string.Empty;
    }
}
