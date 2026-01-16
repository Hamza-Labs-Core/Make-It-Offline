using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.ViewModels;

public partial class SubscriptionsViewModel : ViewModelBase
{
    private readonly ISubscriptionService _subscriptionService;
    private readonly BackgroundPollingService _pollingService;
    private readonly ILoggerService _logger;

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

    // Filtered collections for search
    public ObservableCollection<Channel> FilteredChannels { get; } = new();
    public ObservableCollection<Playlist> FilteredPlaylists { get; } = new();

    public SubscriptionsViewModel(
        ISubscriptionService subscriptionService,
        BackgroundPollingService pollingService)
    {
        _logger = LoggerService.ForContext<SubscriptionsViewModel>();
        _subscriptionService = subscriptionService;
        _pollingService = pollingService;

        // Load initial data
        _ = LoadSubscriptionsAsync();
        _ = LoadStatsAsync();
    }

    // Constructor for design-time
    public SubscriptionsViewModel()
    {
        _logger = LoggerService.ForContext<SubscriptionsViewModel>();
        var dbContext = new MakeItOfflineDbContext();
        var channelRepo = new ChannelRepository(dbContext);
        var playlistRepo = new PlaylistRepository(dbContext);
        var videoRepo = new VideoRepository(dbContext);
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

        try
        {
            var url = NewSubscriptionUrl.Trim();

            // Determine if it's a channel or playlist
            if (url.Contains("/playlist?list=") || url.Contains("/watch?v=") && url.Contains("&list="))
            {
                // It's a playlist
                var playlist = await _subscriptionService.SubscribeToPlaylistAsync(url, NewSubscriptionAutoDownload);
                Playlists.Add(playlist);
                ActiveTab = "Playlists";
            }
            else
            {
                // It's a channel
                var channel = await _subscriptionService.SubscribeToChannelAsync(url, NewSubscriptionAutoDownload);
                Channels.Add(channel);
                ActiveTab = "Channels";
            }

            IsAddSubscriptionDialogOpen = false;
            await LoadStatsAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding subscription. URL: {Url}", NewSubscriptionUrl);
            // TODO: Show error dialog
        }
    }

    [RelayCommand]
    private async Task UnsubscribeChannelAsync(Channel? channel)
    {
        if (channel == null)
            return;

        try
        {
            await _subscriptionService.UnsubscribeFromChannelAsync(channel.Id);
            Channels.Remove(channel);
            await LoadStatsAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error unsubscribing from channel: {ChannelId}", channel.Id);
        }
    }

    [RelayCommand]
    private async Task UnsubscribePlaylistAsync(Playlist? playlist)
    {
        if (playlist == null)
            return;

        try
        {
            await _subscriptionService.UnsubscribeFromPlaylistAsync(playlist.Id);
            Playlists.Remove(playlist);
            await LoadStatsAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error unsubscribing from playlist: {PlaylistId}", playlist.Id);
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

    [RelayCommand]
    private async Task CheckAllNowAsync()
    {
        if (IsCheckingSubscriptions)
            return;

        IsCheckingSubscriptions = true;
        try
        {
            await _pollingService.CheckAllSubscriptionsAsync();
            await LoadSubscriptionsAsync();
            await LoadStatsAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking all subscriptions");
        }
        finally
        {
            IsCheckingSubscriptions = false;
        }
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        await LoadSubscriptionsAsync();
        await LoadStatsAsync();
    }
}
