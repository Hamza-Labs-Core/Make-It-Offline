using Avalonia.Threading;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Logging;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;
using Microsoft.Extensions.DependencyInjection;

namespace MakeItOffline.Avalonia.ViewModels;

public partial class SubscriptionsViewModel : ViewModelBase
{
    private readonly ISubscriptionService _subscriptionService;
    private readonly BackgroundPollingService _pollingService;
    private readonly ILoggerService _logger;
    private readonly AppSettings? _settings;

    public List<string> AvailableVpnRoutes => VpnRoutes.Choices(_settings?.VpnGateways);

    [ObservableProperty]
    private string _selectedVpnRoute = VpnRoutes.Default;

    [ObservableProperty]
    private ObservableCollection<Channel> _channels = new();

    [ObservableProperty]
    private ObservableCollection<Playlist> _playlists = new();

    [ObservableProperty]
    private Channel? _selectedChannel;

    [ObservableProperty]
    private Playlist? _selectedPlaylist;

    [ObservableProperty]
    private bool _isAddSubscriptionDialogOpen = false;

    [ObservableProperty]
    private string _newSubscriptionUrl = string.Empty;

    [ObservableProperty]
    private bool _newSubscriptionAutoDownload = false;

    [ObservableProperty]
    private string _activeTab = "Channels";

    [ObservableProperty]
    private SubscriptionStats? _stats;

    [ObservableProperty]
    private bool _isCheckingSubscriptions = false;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    // View mode (List or Grid)
    [ObservableProperty]
    private bool _isGridView = false;

    // Check progress tracking
    [ObservableProperty]
    private bool _isCheckingInProgress = false;

    [ObservableProperty]
    private int _checkProgressCurrent = 0;

    [ObservableProperty]
    private int _checkProgressTotal = 0;

    [ObservableProperty]
    private string _checkProgressMessage = string.Empty;

    // Filtered collections for search
    public ObservableCollection<Channel> FilteredChannels { get; } = new();
    public ObservableCollection<Playlist> FilteredPlaylists { get; } = new();

    public SubscriptionsViewModel(
        ISubscriptionService subscriptionService,
        BackgroundPollingService pollingService,
        AppSettings? settings = null)
    {
        _logger = LoggerService.ForContext<SubscriptionsViewModel>();
        _subscriptionService = subscriptionService;
        _pollingService = pollingService;
        _settings = settings;

        _subscriptionService.DetailsLoaded += (_, _) => Dispatcher.UIThread.Post(() => _ = LoadSubscriptionsAsync());

        // Load initial data
        _ = LoadSubscriptionsAsync();
        _ = LoadStatsAsync();
    }

    // Constructor for design-time
    public SubscriptionsViewModel()
    {
        _logger = LoggerService.ForContext<SubscriptionsViewModel>();
        var factory = new SimpleDbContextFactory();
        var channelRepo = new ChannelRepository(factory);
        var playlistRepo = new PlaylistRepository(factory);
        var videoRepo = new VideoRepository(factory);
        var settings = new AppSettings();

        _subscriptionService = new SubscriptionService(channelRepo, playlistRepo, videoRepo, settings);
        _pollingService = new BackgroundPollingService(_subscriptionService, settings);
    }

    private async Task LoadSubscriptionsAsync()
    {
        try
        {
            var channels = await _subscriptionService.GetAllChannelSubscriptionsAsync();
            Channels = new ObservableCollection<Channel>(channels);

            var playlists = await _subscriptionService.GetAllPlaylistSubscriptionsAsync();
            Playlists = new ObservableCollection<Playlist>(playlists);

            ApplySearchFilter();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading subscriptions");
        }
    }

    partial void OnSearchQueryChanged(string value)
    {
        ApplySearchFilter();
    }

