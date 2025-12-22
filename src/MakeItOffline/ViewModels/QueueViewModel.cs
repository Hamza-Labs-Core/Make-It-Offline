using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.ViewModels;

/// <summary>
/// ViewModel for the Queue Management UI
/// </summary>
public partial class QueueViewModel : ViewModelBase
{
    private readonly IDownloadQueueManager _queueManager;
    private readonly ILoggerService _logger;
    private readonly IBatchImportService _batchImportService;
    private readonly DispatcherTimer _statisticsTimer;

    [ObservableProperty]
    private ObservableCollection<DownloadItem> _queueItems;

    [ObservableProperty]
    private DownloadItem? _selectedItem;

    [ObservableProperty]
    private int _maxConcurrentDownloads;

    [ObservableProperty]
    private DownloadQueueStatistics _statistics = new();

    [ObservableProperty]
    private string _formattedAverageSpeed = "0 B/s";

    [ObservableProperty]
    private string _newUrl = string.Empty;

    [ObservableProperty]
    private string _multipleUrls = string.Empty;

    [ObservableProperty]
    private bool _isAddUrlDialogOpen = false;

    [ObservableProperty]
    private bool _isAddMultipleDialogOpen = false;

    public QueueViewModel(IDownloadQueueManager queueManager, ILoggerService logger, IBatchImportService batchImportService)
    {
        _queueManager = queueManager;
        _logger = logger;
        _batchImportService = batchImportService;
        _queueItems = _queueManager.QueueItems;
        _maxConcurrentDownloads = _queueManager.MaxConcurrentDownloads;

        // Setup statistics timer
        _statisticsTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _statisticsTimer.Tick += async (_, _) => await UpdateStatisticsAsync();
        _statisticsTimer.Start();

        // Initial statistics update
        _ = UpdateStatisticsAsync();

        _logger.LogDebug("QueueViewModel initialized with {Count} items", _queueItems.Count);
    }

    private async Task UpdateStatisticsAsync()
    {
        try
        {
            Statistics = await _queueManager.GetStatisticsAsync();
            FormattedAverageSpeed = FormatBytes((long)Statistics.AverageSpeed) + "/s";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating queue statistics");
        }
    }

    partial void OnMaxConcurrentDownloadsChanged(int value)
    {
        _queueManager.MaxConcurrentDownloads = value;
        _logger.LogInformation("Max concurrent downloads changed to {Count}", value);
    }

    #region Add URL Commands

    [RelayCommand]
    private void ShowAddUrlDialog()
    {
        NewUrl = string.Empty;
        IsAddUrlDialogOpen = true;
    }

    [RelayCommand]
    private void CloseAddUrlDialog()
    {
        IsAddUrlDialogOpen = false;
    }

    [RelayCommand]
    private async Task AddUrlAsync()
    {
        if (string.IsNullOrWhiteSpace(NewUrl))
        {
            _logger.LogWarning("Attempted to add empty URL");
            return;
        }

        try
        {
            await _queueManager.AddToQueueAsync(NewUrl.Trim());
            _logger.LogInformation("Added URL to queue: {Url}", NewUrl);
            IsAddUrlDialogOpen = false;
            NewUrl = string.Empty;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to add URL to queue: {Url}", NewUrl);
        }
    }

    [RelayCommand]
    private void ShowAddMultipleDialog()
    {
        MultipleUrls = string.Empty;
        IsAddMultipleDialogOpen = true;
    }

    [RelayCommand]
    private void CloseAddMultipleDialog()
    {
        IsAddMultipleDialogOpen = false;
    }

    [RelayCommand]
    private async Task AddMultipleAsync()
    {
        if (string.IsNullOrWhiteSpace(MultipleUrls))
        {
            _logger.LogWarning("Attempted to add empty URLs");
            return;
        }

        try
        {
            var urlList = MultipleUrls
                .Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(url => !string.IsNullOrWhiteSpace(url))
                .ToList();

            if (urlList.Count == 0)
            {
                _logger.LogWarning("No valid URLs found in input");
                return;
            }

            await _queueManager.AddBatchToQueueAsync(urlList);
            _logger.LogInformation("Added {Count} URLs to queue", urlList.Count);
            IsAddMultipleDialogOpen = false;
            MultipleUrls = string.Empty;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to add multiple URLs to queue");
        }
    }

