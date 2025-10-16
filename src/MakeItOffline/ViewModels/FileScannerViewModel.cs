using System;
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

        _cancellationTokenSource = new CancellationTokenSource();

        var progress = new Progress<FileScanProgress>(p =>
        {
            Dispatcher.UIThread.Post(() =>
            {
                StatusMessage = p.Message;
                ProgressPercent = p.ProgressPercent;
                ProcessedItems = p.ProcessedItems;
                TotalItems = p.TotalItems;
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
            Duration = result.Duration.ToString(@"hh\:mm\:ss");

            if (result.Success)
            {
                StatusMessage = $"Scan complete! Matched {result.MatchedVideos} of {result.TotalVideosWithoutPaths} videos.";
                _logger?.LogInformation("File scan completed successfully. Matched: {Matched}, Total: {Total}",
                    result.MatchedVideos, result.TotalVideosWithoutPaths);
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
