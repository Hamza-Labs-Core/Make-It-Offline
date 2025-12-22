using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.Views;

namespace MakeItOffline.Avalonia.ViewModels;

/// <summary>
/// View modes for the video library
/// </summary>
public enum ViewMode
{
    List,
    Gallery
}

/// <summary>
/// ViewModel for the Video Library Browser
/// Supports 100k+ videos with virtualization and paged loading
/// </summary>
public partial class LibraryViewModel : ViewModelBase
{
    private readonly IVideoRepository _videoRepository;
    private readonly MakeItOfflineDbContext _dbContext;
    private readonly ILoggerService _logger;

    // Page size for incremental loading (balance between performance and UX)
    private const int PageSize = 50;

    [ObservableProperty]
    private ObservableCollection<Video> _videos = new();

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private VideoSortBy _selectedSort = VideoSortBy.DateDownloaded;

    [ObservableProperty]
    private bool _sortDescending = true;

    [ObservableProperty]
    private DownloadStatus? _statusFilter = null;

    [ObservableProperty]
    private int _totalCount;

    [ObservableProperty]
    private int _loadedCount;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private bool _isLoadingMore;

    [ObservableProperty]
    private bool _hasMore;

    [ObservableProperty]
    private Video? _selectedVideo;

    // Sidebar properties
    [ObservableProperty]
    private bool _isSidebarVisible = true;

    [ObservableProperty]
    private string _tagSearchQuery = string.Empty;

    [ObservableProperty]
    private ObservableCollection<TagViewModel> _allTags = new();

    [ObservableProperty]
    private ObservableCollection<TagViewModel> _filteredTags = new();

    [ObservableProperty]
    private FolderTreeViewModel? _folderTreeViewModel;

    [ObservableProperty]
    private bool _isFavoritesFilter = false;

    // View mode property
    [ObservableProperty]
    private ViewMode _currentViewMode = ViewMode.List;

    private CancellationTokenSource? _searchCts;

    public LibraryViewModel() : this(null, null)
    {
    }

    public LibraryViewModel(IVideoRepository? videoRepository = null, MakeItOfflineDbContext? dbContext = null)
    {
        _logger = LoggerService.ForContext<LibraryViewModel>();
        _dbContext = dbContext ?? new MakeItOfflineDbContext();
        _videoRepository = videoRepository ?? new VideoRepository(_dbContext);

        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        await LoadInitialDataAsync();
    }

