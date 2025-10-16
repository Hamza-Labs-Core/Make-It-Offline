using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.ViewModels;

/// <summary>
/// ViewModel for the File Scanner window
/// </summary>
public partial class FileScannerViewModel : ObservableObject
{
    private readonly FileScannerService _scannerService;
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

    /// <summary>
    /// Recent match log messages (live feed during scanning)
    /// </summary>
    public ObservableCollection<string> RecentMatches { get; } = new();

    public bool CanStartScan => !IsScanning && !string.IsNullOrWhiteSpace(DownloadsPath);
    public bool CanCancel => IsScanning;

    public FileScannerViewModel(ILogger<FileScannerViewModel>? logger = null)
    {
        var context = new MakeItOfflineDbContext();
        _scannerService = new FileScannerService(context, null); // Service creates its own logger
        _logger = logger;

        // Set default path
        DownloadsPath = GetDefaultTartubeDownloadsPath();
    }

    [RelayCommand(CanExecute = nameof(CanStartScan))]
    private async Task StartScan()
    {
        _logger?.LogInformation("Starting file scan. Path: {Path}", DownloadsPath);

        IsScanning = true;
        ScanComplete = false;
        ScanSuccessful = false;
        ErrorMessage = null;
        ProgressPercent = 0;
        ProcessedItems = 0;
        TotalItems = 0;
        MatchedVideos = 0;
        UnmatchedVideos = 0;
        MatchPercentage = 0;
        RecentMatches.Clear();

        _cancellationTokenSource = new CancellationTokenSource();

        var progress = new Progress<FileScanProgress>(p =>
        {
            Dispatcher.UIThread.Post(() =>
            {
                StatusMessage = p.Message;
                ProgressPercent = p.ProgressPercent;
                ProcessedItems = p.ProcessedItems;
                TotalItems = p.TotalItems;

                // Update real-time match log
                if (!string.IsNullOrEmpty(p.LastMatchLog))
                {
                    RecentMatches.Add(p.LastMatchLog);
                    // Keep only last 20 entries
                    while (RecentMatches.Count > 20)
                    {
                        RecentMatches.RemoveAt(0);
                    }
                }

                // Update match count in real-time
                if (p.MatchedCount > 0)
                {
                    MatchedVideos = p.MatchedCount;
                }
            });
        });

        try
        {
            var result = await Task.Run(() =>
                _scannerService.ScanAndMatchFilesAsync(
                    DownloadsPath,
                    progress,
                    _cancellationTokenSource.Token));

            // Update UI with results
            ScanSuccessful = result.Success;
            TotalVideosWithoutPaths = result.TotalVideosWithoutPaths;
            TotalFilesFound = result.TotalFilesFound;
            MatchedVideos = result.MatchedVideos;
            UnmatchedVideos = result.TotalVideosWithoutPaths - result.MatchedVideos;
            Duration = result.Duration.TotalSeconds < 1 ? "< 1s" : result.Duration.ToString(@"mm\:ss");

            // Calculate match percentage
            if (result.TotalVideosWithoutPaths > 0)
            {
                MatchPercentage = (double)result.MatchedVideos / result.TotalVideosWithoutPaths * 100;
            }

            if (result.Success)
            {
                StatusMessage = $"Scan complete! Matched {result.MatchedVideos} of {result.TotalVideosWithoutPaths} videos ({MatchPercentage:F1}%).";
                _logger?.LogInformation(
                    "File scan completed successfully. Matched: {Matched}/{Total} ({Percentage:F1}%), Duration: {Duration}",
                    result.MatchedVideos, result.TotalVideosWithoutPaths, MatchPercentage, result.Duration);

                // Raise event to notify parent window that scan completed successfully
                if (result.MatchedVideos > 0)
                {
                    ScanCompletedSuccessfully?.Invoke(this, EventArgs.Empty);
                }
            }
            else
            {
                ErrorMessage = result.ErrorMessage;
                StatusMessage = "Scan failed";
                _logger?.LogError("File scan failed: {Error}", result.ErrorMessage);
            }
        }
        catch (Exception ex)
        {
            ScanSuccessful = false;
            ErrorMessage = ex.Message;
            StatusMessage = "Scan failed with error";
            _logger?.LogError(ex, "Error during file scan");
        }
        finally
        {
            IsScanning = false;
            ScanComplete = true;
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