    private void ApplySearchFilter()
    {
        FilteredChannels.Clear();
        FilteredPlaylists.Clear();

        var query = SearchQuery?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(query))
        {
            foreach (var channel in Channels)
                FilteredChannels.Add(channel);
            foreach (var playlist in Playlists)
                FilteredPlaylists.Add(playlist);
        }
        else
        {
            foreach (var channel in Channels.Where(c =>
                (c.Name?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (c.Url?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false)))
            {
                FilteredChannels.Add(channel);
            }

            foreach (var playlist in Playlists.Where(p =>
                (p.Name?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (p.Url?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false)))
            {
                FilteredPlaylists.Add(playlist);
            }
        }
    }

    private async Task LoadStatsAsync()
    {
        try
        {
            Stats = await _subscriptionService.GetSubscriptionStatsAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading subscription stats");
        }
    }

    [RelayCommand]
    private void ShowAddSubscriptionDialog()
    {
        OnPropertyChanged(nameof(AvailableVpnRoutes));
        SelectedVpnRoute = VpnRoutes.Default;
        NewSubscriptionUrl = string.Empty;
        NewSubscriptionAutoDownload = false;
        IsAddSubscriptionDialogOpen = true;
    }

    [RelayCommand]
    private void CloseAddSubscriptionDialog()
    {
        IsAddSubscriptionDialogOpen = false;
    }

    [RelayCommand]
    private async Task AddSubscriptionAsync()
    {
        if (string.IsNullOrWhiteSpace(NewSubscriptionUrl))
            return;

        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick,
            new { Action = "AddSubscription", AutoDownload = NewSubscriptionAutoDownload });

        try
        {
            var url = NewSubscriptionUrl.Trim();

            // Determine if it's a channel or playlist
            if (url.Contains("/playlist?list=") || url.Contains("/watch?v=") && url.Contains("&list="))
            {
                // It's a playlist
                var playlist = _settings == null
                    ? await _subscriptionService.SubscribeToPlaylistAsync(url, NewSubscriptionAutoDownload)
                    : await _subscriptionService.SubscribeToPlaylistAsync(url, NewSubscriptionAutoDownload, SelectedVpnRoute);
                ActiveTab = "Playlists";
                _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.SubscriptionAdded,
                    new { Type = "Playlist", Id = playlist.Id, Name = playlist.Name, AutoDownload = NewSubscriptionAutoDownload });
            }
            else
            {
                // It's a channel
                var channel = _settings == null
                    ? await _subscriptionService.SubscribeToChannelAsync(url, NewSubscriptionAutoDownload)
                    : await _subscriptionService.SubscribeToChannelAsync(url, NewSubscriptionAutoDownload, SelectedVpnRoute);
                ActiveTab = "Channels";
                _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.SubscriptionAdded,
                    new { Type = "Channel", Id = channel.Id, Name = channel.Name, AutoDownload = NewSubscriptionAutoDownload });
            }