    [RelayCommand]
    private async Task ImportUrlsFromFileAsync()
    {
        try
        {
            _logger.LogInformation("Opening file picker for URL import");

            var topLevel = global::Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop
                ? desktop.MainWindow
                : null;

            if (topLevel == null)
            {
                _logger.LogError("Could not get top level window for file picker");
                return;
            }

            var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Import URLs from File",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("Text Files")
                    {
                        Patterns = new[] { "*.txt" }
                    },
                    new FilePickerFileType("CSV Files")
                    {
                        Patterns = new[] { "*.csv" }
                    },
                    new FilePickerFileType("All Files")
                    {
                        Patterns = new[] { "*.*" }
                    }
                }
            });

            if (files.Count == 0)
            {
                _logger.LogDebug("File picker cancelled by user");
                return;
            }

            var filePath = files[0].Path.LocalPath;
            _logger.LogInformation("Selected file for import: {FilePath}", filePath);

            var urls = await _batchImportService.ParseUrlFileAsync(filePath);

            if (urls.Count == 0)
            {
                _logger.LogWarning("No valid URLs found in file: {FilePath}", filePath);
                return;
            }

            var beforeCount = QueueItems.Count;
            await _queueManager.AddBatchToQueueAsync(urls);
            var afterCount = QueueItems.Count;
            var addedCount = afterCount - beforeCount;

            _logger.LogInformation(
                "Import completed: {ImportedCount} URLs imported from file, {AddedCount} URLs added to queue (duplicates skipped)",
                urls.Count,
                addedCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import URLs from file");
        }
    }

    #endregion

    #region Queue Control Commands

    [RelayCommand]
    private async Task StartQueueAsync()
    {
        try
        {
            await _queueManager.StartQueueAsync();
            _logger.LogInformation("Queue started");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start queue");
        }
    }

    [RelayCommand]
    private async Task StopQueueAsync()
    {
        try
        {
            await _queueManager.StopQueueAsync();
            _logger.LogInformation("Queue stopped");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to stop queue");
        }
    }

    [RelayCommand]
    private async Task PauseAllAsync()
    {
        try
        {
            await _queueManager.PauseAllAsync();
            _logger.LogInformation("All downloads paused");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to pause all downloads");
        }
    }

    [RelayCommand]
    private async Task ResumeAllAsync()
    {
        try
        {
            await _queueManager.ResumeAllAsync();
            _logger.LogInformation("All downloads resumed");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to resume all downloads");
        }
    }

    [RelayCommand]
    private async Task ClearCompletedAsync()
    {
        try
        {
            await _queueManager.ClearCompletedAsync();
            _logger.LogInformation("Cleared completed downloads");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to clear completed downloads");
        }
    }

    [RelayCommand]
    private async Task RetryAllFailedAsync()
    {
        try
        {
            await _queueManager.RetryAllFailedAsync();
            _logger.LogInformation("Retrying all failed downloads");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retry failed downloads");
        }
    }

    [RelayCommand]
    private async Task ClearAllAsync()
    {
        try
        {
            // TODO: Show confirmation dialog
            await _queueManager.ClearAllAsync();
            _logger.LogInformation("Cleared all queue items");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to clear queue");
        }
    }

    #endregion

    #region Item Commands

    [RelayCommand]
    private async Task PauseAsync(Guid queueId)
    {
        try
        {
            await _queueManager.PauseDownloadAsync(queueId);
            _logger.LogDebug("Paused download: {QueueId}", queueId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to pause download: {QueueId}", queueId);
        }
    }

    [RelayCommand]
    private async Task ResumeAsync(Guid queueId)
    {
        try
        {
            await _queueManager.ResumeDownloadAsync(queueId);
            _logger.LogDebug("Resumed download: {QueueId}", queueId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to resume download: {QueueId}", queueId);
        }
    }

    [RelayCommand]
    private async Task CancelAsync(Guid queueId)
    {
        try
        {
            await _queueManager.CancelDownloadAsync(queueId);
            _logger.LogDebug("Cancelled download: {QueueId}", queueId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to cancel download: {QueueId}", queueId);
        }
    }

    [RelayCommand]
    private async Task RetryAsync(Guid queueId)
    {
        try
        {
            await _queueManager.RetryDownloadAsync(queueId);
            _logger.LogDebug("Retrying download: {QueueId}", queueId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retry download: {QueueId}", queueId);
        }
    }

    [RelayCommand]
    private async Task RemoveAsync(Guid queueId)
    {
        try
        {
            await _queueManager.RemoveFromQueueAsync(queueId);
            _logger.LogDebug("Removed from queue: {QueueId}", queueId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to remove from queue: {QueueId}", queueId);
        }
    }

    #endregion

    #region Reordering Commands

    [RelayCommand]
    private async Task MoveUpAsync(Guid queueId)
    {
        try
        {
            await _queueManager.MoveUpAsync(queueId);
            _logger.LogDebug("Moved up: {QueueId}", queueId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to move up: {QueueId}", queueId);
        }
    }

    [RelayCommand]
    private async Task MoveDownAsync(Guid queueId)
    {
        try
        {
            await _queueManager.MoveDownAsync(queueId);
            _logger.LogDebug("Moved down: {QueueId}", queueId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to move down: {QueueId}", queueId);
        }
    }

    [RelayCommand]
    private async Task MoveToTopAsync()
    {
        if (SelectedItem == null) return;

        try
        {
            await _queueManager.MoveToTopAsync(SelectedItem.QueueId);
            _logger.LogDebug("Moved to top: {QueueId}", SelectedItem.QueueId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to move to top: {QueueId}", SelectedItem.QueueId);
        }
    }

    [RelayCommand]
    private async Task MoveToBottomAsync()
    {
        if (SelectedItem == null) return;

        try
        {
            await _queueManager.MoveToBottomAsync(SelectedItem.QueueId);
            _logger.LogDebug("Moved to bottom: {QueueId}", SelectedItem.QueueId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to move to bottom: {QueueId}", SelectedItem.QueueId);
        }
    }

    #endregion

    #region Priority Commands

    [RelayCommand]
    private async Task SetPriorityHighAsync()
    {
        if (SelectedItem == null) return;

        try
        {
            await _queueManager.SetPriorityAsync(SelectedItem.QueueId, DownloadPriority.High);
            _logger.LogDebug("Set priority to High: {QueueId}", SelectedItem.QueueId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to set priority: {QueueId}", SelectedItem.QueueId);
        }
    }

    [RelayCommand]
    private async Task SetPriorityNormalAsync()
    {
        if (SelectedItem == null) return;

        try
        {
            await _queueManager.SetPriorityAsync(SelectedItem.QueueId, DownloadPriority.Normal);
            _logger.LogDebug("Set priority to Normal: {QueueId}", SelectedItem.QueueId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to set priority: {QueueId}", SelectedItem.QueueId);
        }
    }

    [RelayCommand]
    private async Task SetPriorityLowAsync()
    {
        if (SelectedItem == null) return;

        try
        {
            await _queueManager.SetPriorityAsync(SelectedItem.QueueId, DownloadPriority.Low);
            _logger.LogDebug("Set priority to Low: {QueueId}", SelectedItem.QueueId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to set priority: {QueueId}", SelectedItem.QueueId);
        }
    }

    #endregion

    #region Helper Methods

    private static string FormatBytes(long bytes)
    {
        if (bytes == 0) return "0 B";
        string[] sizes = { "B", "KB", "MB", "GB", "TB" };
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len /= 1024;
        }
        return $"{len:0.##} {sizes[order]}";
    }

    #endregion
}
