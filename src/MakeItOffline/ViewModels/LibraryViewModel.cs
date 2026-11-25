using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.Views;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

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
    private readonly IDbContextFactory<MakeItOfflineDbContext> _contextFactory;
    private readonly ILoggerService _logger;

    // Pagination constants and defaults
    private const int DefaultPageSize = 25;
    public static readonly int[] PageSizeOptions = { 10, 25, 50, 100 };

    [ObservableProperty]
    private int _pageSize = DefaultPageSize;

    [ObservableProperty]
    private int _currentPage = 1;

    [ObservableProperty]
    private int _totalPages = 1;

    [ObservableProperty]
    private ObservableCollection<Video> _videos = new();

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    private bool _isChangingSort;

    private int? _pendingPage;

    /// <summary>
    /// The playlist whose videos are shown, if any.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFilteredBySource))]
    private Playlist? _playlistFilter;

    /// <summary>
    /// Whether only the videos of one channel or playlist are shown.
    /// </summary>
    public bool IsFilteredBySource => SelectedChannel != null || PlaylistFilter != null;

    [ObservableProperty]
    private VideoSortBy _selectedSort = VideoSortBy.DateDownloaded;

    [ObservableProperty]
    private bool _sortDescending = true;

    [ObservableProperty]
    private Models.Data.DownloadStatus? _statusFilter = null;

    [ObservableProperty]
    private int _totalCount;

    [ObservableProperty]
    private int _loadedCount;

    [ObservableProperty]
    private bool _isLoading;

    // Computed pagination properties
    public bool CanGoFirst => CurrentPage > 1 && !IsLoading;
    public bool CanGoPrevious => CurrentPage > 1 && !IsLoading;
    public bool CanGoNext => CurrentPage < TotalPages && !IsLoading;
    public bool CanGoLast => CurrentPage < TotalPages && !IsLoading;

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

    // Channel sidebar properties
    [ObservableProperty]
    private ObservableCollection<Channel> _channels = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFilteredBySource))]
    private Channel? _selectedChannel;

    [ObservableProperty]
    private bool _isFavoritesFilter = false;

    [ObservableProperty]
    private bool _isDownloadedFilter = false;

    [ObservableProperty]
    private bool _isNotDownloadedFilter = false;

    // View mode property
    [ObservableProperty]
    private ViewMode _currentViewMode = ViewMode.List;

    // Batch selection properties
    [ObservableProperty]
    private bool _isSelectionMode = false;

    [ObservableProperty]
    private ObservableCollection<Video> _selectedVideos = new();

    [ObservableProperty]
    private int _selectedCount;

    [ObservableProperty]
    private bool _isPerformingBatchOperation = false;

    [ObservableProperty]
    private string? _batchOperationStatus;

    [ObservableProperty]
    private double _batchOperationProgress;

    private CancellationTokenSource? _searchCts;
    private readonly IBatchOperationService? _batchOperationService;

    public LibraryViewModel() : this(null, null, null)
    {
    }

    public LibraryViewModel(
        IVideoRepository? videoRepository = null,
        IDbContextFactory<MakeItOfflineDbContext>? contextFactory = null,
        IBatchOperationService? batchOperationService = null)
    {
        _logger = LoggerService.ForContext<LibraryViewModel>();
        _contextFactory = contextFactory ?? new SimpleDbContextFactory();
        _videoRepository = videoRepository ?? new VideoRepository(_contextFactory);

        // Initialize folder repository and folder tree view model
        var folderRepository = new FolderRepository(_contextFactory);
        FolderTreeViewModel = new FolderTreeViewModel(folderRepository);

        // Initialize batch operation service if not provided
        if (batchOperationService == null)
        {
            var tagRepository = new TagRepository(_contextFactory);
            var collectionRepository = new CollectionRepository(_contextFactory);
            _batchOperationService = new BatchOperationService(
                _videoRepository,
                tagRepository,
                collectionRepository,
                folderRepository,
                _logger);
        }
        else
        {
            _batchOperationService = batchOperationService;
        }

        // Subscribe to SelectedVideos collection changes
        SelectedVideos.CollectionChanged += (s, e) =>
        {
            SelectedCount = SelectedVideos.Count;
            UpdateBatchCommandStates();
        };

        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        // Load channels for sidebar
        await LoadChannelsAsync();

        // Load folders in sidebar (if still used)
        if (FolderTreeViewModel != null)
        {
            await FolderTreeViewModel.LoadFoldersCommand.ExecuteAsync(null);
        }

        await LoadInitialDataAsync();
    }

    private async Task LoadChannelsAsync()
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var channels = await context.Channels
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .ToListAsync();

            Channels.Clear();
            foreach (var channel in channels)
            {
                Channels.Add(channel);
            }

            _logger.LogInformation("Loaded {Count} channels for sidebar", Channels.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading channels");
        }
    }

    partial void OnSelectedChannelChanged(Channel? value)
    {
        if (value != null)
        {
            PlaylistFilter = null;
        }

        // Refresh the video list when channel selection changes
        _ = LoadPageAsync(1);
    }


    /// <summary>
    /// Sets the channel filter by channel ID. Used when navigating from subscriptions.
    /// </summary>
    public async Task SetChannelFilterAsync(int channelId)
    {
        try
        {
            // Make sure channels are loaded
            if (!Channels.Any())
            {
                await LoadChannelsAsync();
            }

            // Find the channel by ID
            var channel = Channels.FirstOrDefault(c => c.Id == channelId);
            if (channel != null)
            {
                SelectedChannel = channel;
                _logger.LogInformation("Channel filter set to {ChannelName} (ID: {ChannelId})", channel.Name, channelId);
            }
            else
            {
                // Channel not in sidebar list - load it from database
                await using var context = await _contextFactory.CreateDbContextAsync();
                channel = await context.Channels.AsNoTracking().FirstOrDefaultAsync(c => c.Id == channelId);
                if (channel != null)
                {
                    Channels.Add(channel);
                    SelectedChannel = channel;
                    _logger.LogInformation("Loaded and set channel filter to {ChannelName} (ID: {ChannelId})", channel.Name, channelId);
                }
                else
                {
                    _logger.LogWarning("Channel with ID {ChannelId} not found", channelId);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting channel filter for ID {ChannelId}", channelId);
        }
    }

    /// <summary>
    /// Sets the playlist filter by playlist ID. Used when navigating from subscriptions.
    /// </summary>
    public async Task SetPlaylistFilterAsync(int playlistId)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var playlist = await context.Playlists.AsNoTracking().FirstOrDefaultAsync(p => p.Id == playlistId);
            if (playlist == null)
            {
                _logger.LogWarning("Playlist with ID {PlaylistId} not found", playlistId);
                return;
            }

            SelectedChannel = null;
            PlaylistFilter = playlist;
            _logger.LogInformation("Showing playlist {PlaylistName} (ID: {PlaylistId})", playlist.Name, playlistId);
            await LoadInitialDataAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting playlist filter for ID {PlaylistId}", playlistId);
        }
    }

    [RelayCommand]
    private void ClearChannelFilter()
    {
        var wasPlaylist = PlaylistFilter != null;
        PlaylistFilter = null;

        // Clearing the channel reloads by itself
        if (SelectedChannel != null)
        {
            SelectedChannel = null;
        }
        else if (wasPlaylist)
        {
            _ = LoadInitialDataAsync();
        }
    }

    private async Task LoadInitialDataAsync()
    {
        CurrentPage = 1;
        await LoadPageAsync(1);
    }

    private async Task LoadPageAsync(int page)
    {
        if (IsLoading)
        {
            // Load again with the newest filters when the current load is done
            _pendingPage = page;
            return;
        }

        IsLoading = true;

        try
        {
            Videos.Clear();
            var skip = (page - 1) * PageSize;

            IEnumerable<Video> pageVideos;
            int? channelIdFilter = SelectedChannel?.Id;

            if (IsFavoritesFilter)
            {
                TotalCount = await _videoRepository.GetFavoritesCountAsync();
                pageVideos = await _videoRepository.GetFavoritesAsync(skip: skip, take: PageSize);
            }
            else if (IsDownloadedFilter)
            {
                // Filter by downloaded status (FilePath is not null)
                TotalCount = await GetDownloadedCountAsync(true);
                pageVideos = await GetDownloadedPagedAsync(true, skip, PageSize);
            }
            else if (IsNotDownloadedFilter)
            {
                // Filter by not downloaded status (FilePath is null)
                TotalCount = await GetDownloadedCountAsync(false);
                pageVideos = await GetDownloadedPagedAsync(false, skip, PageSize);
            }
            else if (channelIdFilter.HasValue)
            {
                // Filter by selected channel
                TotalCount = await GetChannelVideoCountAsync(channelIdFilter.Value);
                pageVideos = await GetChannelVideosPagedAsync(channelIdFilter.Value, skip, PageSize);
            }
            else if (PlaylistFilter is { } playlist)
            {
                await using var context = await _contextFactory.CreateDbContextAsync();
                var links = context.PlaylistVideos.AsNoTracking().Where(pv => pv.PlaylistId == playlist.Id);
                TotalCount = await links.CountAsync();
                pageVideos = await links
                    .OrderBy(pv => pv.Position)
                    .Select(pv => pv.Video)
                    .Skip(skip)
                    .Take(PageSize)
                    .ToListAsync();
            }
            else if (!string.IsNullOrWhiteSpace(SearchQuery))
            {
                TotalCount = await _videoRepository.GetSearchCountAsync(SearchQuery, StatusFilter);
                pageVideos = await _videoRepository.SearchPagedAsync(
                    searchQuery: SearchQuery,
                    skip: skip,
                    take: PageSize,
                    sortBy: SelectedSort,
                    descending: SortDescending,
                    statusFilter: StatusFilter);
            }
            else
            {
                TotalCount = await _videoRepository.GetTotalCountAsync(StatusFilter);
                pageVideos = await _videoRepository.GetPagedAsync(
                    skip: skip,
                    take: PageSize,
                    sortBy: SelectedSort,
                    descending: SortDescending,
                    statusFilter: StatusFilter);
            }

            foreach (var video in pageVideos)
            {
                Videos.Add(video);
            }

            CurrentPage = page;
            TotalPages = Math.Max(1, (int)Math.Ceiling((double)TotalCount / PageSize));
            LoadedCount = Videos.Count;

            UpdatePaginationCommands();

            _logger.LogInformation("Loaded page {Page}/{TotalPages}, {Count} videos (Channel: {Channel})",
                page, TotalPages, Videos.Count, SelectedChannel?.Name ?? "All");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading page {Page}", page);
        }
        finally
        {
            IsLoading = false;
        }

        if (_pendingPage is { } pending)
        {
            _pendingPage = null;
            await LoadPageAsync(pending);
        }
    }

    private async Task<int> GetChannelVideoCountAsync(int channelId)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Videos
            .AsNoTracking()
            .Where(v => v.ChannelId == channelId)
            .CountAsync();
    }

    private async Task<IEnumerable<Video>> GetChannelVideosPagedAsync(int channelId, int skip, int take)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var query = context.Videos
            .AsNoTracking()
            .Where(v => v.ChannelId == channelId);

        // Apply sorting
        query = SelectedSort switch
        {
            VideoSortBy.DateDownloaded => SortDescending
                ? query.OrderByDescending(v => v.DownloadedAt)
                : query.OrderBy(v => v.DownloadedAt),
            VideoSortBy.DateCreated => SortDescending
                ? query.OrderByDescending(v => v.CreatedAt)
                : query.OrderBy(v => v.CreatedAt),
            VideoSortBy.Title => SortDescending
                ? query.OrderByDescending(v => v.Title)
                : query.OrderBy(v => v.Title),
            VideoSortBy.Duration => SortDescending
                ? query.OrderByDescending(v => (string)(object)v.Duration!)
                : query.OrderBy(v => (string)(object)v.Duration!),
            VideoSortBy.FileSize => SortDescending
                ? query.OrderByDescending(v => v.FileSizeBytes)
                : query.OrderBy(v => v.FileSizeBytes),
            VideoSortBy.Uploader => SortDescending
                ? query.OrderByDescending(v => v.Uploader)
                : query.OrderBy(v => v.Uploader),
            _ => query.OrderByDescending(v => v.DownloadedAt)
        };

        return await query.Skip(skip).Take(take).ToListAsync();
    }

    private async Task<int> GetDownloadedCountAsync(bool isDownloaded)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Videos
            .AsNoTracking()
            .Where(v => isDownloaded ? v.FilePath != null : v.FilePath == null)
            .CountAsync();
    }

    private async Task<IEnumerable<Video>> GetDownloadedPagedAsync(bool isDownloaded, int skip, int take)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var query = context.Videos
            .AsNoTracking()
            .Where(v => isDownloaded ? v.FilePath != null : v.FilePath == null);

        // Apply sorting
        query = SelectedSort switch
        {
            VideoSortBy.DateDownloaded => SortDescending
                ? query.OrderByDescending(v => v.DownloadedAt)
                : query.OrderBy(v => v.DownloadedAt),
            VideoSortBy.DateCreated => SortDescending
                ? query.OrderByDescending(v => v.CreatedAt)
                : query.OrderBy(v => v.CreatedAt),
            VideoSortBy.Title => SortDescending
                ? query.OrderByDescending(v => v.Title)
                : query.OrderBy(v => v.Title),
            VideoSortBy.Duration => SortDescending
                ? query.OrderByDescending(v => (string)(object)v.Duration!)
                : query.OrderBy(v => (string)(object)v.Duration!),
            VideoSortBy.FileSize => SortDescending
                ? query.OrderByDescending(v => v.FileSizeBytes)
                : query.OrderBy(v => v.FileSizeBytes),
            VideoSortBy.Uploader => SortDescending
                ? query.OrderByDescending(v => v.Uploader)
                : query.OrderBy(v => v.Uploader),
            _ => query.OrderByDescending(v => v.DownloadedAt)
        };

        return await query.Skip(skip).Take(take).ToListAsync();
    }

    private void UpdatePaginationCommands()
    {
        OnPropertyChanged(nameof(CanGoFirst));
        OnPropertyChanged(nameof(CanGoPrevious));
        OnPropertyChanged(nameof(CanGoNext));
        OnPropertyChanged(nameof(CanGoLast));
        GoToFirstPageCommand.NotifyCanExecuteChanged();
        GoToPreviousPageCommand.NotifyCanExecuteChanged();
        GoToNextPageCommand.NotifyCanExecuteChanged();
        GoToLastPageCommand.NotifyCanExecuteChanged();
    }

    // Pagination commands
    [RelayCommand(CanExecute = nameof(CanGoFirst))]
    private async Task GoToFirstPageAsync()
    {
        await LoadPageAsync(1);
    }

    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private async Task GoToPreviousPageAsync()
    {
        if (CurrentPage > 1)
            await LoadPageAsync(CurrentPage - 1);
    }

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private async Task GoToNextPageAsync()
    {
        if (CurrentPage < TotalPages)
            await LoadPageAsync(CurrentPage + 1);
    }

    [RelayCommand(CanExecute = nameof(CanGoLast))]
    private async Task GoToLastPageAsync()
    {
        await LoadPageAsync(TotalPages);
    }

    [RelayCommand]
    private async Task GoToPageAsync(int page)
    {
        if (page >= 1 && page <= TotalPages)
            await LoadPageAsync(page);
    }

    partial void OnPageSizeChanged(int value)
    {
        // Recalculate total pages and reload
        TotalPages = Math.Max(1, (int)Math.Ceiling((double)TotalCount / value));
        // Adjust current page if it exceeds new total
        if (CurrentPage > TotalPages)
            CurrentPage = TotalPages;
        _ = LoadPageAsync(CurrentPage);
    }

    partial void OnSortDescendingChanged(bool value)
    {
        if (_isChangingSort)
            return;

        // Reload data with new sort direction
        _ = LoadPageAsync(CurrentPage);
    }

    partial void OnSelectedSortChanged(VideoSortBy value)
    {
        if (_isChangingSort)
            return;

        _logger.LogInformation("Library sort changed to {SortBy}", value);
        CurrentPage = 1;
        _ = LoadPageAsync(1);
    }

    [RelayCommand]
    private async Task SearchAsync()
    {
        // Cancel any ongoing search
        _searchCts?.Cancel();
        _searchCts = new CancellationTokenSource();
        var token = _searchCts.Token;

        // Debounce: wait a bit before searching
        try
        {
            await Task.Delay(300, token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (token.IsCancellationRequested)
            return;

        // Reset to first page and load
        CurrentPage = 1;
        await LoadPageAsync(1);
    }

    [RelayCommand]
    private async Task ApplyFilterAsync()
    {
        await LoadInitialDataAsync();
    }

    [RelayCommand]
    private async Task ChangeSortAsync(VideoSortBy sortBy)
    {
        // Field and direction change together, so reload once for both
        _isChangingSort = true;
        try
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
        }
        finally
        {
            _isChangingSort = false;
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

    [RelayCommand]
    private void OpenVideoFile(Video? video)
    {
        video ??= SelectedVideo;
        if (video?.FilePath == null)
        {
            _logger.LogDebug("OpenVideoFile: No video or file path");
            return;
        }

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
            SystemShell.Start(psi);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error opening video file: {FilePath}", video.FilePath);
        }
    }

    [RelayCommand]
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
            SystemShell.Start(psi);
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
            video.Status = Models.Data.DownloadStatus.Queued;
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
    private async Task AddToQueueAsync(Video? video)
    {
        video ??= SelectedVideo;
        if (video == null)
        {
            _logger.LogWarning("AddToQueue called with null video");
            return;
        }

        if (string.IsNullOrEmpty(video.Url))
        {
            _logger.LogWarning("Cannot add video to queue - URL is null or empty: {Title}", video.Title);
            return;
        }

        try
        {
            var queueManager = App.ServiceProvider?.GetService<IDownloadQueueManager>();
            if (queueManager != null)
            {
                await queueManager.AddToQueueAsync(video.Url, Models.DownloadPriority.Normal);
                _logger.LogInformation("Video added to queue: {Title}", video.Title);
            }
            else
            {
                _logger.LogError("DownloadQueueManager not available");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding video to queue: {VideoId}", video.Id);
        }
    }

    [RelayCommand]
    private void OpenInBrowser(Video? video)
    {
        video ??= SelectedVideo;
        if (video == null || string.IsNullOrWhiteSpace(video.Url))
            return;

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = video.Url,
                UseShellExecute = true
            };
            SystemShell.Start(psi);
            _logger.LogInformation("Opened video in browser: {Url}", video.Url);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error opening video in browser: {VideoId}", video.Id);
        }
    }

    [RelayCommand]
    private async Task ShowVideoDetailsAsync(Video? video)
    {
        video ??= SelectedVideo;
        if (video == null)
            return;

        try
        {
            var viewModel = new VideoInfoDialogViewModel(video);
            var dialog = new VideoInfoDialog(viewModel);

            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                await dialog.ShowDialog(desktop.MainWindow!);
            }

            _logger.LogDebug("Showed details dialog for video: {Title}", video.Title);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error showing video details: {VideoId}", video.Id);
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
                // Replace video in collection to trigger UI update (Video doesn't implement INotifyPropertyChanged)
                var index = Videos.IndexOf(video);
                if (index >= 0)
                {
                    Videos[index] = updatedVideo;
                }

                _logger.LogInformation("Toggled favorite for video {Title}: {IsFavorite}",
                    updatedVideo.Title, updatedVideo.IsFavorite);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error toggling favorite for video: {VideoId}", video.Id);
        }
    }

    private bool CanExecuteVideoAction(Video? video) => (video ?? SelectedVideo) != null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDeleteConfirmOpen))]
    private Video? _videoPendingDelete;

    public bool IsDeleteConfirmOpen => VideoPendingDelete != null;

    /// <summary>
    /// Ask before removing a video: it cannot be undone.
    /// </summary>
    [RelayCommand]
    private void RequestDeleteVideo(Video? video)
    {
        VideoPendingDelete = video ?? SelectedVideo;
    }

    [RelayCommand]
    private void CancelDeleteVideo()
    {
        VideoPendingDelete = null;
    }

    [RelayCommand]
    private async Task ConfirmDeleteVideoAsync()
    {
        var video = VideoPendingDelete;
        VideoPendingDelete = null;

        if (video == null)
            return;

        _logger.LogInformation("Removing video from library: {VideoId} {Title}", video.Id, video.Title);
        await DeleteVideoAsync(video);
    }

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

    partial void OnAllTagsChanged(ObservableCollection<TagViewModel> value)
    {
        FilterTags();
    }

    partial void OnTagSearchQueryChanged(string value)
    {
        if (value == null)
        {
            TagSearchQuery = string.Empty;
            return;
        }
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
            var query = TagSearchQuery.Trim();
            var filtered = AllTags.Where(t =>
                t.Name.Contains(query, StringComparison.OrdinalIgnoreCase));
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

    // Batch selection commands
    [RelayCommand]
    private void ToggleSelectionMode()
    {
        IsSelectionMode = !IsSelectionMode;
        if (!IsSelectionMode)
        {
            // Clear selection when exiting selection mode
            SelectedVideos.Clear();
        }
        _logger.LogInformation("Selection mode: {IsSelectionMode}", IsSelectionMode);
    }

    [RelayCommand]
    private void SelectAll()
    {
        SelectedVideos.Clear();
        foreach (var video in Videos)
        {
            SelectedVideos.Add(video);
        }
        _logger.LogInformation("Selected all {Count} videos", SelectedVideos.Count);
    }

    [RelayCommand]
    private void ClearSelection()
    {
        SelectedVideos.Clear();
        _logger.LogInformation("Cleared selection");
    }

    [RelayCommand]
    private void ToggleVideoSelection(Video video)
    {
        if (SelectedVideos.Contains(video))
        {
            SelectedVideos.Remove(video);
        }
        else
        {
            SelectedVideos.Add(video);
        }
    }

    // Batch operation commands
    [RelayCommand(CanExecute = nameof(CanExecuteBatchOperation))]
    private async Task DeleteSelectedAsync()
    {
        if (_batchOperationService == null || SelectedVideos.Count == 0)
            return;

        IsPerformingBatchOperation = true;
        BatchOperationStatus = $"Deleting {SelectedVideos.Count} videos...";

        try
        {
            var progress = new Progress<BatchOperationProgress>(p =>
            {
                BatchOperationProgress = p.PercentageComplete;
                BatchOperationStatus = $"{p.Status} ({p.CompletedItems}/{p.TotalItems})";
            });

            var videoIds = SelectedVideos.Select(v => v.Id).ToList();
            var deletedCount = await _batchOperationService.DeleteVideosAsync(videoIds, progress);

            // Remove deleted videos from UI
            foreach (var video in SelectedVideos.ToList())
            {
                Videos.Remove(video);
            }

            TotalCount -= deletedCount;
            LoadedCount = Videos.Count;
            SelectedVideos.Clear();

            _logger.LogInformation("Batch delete completed: {DeletedCount} videos deleted", deletedCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during batch delete");
            BatchOperationStatus = "Delete failed";
        }
        finally
        {
            IsPerformingBatchOperation = false;
            BatchOperationStatus = null;
            BatchOperationProgress = 0;
        }
    }

    [RelayCommand(CanExecute = nameof(CanExecuteBatchOperation))]
    private async Task AddToCollectionAsync(int collectionId)
    {
        if (_batchOperationService == null || SelectedVideos.Count == 0)
            return;

        IsPerformingBatchOperation = true;
        BatchOperationStatus = $"Adding {SelectedVideos.Count} videos to collection...";

        try
        {
            var progress = new Progress<BatchOperationProgress>(p =>
            {
                BatchOperationProgress = p.PercentageComplete;
                BatchOperationStatus = $"{p.Status} ({p.CompletedItems}/{p.TotalItems})";
            });

            var videoIds = SelectedVideos.Select(v => v.Id).ToList();
            var addedCount = await _batchOperationService.AddToCollectionAsync(videoIds, collectionId, progress);

            _logger.LogInformation("Batch add to collection completed: {AddedCount} videos added", addedCount);
            SelectedVideos.Clear();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding videos to collection");
            BatchOperationStatus = "Add to collection failed";
        }
        finally
        {
            IsPerformingBatchOperation = false;
            BatchOperationStatus = null;
            BatchOperationProgress = 0;
        }
    }

    [RelayCommand(CanExecute = nameof(CanExecuteBatchOperation))]
    private async Task AddTagsAsync(IEnumerable<int> tagIds)
    {
        if (_batchOperationService == null || SelectedVideos.Count == 0)
            return;

        IsPerformingBatchOperation = true;
        BatchOperationStatus = $"Adding tags to {SelectedVideos.Count} videos...";

        try
        {
            var progress = new Progress<BatchOperationProgress>(p =>
            {
                BatchOperationProgress = p.PercentageComplete;
                BatchOperationStatus = $"{p.Status} ({p.CompletedItems}/{p.TotalItems})";
            });

            var videoIds = SelectedVideos.Select(v => v.Id).ToList();
            var taggedCount = await _batchOperationService.AddTagsAsync(videoIds, tagIds, progress);

            _logger.LogInformation("Batch add tags completed: {TaggedCount} videos tagged", taggedCount);
            SelectedVideos.Clear();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding tags to videos");
            BatchOperationStatus = "Add tags failed";
        }
        finally
        {
            IsPerformingBatchOperation = false;
            BatchOperationStatus = null;
            BatchOperationProgress = 0;
        }
    }

    [RelayCommand(CanExecute = nameof(CanExecuteBatchOperation))]
    private async Task MoveToFolderAsync(int? folderId)
    {
        if (_batchOperationService == null || SelectedVideos.Count == 0)
            return;

        IsPerformingBatchOperation = true;
        BatchOperationStatus = $"Moving {SelectedVideos.Count} videos to folder...";

        try
        {
            var progress = new Progress<BatchOperationProgress>(p =>
            {
                BatchOperationProgress = p.PercentageComplete;
                BatchOperationStatus = $"{p.Status} ({p.CompletedItems}/{p.TotalItems})";
            });

            var videoIds = SelectedVideos.Select(v => v.Id).ToList();
            var movedCount = await _batchOperationService.MoveToFolderAsync(videoIds, folderId, progress);

            _logger.LogInformation("Batch move to folder completed: {MovedCount} videos moved", movedCount);
            SelectedVideos.Clear();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error moving videos to folder");
            BatchOperationStatus = "Move to folder failed";
        }
        finally
        {
            IsPerformingBatchOperation = false;
            BatchOperationStatus = null;
            BatchOperationProgress = 0;
        }
    }

    [RelayCommand(CanExecute = nameof(CanExecuteBatchOperation))]
    private async Task ExportSelectedAsync(string exportPath)
    {
        if (_batchOperationService == null || SelectedVideos.Count == 0)
            return;

        IsPerformingBatchOperation = true;
        BatchOperationStatus = $"Exporting {SelectedVideos.Count} videos...";

        try
        {
            var progress = new Progress<BatchOperationProgress>(p =>
            {
                BatchOperationProgress = p.PercentageComplete;
                BatchOperationStatus = $"{p.Status} ({p.CompletedItems}/{p.TotalItems})";
            });

            var videoIds = SelectedVideos.Select(v => v.Id).ToList();
            var exportedCount = await _batchOperationService.ExportMetadataAsync(videoIds, exportPath, progress);

            _logger.LogInformation("Batch export completed: {ExportedCount} videos exported", exportedCount);
            SelectedVideos.Clear();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting videos");
            BatchOperationStatus = "Export failed";
        }
        finally
        {
            IsPerformingBatchOperation = false;
            BatchOperationStatus = null;
            BatchOperationProgress = 0;
        }
    }

    [RelayCommand(CanExecute = nameof(CanExecuteBatchOperation))]
    private async Task ReDownloadSelectedAsync()
    {
        if (_batchOperationService == null || SelectedVideos.Count == 0)
            return;

        IsPerformingBatchOperation = true;
        BatchOperationStatus = $"Queueing {SelectedVideos.Count} videos for re-download...";

        try
        {
            var progress = new Progress<BatchOperationProgress>(p =>
            {
                BatchOperationProgress = p.PercentageComplete;
                BatchOperationStatus = $"{p.Status} ({p.CompletedItems}/{p.TotalItems})";
            });

            var videoIds = SelectedVideos.Select(v => v.Id).ToList();
            var queuedCount = await _batchOperationService.ReDownloadVideosAsync(videoIds, progress);

            _logger.LogInformation("Batch re-download queued: {QueuedCount} videos queued", queuedCount);
            SelectedVideos.Clear();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error queueing videos for re-download");
            BatchOperationStatus = "Re-download queue failed";
        }
        finally
        {
            IsPerformingBatchOperation = false;
            BatchOperationStatus = null;
            BatchOperationProgress = 0;
        }
    }

    private bool CanExecuteBatchOperation() => SelectedVideos.Count > 0 && !IsPerformingBatchOperation;

    private void UpdateBatchCommandStates()
    {
        DeleteSelectedCommand.NotifyCanExecuteChanged();
        AddToCollectionCommand.NotifyCanExecuteChanged();
        AddTagsCommand.NotifyCanExecuteChanged();
        MoveToFolderCommand.NotifyCanExecuteChanged();
        ExportSelectedCommand.NotifyCanExecuteChanged();
        ReDownloadSelectedCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsSelectionModeChanged(bool value)
    {
        _logger.LogInformation("Selection mode changed to: {IsSelectionMode}", value);
    }

    partial void OnIsLoadingChanged(bool value)
    {
        UpdatePaginationCommands();
    }

    partial void OnCurrentPageChanged(int value)
    {
        UpdatePaginationCommands();
    }

    partial void OnTotalPagesChanged(int value)
    {
        UpdatePaginationCommands();
    }
}