            IsAddSubscriptionDialogOpen = false;
            await LoadSubscriptionsAsync();
            await LoadStatsAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Event: {Event}, Data: {@Data}", LogEvents.SubscriptionAdded,
                new { Url = NewSubscriptionUrl, Success = false, Error = ex.Message });
        }
    }

    [RelayCommand]
    private async Task UnsubscribeChannelAsync(Channel? channel)
    {
        if (channel == null)
            return;

        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick,
            new { Action = "UnsubscribeChannel", ChannelId = channel.Id, ChannelName = channel.Name });

        try
        {
            await _subscriptionService.UnsubscribeFromChannelAsync(channel.Id);
            Channels.Remove(channel);
            ApplySearchFilter();
            await LoadStatsAsync();
            _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.SubscriptionRemoved,
                new { Type = "Channel", Id = channel.Id, Name = channel.Name });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Event: {Event}, Data: {@Data}", LogEvents.SubscriptionRemoved,
                new { Type = "Channel", Id = channel.Id, Success = false, Error = ex.Message });
        }
    }

    [RelayCommand]
    private async Task UnsubscribePlaylistAsync(Playlist? playlist)
    {
        if (playlist == null)
            return;

        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick,
            new { Action = "UnsubscribePlaylist", PlaylistId = playlist.Id, PlaylistName = playlist.Name });

        try
        {
            await _subscriptionService.UnsubscribeFromPlaylistAsync(playlist.Id);
            Playlists.Remove(playlist);
            ApplySearchFilter();
            await LoadStatsAsync();
            _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.SubscriptionRemoved,
                new { Type = "Playlist", Id = playlist.Id, Name = playlist.Name });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Event: {Event}, Data: {@Data}", LogEvents.SubscriptionRemoved,
                new { Type = "Playlist", Id = playlist.Id, Success = false, Error = ex.Message });
        }
    }

    // Pending "remove from library": one channel or one playlist
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRemoveConfirmOpen), nameof(PendingRemovalName), nameof(RemoveConfirmTitle))]
    private object? _pendingRemoval;

    public bool IsRemoveConfirmOpen => PendingRemoval != null;

    public string? PendingRemovalName => PendingRemoval switch
    {
        Channel channel => channel.Name,
        Playlist playlist => playlist.Name,
        _ => null
    };

    public string RemoveConfirmTitle => PendingRemoval is Playlist
        ? "Remove playlist from library?"
        : "Remove channel from library?";

    [RelayCommand]
    private void RequestRemoveChannel(Channel? channel) => PendingRemoval = channel;

    [RelayCommand]
    private void RequestRemovePlaylist(Playlist? playlist) => PendingRemoval = playlist;

    [RelayCommand]
    private void CancelRemove() => PendingRemoval = null;

    /// <summary>
    /// Removes the channel or playlist and its video entries from the library. Files on disk are kept.
    /// </summary>
    [RelayCommand]
    private async Task ConfirmRemoveAsync()
    {
        var pending = PendingRemoval;
        PendingRemoval = null;
        var removal = new LibraryRemoval(
            App.ServiceProvider?.GetService<Microsoft.EntityFrameworkCore.IDbContextFactory<MakeItOfflineDbContext>>() ?? new SimpleDbContextFactory(),
            _logger);
        try
        {
            switch (pending)
            {
                case Channel channel:
                    _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick,
                        new { Action = "RemoveChannelFromLibrary", ChannelId = channel.Id, ChannelName = channel.Name });
                    await removal.RemoveChannelAsync(channel.Id);
                    Channels.Remove(channel);
                    break;
                case Playlist playlist:
                    _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick,
                        new { Action = "RemovePlaylistFromLibrary", PlaylistId = playlist.Id, PlaylistName = playlist.Name });
                    await removal.RemovePlaylistAsync(playlist.Id);
                    Playlists.Remove(playlist);
                    break;
                default:
                    return;
            }

            ApplySearchFilter();
            await LoadStatsAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to remove {Name} from the library", PendingRemovalName ?? pending?.ToString() ?? "");
        }
    }

    [RelayCommand]
    private async Task ToggleChannelAutoDownloadAsync(Channel? channel)
    {
        if (channel == null)
            return;

        try
        {
            channel.AutoDownload = !channel.AutoDownload;
            await _subscriptionService.UpdateChannelSettingsAsync(channel.Id, channel.AutoDownload);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating channel settings: {ChannelId}", channel.Id);
        }
    }

    [RelayCommand]
    private async Task TogglePlaylistAutoDownloadAsync(Playlist? playlist)
    {
        if (playlist == null)
            return;

        try
        {
            playlist.AutoDownload = !playlist.AutoDownload;
            await _subscriptionService.UpdatePlaylistSettingsAsync(playlist.Id, playlist.AutoDownload);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating playlist settings: {PlaylistId}", playlist.Id);
        }
    }


    [ObservableProperty]
    private bool _isCheckingChannel = false;

    [ObservableProperty]
    private int? _checkingChannelId = null;

    [ObservableProperty]
    private bool _isCheckingPlaylist = false;

    [ObservableProperty]
    private int? _checkingPlaylistId = null;


    [ObservableProperty]
    private bool _isChannelDetailsOpen = false;

    [ObservableProperty]
    private Channel? _detailsChannel = null;

    [ObservableProperty]
    private ObservableCollection<Video> _channelVideos = new();

    [ObservableProperty]
    private string _checkStatusMessage = string.Empty;

    [ObservableProperty]
    private bool _isCheckStatusVisible = false;

    // Event to navigate to library filtered by channel/playlist
    public event Action<int, string>? NavigateToChannelVideos;
    public event Action<int, string>? NavigateToPlaylistVideos;

    [RelayCommand]
    private async Task CheckChannelForVideosAsync(Channel? channel)
    {
        if (channel == null || IsCheckingChannel)
            return;

        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick,
            new { Action = "CheckChannel", ChannelId = channel.Id, ChannelName = channel.Name });

        IsCheckingChannel = true;
        CheckingChannelId = channel.Id;

        // Create terminal for live output
        var terminal = TerminalService.Instance.CreateTerminal($"Check: {channel.Name}");
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.TerminalCreated,
            new { TerminalId = terminal.Id, Title = terminal.Title });

        // Add to operations history for the Queue view
        var historyService = OperationsHistoryService.Instance;
        var operation = historyService.AddOperation(
            OperationType.Check,
            $"Check {channel.Name}",
            $"Checking for new videos...");

        try
        {
            // Run with streaming output callback to both terminal and operation
            var result = await Task.Run(async () =>
                await _subscriptionService.CheckChannelForNewVideosStreamingAsync(
                    channel.Id,
                    line =>
                    {
                        terminal.AppendLine(line);
                        operation.AppendOutput(line);
                    }));

            var newVideoCount = result.NewVideos.Count;
            _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.ChannelChecked,
                new
                {
                    ChannelId = channel.Id,
                    ChannelName = channel.Name,
                    NewVideosFound = newVideoCount,
                    ExistingSkipped = result.ExistingVideosSkipped,
                    TotalEntries = result.TotalEntriesFound,
                    Success = result.Success
                });

            // Store found videos in operation so user can download them
            if (newVideoCount > 0)
            {
                operation.VpnRoute = channel.VpnRoute;
                operation.AddFoundVideos(result.NewVideos);
                _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.NewVideosFound,
                    new { ChannelId = channel.Id, Count = newVideoCount });
            }

            // Update operation with result
            var message = result.Success
                ? (newVideoCount > 0
                    ? $"Found {newVideoCount} new video(s) - click Download All to queue"
                    : $"No new videos found ({result.ExistingVideosSkipped} downloaded, {result.TotalEntriesFound} total)")
                : $"Failed: {result.ErrorMessage}";
            operation.Description = message;

            historyService.Complete(operation, result.Success ? OperationStatus.Completed : OperationStatus.Failed,
                result.Success ? null : result.ErrorMessage);
            TerminalService.Instance.ReleaseTerminal(terminal, result.Success);

            // Refresh the channel data to show updated video count
            await LoadSubscriptionsAsync();
            await LoadStatsAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Event: {Event}, Data: {@Data}", LogEvents.ChannelChecked,
                new { ChannelId = channel.Id, ChannelName = channel.Name, Success = false, Error = ex.Message });
            var errorMsg = $"[ERROR] {ex.GetType().Name}: {ex.Message}";
            terminal.AppendLine(errorMsg);
            operation.AppendOutput(errorMsg);
            historyService.Complete(operation, OperationStatus.Failed, ex.Message);
            TerminalService.Instance.ReleaseTerminal(terminal, false);
        }
        finally
        {
            IsCheckingChannel = false;
            CheckingChannelId = null;
        }
    }

    [RelayCommand]
    private async Task CheckPlaylistForVideosAsync(Playlist? playlist)
    {
        if (playlist == null || IsCheckingPlaylist)
            return;

        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick,
            new { Action = "CheckPlaylist", PlaylistId = playlist.Id, PlaylistName = playlist.Name });

        IsCheckingPlaylist = true;
        CheckingPlaylistId = playlist.Id;

        // Create terminal for live output
        var terminal = TerminalService.Instance.CreateTerminal($"Check: {playlist.Name}");
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.TerminalCreated,
            new { TerminalId = terminal.Id, Title = terminal.Title });

        // Add to operations history for the Queue view
        var historyService = OperationsHistoryService.Instance;
        var operation = historyService.AddOperation(
            OperationType.Check,
            $"Check {playlist.Name}",
            $"Checking for new videos...");

        try
        {
            // Run with streaming output callback to both terminal and operation
            var result = await Task.Run(async () =>
                await _subscriptionService.CheckPlaylistForNewVideosStreamingAsync(
                    playlist.Id,
                    line =>
                    {
                        terminal.AppendLine(line);
                        operation.AppendOutput(line);
                    }));

            var newVideoCount = result.NewVideos.Count;
            _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.PlaylistChecked,
                new
                {
                    PlaylistId = playlist.Id,
                    PlaylistName = playlist.Name,
                    NewVideosFound = newVideoCount,
                    ExistingSkipped = result.ExistingVideosSkipped,
                    TotalEntries = result.TotalEntriesFound,
                    Success = result.Success
                });

            // Store found videos in operation so user can download them
            if (newVideoCount > 0)
            {
                operation.VpnRoute = playlist.VpnRoute;
                operation.AddFoundVideos(result.NewVideos);
                _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.NewVideosFound,
                    new { PlaylistId = playlist.Id, Count = newVideoCount });
            }

            // Update operation with result
            var message = result.Success
                ? (newVideoCount > 0
                    ? $"Found {newVideoCount} new video(s) - click Download All to queue"
                    : $"No new videos found ({result.ExistingVideosSkipped} downloaded, {result.TotalEntriesFound} total)")
                : $"Failed: {result.ErrorMessage}";
            operation.Description = message;

            historyService.Complete(operation, result.Success ? OperationStatus.Completed : OperationStatus.Failed,
                result.Success ? null : result.ErrorMessage);
            TerminalService.Instance.ReleaseTerminal(terminal, result.Success);

            // Refresh the playlist data to show updated video count
            await LoadSubscriptionsAsync();
            await LoadStatsAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Event: {Event}, Data: {@Data}", LogEvents.PlaylistChecked,
                new { PlaylistId = playlist.Id, PlaylistName = playlist.Name, Success = false, Error = ex.Message });
            var errorMsg = $"[ERROR] {ex.GetType().Name}: {ex.Message}";
            terminal.AppendLine(errorMsg);
            operation.AppendOutput(errorMsg);
            historyService.Complete(operation, OperationStatus.Failed, ex.Message);
            TerminalService.Instance.ReleaseTerminal(terminal, false);
        }
        finally
        {
            IsCheckingPlaylist = false;
            CheckingPlaylistId = null;
        }
    }

    [RelayCommand]
    private void ViewChannelVideos(Channel? channel)
    {
        if (channel == null)
            return;

        NavigateToChannelVideos?.Invoke(channel.Id, channel.Name ?? "Channel");
    }

    [RelayCommand]
    private void ViewPlaylistVideos(Playlist? playlist)
    {
        if (playlist == null)
            return;

        NavigateToPlaylistVideos?.Invoke(playlist.Id, playlist.Name ?? "Playlist");
    }


    private const int MaxDetailVideos = 50;

    [RelayCommand]
    private async Task ShowChannelDetailsAsync(Channel? channel)
    {
        if (channel == null)
            return;

        DetailsChannel = channel;
        ChannelVideos.Clear();

        try
        {
            foreach (var video in await _subscriptionService.GetChannelVideosAsync(channel.Id, MaxDetailVideos))
            {
                ChannelVideos.Add(video);
            }

            _logger.LogInformation("Showing details for channel {ChannelName} with {Count} videos", channel.Name, ChannelVideos.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading videos for channel {ChannelId}", channel.Id);
        }

        IsChannelDetailsOpen = true;
    }

    [RelayCommand]
    private void CloseChannelDetails()
    {
        IsChannelDetailsOpen = false;
        DetailsChannel = null;
        ChannelVideos.Clear();
    }

    private async Task ShowCheckStatusAsync(string message, int durationMs = 3000)
    {
        CheckStatusMessage = message;
        IsCheckStatusVisible = true;
        await Task.Delay(durationMs);
        IsCheckStatusVisible = false;
    }

    [RelayCommand]
    private async Task CheckAllNowAsync()
    {
        if (IsCheckingSubscriptions || IsCheckingInProgress)
            return;

        IsCheckingSubscriptions = true;
        IsCheckingInProgress = true;

        // Add to operations history
        var historyService = OperationsHistoryService.Instance;
        var operation = historyService.AddOperation(
            OperationType.Check,
            "Check All Subscriptions",
            "Starting subscription check...");

        try
        {
            var channelsList = Channels.ToList();
            var playlistsList = Playlists.ToList();
            CheckProgressTotal = channelsList.Count + playlistsList.Count;
            CheckProgressCurrent = 0;

            int totalNewVideos = 0;

            // Run in background thread
            await Task.Run(async () =>
            {
                // Check channels
                foreach (var channel in channelsList)
                {
                    CheckProgressMessage = $"Checking {channel.Name}...";
                    historyService.UpdateProgress(operation, CheckProgressCurrent, CheckProgressTotal, $"Checking {channel.Name}...");

                    try
                    {
                        var newVideos = await _subscriptionService.CheckChannelForNewVideosAsync(channel.Id);
                        totalNewVideos += newVideos.Count();
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error checking channel {ChannelId}", channel.Id);
                    }
                    CheckProgressCurrent++;
                }

                // Check playlists
                foreach (var playlist in playlistsList)
                {
                    CheckProgressMessage = $"Checking {playlist.Name}...";
                    historyService.UpdateProgress(operation, CheckProgressCurrent, CheckProgressTotal, $"Checking {playlist.Name}...");

                    try
                    {
                        var newVideos = await _subscriptionService.CheckPlaylistForNewVideosAsync(playlist.Id);
                        totalNewVideos += newVideos.Count();
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error checking playlist {PlaylistId}", playlist.Id);
                    }
                    CheckProgressCurrent++;
                }
            });

            var resultMessage = totalNewVideos > 0
                ? $"Found {totalNewVideos} new video(s)!"
                : "No new videos found";

            CheckProgressMessage = resultMessage;
            historyService.Complete(operation, OperationStatus.Completed);
            operation.Description = resultMessage;

            await LoadSubscriptionsAsync();
            await LoadStatsAsync();

            // Keep message visible briefly
            await Task.Delay(2000);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking all subscriptions");
            CheckProgressMessage = "Error during check";
            historyService.Complete(operation, OperationStatus.Failed, ex.Message);
        }
        finally
        {
            IsCheckingSubscriptions = false;
            IsCheckingInProgress = false;
            CheckProgressMessage = string.Empty;
        }
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        await LoadSubscriptionsAsync();
        await LoadStatsAsync();
    }

    [RelayCommand]
    private void ToggleViewMode()
    {
        IsGridView = !IsGridView;
    }
}