    private async Task LoadInitialDataAsync()
    {
        IsLoading = true;

        try
        {
            Videos.Clear();

            IEnumerable<Video> firstPage;

            if (IsFavoritesFilter)
            {
                // Get favorites count and load favorites
                TotalCount = await _videoRepository.GetFavoritesCountAsync();
                firstPage = await _videoRepository.GetFavoritesAsync(skip: 0, take: PageSize);
            }
            else
            {
                // Get total count
                TotalCount = await _videoRepository.GetTotalCountAsync(StatusFilter);

                // Load first page
                firstPage = await _videoRepository.GetPagedAsync(
                    skip: 0,
                    take: PageSize,
                    sortBy: SelectedSort,
                    descending: SortDescending,
                    statusFilter: StatusFilter);
            }

            var thumbnailSampleCount = 0;
            foreach (var video in firstPage)
            {
                Videos.Add(video);

                // [THUMBNAIL DEBUG] Log first 5 thumbnail URLs for diagnostic purposes
                if (thumbnailSampleCount < 5)
                {
                    var titleLength = video.Title?.Length ?? 0;
                    _logger.LogInformation("[THUMBNAIL] Video: {Title}, ThumbnailUrl: {ThumbnailUrl}",
                        video.Title?.Substring(0, Math.Min(50, titleLength)),
                        video.ThumbnailUrl ?? "(null)");
                    thumbnailSampleCount++;
                }
            }

            LoadedCount = Videos.Count;
            HasMore = LoadedCount < TotalCount;

            // [THUMBNAIL DEBUG] Summary
            var videosWithThumbnails = firstPage.Count(v => !string.IsNullOrEmpty(v.ThumbnailUrl));
            _logger.LogInformation("[THUMBNAIL] Loaded {Count} videos, {WithThumbnails} have thumbnail URLs ({Percentage:F1}%)",
                firstPage.Count(), videosWithThumbnails, (videosWithThumbnails * 100.0 / Math.Max(1, firstPage.Count())));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading initial library data");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task LoadMoreAsync()
    {
        if (IsLoadingMore || !HasMore)
            return;

        IsLoadingMore = true;

        try
        {
            IEnumerable<Video> nextPage;

            if (IsFavoritesFilter)
            {
                nextPage = await _videoRepository.GetFavoritesAsync(
                    skip: LoadedCount,
                    take: PageSize);
            }
            else if (string.IsNullOrWhiteSpace(SearchQuery))
            {
                nextPage = await _videoRepository.GetPagedAsync(
                    skip: LoadedCount,
                    take: PageSize,
                    sortBy: SelectedSort,
                    descending: SortDescending,
                    statusFilter: StatusFilter);
            }
            else
            {
                nextPage = await _videoRepository.SearchPagedAsync(
                    searchQuery: SearchQuery,
                    skip: LoadedCount,
                    take: PageSize,
                    sortBy: SelectedSort,
                    descending: SortDescending,
                    statusFilter: StatusFilter);
            }

            foreach (var video in nextPage)
            {
                Videos.Add(video);
            }

            LoadedCount = Videos.Count;
            HasMore = LoadedCount < TotalCount;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading more videos. Current count: {Count}", LoadedCount);
        }
        finally
        {
            IsLoadingMore = false;
        }
    }

    [RelayCommand]
    private async Task SearchAsync()
    {
        // Cancel any ongoing search
        _searchCts?.Cancel();
        _searchCts = new CancellationTokenSource();
        var token = _searchCts.Token;

        // Debounce: wait a bit before searching
        await Task.Delay(300, token);

        if (token.IsCancellationRequested)
            return;

        IsLoading = true;

        try
        {
            Videos.Clear();

            if (string.IsNullOrWhiteSpace(SearchQuery))
            {
                // No search query - load normal paged data
                await LoadInitialDataAsync();
            }
            else
            {
                // Search with query
                TotalCount = await _videoRepository.GetSearchCountAsync(SearchQuery, StatusFilter);

                var results = await _videoRepository.SearchPagedAsync(
                    searchQuery: SearchQuery,
                    skip: 0,
                    take: PageSize,
                    sortBy: SelectedSort,
                    descending: SortDescending,
                    statusFilter: StatusFilter);

                foreach (var video in results)
                {
                    Videos.Add(video);
                }

                LoadedCount = Videos.Count;
                HasMore = LoadedCount < TotalCount;
            }
        }
        catch (OperationCanceledException)
        {
            // Search was cancelled, ignore
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Search failed. Query: {Query}", SearchQuery);
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task ApplyFilterAsync()
    {
        await LoadInitialDataAsync();
    }

    [RelayCommand]
    private async Task ChangeSortAsync(VideoSortBy sortBy)
    {
        if (SelectedSort == sortBy)
        {
            // Toggle sort direction if same sort option selected
            SortDescending = !SortDescending;
        }
        else
        {
            SelectedSort = sortBy;
            SortDescending = true; // Default to descending for new sort
        }

        await LoadInitialDataAsync();
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        await LoadInitialDataAsync();
    }

    [RelayCommand]
    private void ScanFiles()
    {
        var fileScannerWindow = new FileScannerView();

        // Subscribe to scan completed event to refresh library
        fileScannerWindow.ScanCompleted += async (sender, args) =>
        {
            _logger.LogInformation("File scan completed from Library view - refreshing...");
            await RefreshAsync();
        };

        fileScannerWindow.Show();
        _logger.LogInformation("Opened file scanner from Library view");
    }

    // Video action commands

    [RelayCommand(CanExecute = nameof(CanExecuteVideoAction))]
    private async Task DeleteVideoAsync(Video? video)
    {
        video ??= SelectedVideo;
        if (video == null)
            return;

        try
        {
            await _videoRepository.DeleteAsync(video.Id);
            Videos.Remove(video);
            TotalCount--;
            LoadedCount = Videos.Count;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting video: {VideoId}", video.Id);
        }
    }

    [RelayCommand(CanExecute = nameof(CanExecuteVideoAction))]
    private void OpenVideoFile(Video? video)
    {
        video ??= SelectedVideo;
        if (video?.FilePath == null)
            return;

        // Check if file exists before trying to open it
        if (!System.IO.File.Exists(video.FilePath))
        {
            _logger.LogWarning("Video file not found at: {FilePath}", video.FilePath);
            return;
        }

        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = video.FilePath,
                UseShellExecute = true
            };
            System.Diagnostics.Process.Start(psi);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error opening video file: {FilePath}", video.FilePath);
        }
    }

    [RelayCommand(CanExecute = nameof(CanExecuteVideoAction))]
    private void OpenVideoFolder(Video? video)
    {
        video ??= SelectedVideo;
        if (video?.FilePath == null)
            return;

        try
        {
            var directory = System.IO.Path.GetDirectoryName(video.FilePath);
            if (directory == null)
                return;

            // Check if directory exists before trying to open it
            if (!System.IO.Directory.Exists(directory))
            {
                _logger.LogWarning("Directory not found at: {Directory}", directory);
                return;
            }

            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = directory,
                UseShellExecute = true
            };
            System.Diagnostics.Process.Start(psi);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error opening folder for video: {VideoId}", video.Id);
        }
    }

    [RelayCommand(CanExecute = nameof(CanExecuteVideoAction))]
    private async Task ReDownloadVideoAsync(Video? video)
    {
        video ??= SelectedVideo;
        if (video == null)
            return;

        try
        {
            // Update status to queued for re-download
            video.Status = DownloadStatus.Queued;
            video.FilePath = null;
            video.FileSizeBytes = null;
            await _videoRepository.UpdateAsync(video);

            _logger.LogInformation("Video {Title} queued for re-download", video.Title);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error queuing video for re-download: {VideoId}", video.Id);
        }
    }

    [RelayCommand]
    private async Task ToggleFavoriteAsync(Video video)
    {
        if (video == null)
            return;

        try
        {
            await _videoRepository.ToggleFavoriteAsync(video.Id);

            var updatedVideo = await _videoRepository.GetByIdAsync(video.Id);
            if (updatedVideo != null)
            {
                video.IsFavorite = updatedVideo.IsFavorite;
                video.FavoriteChangedAt = updatedVideo.FavoriteChangedAt;
            }

            _logger.LogInformation("Toggled favorite for video {Title}: {IsFavorite}",
                video.Title, video.IsFavorite);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error toggling favorite for video: {VideoId}", video.Id);
        }
    }

    private bool CanExecuteVideoAction() => SelectedVideo != null;

    partial void OnSelectedVideoChanged(Video? value)
    {
        // Update command states when selection changes
        DeleteVideoCommand.NotifyCanExecuteChanged();
        OpenVideoFileCommand.NotifyCanExecuteChanged();
        OpenVideoFolderCommand.NotifyCanExecuteChanged();
        ReDownloadVideoCommand.NotifyCanExecuteChanged();
    }

    partial void OnSearchQueryChanged(string value)
    {
        // Trigger search when query changes
        _ = SearchAsync();
    }

    // Sidebar commands and methods
    [RelayCommand]
    private void ToggleSidebar()
    {
        IsSidebarVisible = !IsSidebarVisible;
    }

    [RelayCommand]
    private void ManageTags()
    {
        // Open tag manager dialog
        _logger.LogInformation("Opening tag manager");
    }

    partial void OnTagSearchQueryChanged(string value)
    {
        FilterTags();
    }

    private void FilterTags()
    {
        if (string.IsNullOrWhiteSpace(TagSearchQuery))
        {
            FilteredTags = new ObservableCollection<TagViewModel>(AllTags);
        }
        else
        {
            var filtered = AllTags.Where(t =>
                t.Name.Contains(TagSearchQuery, StringComparison.OrdinalIgnoreCase));
            FilteredTags = new ObservableCollection<TagViewModel>(filtered);
        }
    }

    // View mode commands
    [RelayCommand]
    private void ToggleViewMode()
    {
        CurrentViewMode = CurrentViewMode == ViewMode.List ? ViewMode.Gallery : ViewMode.List;
        _logger.LogInformation("View mode toggled to: {ViewMode}", CurrentViewMode);
    }
}
