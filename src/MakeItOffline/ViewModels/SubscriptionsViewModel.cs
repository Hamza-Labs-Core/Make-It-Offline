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
        Import = new SubscriptionImportViewModel(_subscriptionService, settings, checkChannels: CheckImportedChannelsAsync, refresh: RefreshAsync);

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
        Import = new SubscriptionImportViewModel(_subscriptionService, settings);
    }

    /// <summary>The Import… dialog: YouTube subscriptions from a Takeout or OPML file.</summary>
    public SubscriptionImportViewModel Import { get; }

    /// <summary>
    /// Checks the channels an import just added, one after another like Check All, each as its own operation
    /// with its own Download All.
    /// </summary>
    private async Task CheckImportedChannelsAsync(IReadOnlyList<int> channelIds)
    {
        if (IsCheckingSubscriptions || IsCheckingInProgress)
        {
            _logger.LogWarning("Imported channels not checked now: a check is running. Count={Count}", channelIds.Count);
            _ = ShowCheckStatusAsync("A check is running; the imported channels are checked with the next one", 5000);
            return;
        }

        IsCheckingSubscriptions = true;
        IsCheckingInProgress = true;
        CheckProgressTotal = channelIds.Count;
        CheckProgressCurrent = 0;
        var found = 0;
        try
        {
            _logger.LogInformation("Checking imported channels: Count={Count}", channelIds.Count);
            foreach (var id in channelIds)
            {
                var channel = await _subscriptionService.GetChannelByIdAsync(id);
                if (channel != null)
                {
                    CheckProgressMessage = $"Checking {channel.Name}...";
                    CheckingChannelId = channel.Id;
                    found += await RunChannelCheckAsync(channel);
                }

                CheckProgressCurrent++;
            }

            _logger.LogInformation("Checked imported channels: Count={Count}, Found={Found}", channelIds.Count, found);
            await LoadSubscriptionsAsync();
            await LoadStatsAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Checking imported channels failed");
        }
        finally
        {
            CheckingChannelId = null;
            IsCheckingSubscriptions = false;
            IsCheckingInProgress = false;
            CheckProgressMessage = string.Empty;
        }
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
        AddResultSummary = string.Empty;
        AddResultDetails = string.Empty;
        IsAddSubscriptionDialogOpen = true;
    }

    [RelayCommand]
    private void CloseAddSubscriptionDialog()
    {
        if (IsAddingMany)
            return;
        IsAddSubscriptionDialogOpen = false;
        AddResultSummary = string.Empty;
        AddResultDetails = string.Empty;
    }

    // ===== Several addresses at once =====

    /// <summary>The addresses pasted into + Add are being added; the dialog shows how far it got.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAddSubscription))]
    private bool _isAddingMany;

    [ObservableProperty]
    private int _addManyDone;

    [ObservableProperty]
    private int _addManyTotal;

    /// <summary>What adding several addresses did, e.g. "12 added, 2 merged into existing channels".</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAddResult), nameof(CanAddSubscription), nameof(AddResultText))]
    private string _addResultSummary = string.Empty;

    /// <summary>One line per address.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AddResultText))]
    private string _addResultDetails = string.Empty;

    public bool HasAddResult => !string.IsNullOrEmpty(AddResultSummary);

    /// <summary>The add buttons show until the addresses are added; then the result and Close.</summary>
    public bool CanAddSubscription => !IsAddingMany && !HasAddResult;

    /// <summary>What "Copy result" copies: the summary and every line.</summary>
    public string AddResultText => string.IsNullOrEmpty(AddResultDetails)
        ? AddResultSummary
        : AddResultSummary + Environment.NewLine + AddResultDetails;

    [RelayCommand]
    private async Task AddSubscriptionAsync()
    {
        var urls = Channel.ParseUrls(NewSubscriptionUrl);
        if (urls.Count == 0 || !CanAddSubscription)
            return;
        if (urls.Count > 1)
        {
            await AddManySubscriptionsAsync(urls);
            return;
        }

        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick,
            new { Action = "AddSubscription", AutoDownload = NewSubscriptionAutoDownload });

        try
        {
            var url = urls[0];

            // Determine if it's a channel or playlist
            if (SubscriptionUrls.IsPlaylistUrl(url))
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

    /// <summary>
    /// Adds every pasted address at once: new ones are added, ones already in the library are merged or left
    /// alone, and the dialog shows what happened to each.
    /// </summary>
    private async Task AddManySubscriptionsAsync(IReadOnlyList<string> urls)
    {
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick,
            new { Action = "AddSubscriptions", Count = urls.Count, AutoDownload = NewSubscriptionAutoDownload });
        IsAddingMany = true;
        AddManyDone = 0;
        AddManyTotal = urls.Count;
        try
        {
            var candidates = Services.Import.SubscriptionListParser.FromUrls(urls);
            var result = await _subscriptionService.AddManyAsync(candidates, NewSubscriptionAutoDownload,
                _settings == null ? null : SelectedVpnRoute, new Progress<int>(done => AddManyDone = done));
            AddResultDetails = result.Details;
            AddResultSummary = result.Summary;
            _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.SubscriptionAdded,
                new
                {
                    Type = "Many", Count = urls.Count, result.Added, result.Merged, result.Resubscribed,
                    result.AlreadySubscribed, result.Failed, Summary = result.Summary
                });
            await LoadSubscriptionsAsync();
            await LoadStatsAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Event: {Event}, Data: {@Data}", LogEvents.SubscriptionAdded,
                new { Type = "Many", Count = urls.Count, Success = false, Error = ex.Message });
            AddResultDetails = string.Empty;
            AddResultSummary = $"Adding stopped: {ex.Message}. What was added before stays.";
        }
        finally
        {
            IsAddingMany = false;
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

    // ===== Folders =====

    /// <summary>Opens the folder the channel's videos are downloaded into.</summary>
    [RelayCommand]
    private async Task OpenChannelFolderAsync(Channel? channel)
    {
        if (channel == null)
            return;
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick,
            new { Action = "OpenChannelFolder", ChannelId = channel.Id, ChannelName = channel.Name });
        var folder = channel.DownloadFolder;
        if (string.IsNullOrWhiteSpace(folder))
        {
            // The folder its next download would get, saved to the channel like a download does
            folder = await new VideoRepository(DbFactory).GetChannelFolderAsync(
                channel.Id, AppDownloadFolder, Services.Import.TartubeLocator.FindDataDirectory());
            channel.DownloadFolder = folder;
        }

        OpenFolder(folder ?? AppDownloadFolder, channel.Name);
    }

    /// <summary>Opens the folder the playlist's videos are downloaded into.</summary>
    [RelayCommand]
    private async Task OpenPlaylistFolderAsync(Playlist? playlist)
    {
        if (playlist == null)
            return;
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick,
            new { Action = "OpenPlaylistFolder", PlaylistId = playlist.Id, PlaylistName = playlist.Name });
        var folder = playlist.DownloadFolder;
        if (string.IsNullOrWhiteSpace(folder) && playlist.ChannelId is int channelId)
            folder = await new VideoRepository(DbFactory).GetChannelFolderAsync(
                channelId, AppDownloadFolder, Services.Import.TartubeLocator.FindDataDirectory());
        OpenFolder(folder ?? AppDownloadFolder, playlist.Name);
    }

    /// <summary>
    /// Opens the library folder: the one the channels' folders are in (Tartube's data folder for an imported
    /// library), or the app's download folder when there is none.
    /// </summary>
    [RelayCommand]
    private void OpenLibraryFolder()
    {
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick, new { Action = "OpenLibraryFolder" });
        OpenFolder(LibraryFolder(Channels.Select(c => c.DownloadFolder), AppDownloadFolder,
            Services.Import.TartubeLocator.FindDataDirectory()), "Library");
    }

    /// <summary>The folder most channel folders are in, outside the app's own folder; else Tartube's; else the app's.</summary>
    internal static string LibraryFolder(IEnumerable<string?> channelFolders, string appFolder, string? tartubeFolder) =>
        LibraryFolderRepair.PickLibraryRoot(channelFolders
            .Where(f => !string.IsNullOrWhiteSpace(f) && !LibraryFolderRepair.IsInside(f!, appFolder))
            .Select(f => f!))
        ?? tartubeFolder
        ?? appFolder;

    /// <summary>
    /// The folder to open: the given one, or when it does not exist yet (nothing downloaded there), the
    /// nearest folder above it that does. Null when not even its drive is there.
    /// </summary>
    internal static string? ExistingFolder(string folder)
    {
        var current = folder;
        while (!string.IsNullOrEmpty(current) && !System.IO.Directory.Exists(current))
            current = System.IO.Path.GetDirectoryName(System.IO.Path.TrimEndingDirectorySeparator(current));
        return string.IsNullOrEmpty(current) ? null : current;
    }

    private void OpenFolder(string folder, string what)
    {
        var existing = ExistingFolder(folder);
        if (existing == null)
        {
            _logger.LogWarning("Folder of {What} is not available: {Folder}", what, folder);
            _ = ShowCheckStatusAsync($"{folder} is not available. Is its drive connected?", 5000);
            return;
        }

        try
        {
            SystemShell.Start(new System.Diagnostics.ProcessStartInfo { FileName = existing, UseShellExecute = true });
            _logger.LogInformation("Opened folder of {What}: {Folder}", what, existing);
            if (!string.Equals(existing, folder, StringComparison.OrdinalIgnoreCase))
                _ = ShowCheckStatusAsync($"{folder} does not exist yet; opened {existing}", 5000);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not open folder {Folder}", existing);
            _ = ShowCheckStatusAsync($"Could not open {existing}: {ex.Message}", 5000);
        }
    }

    // ===== Misplaced videos =====

    /// <summary>The videos found in the app's own download folder; the move dialog is open while set.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsMoveVideosOpen), nameof(MoveVideosTotal))]
    private IReadOnlyList<MisplacedVideo>? _misplacedVideos;

    [ObservableProperty]
    private string _moveVideosSummary = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMoveVideosResult), nameof(CanMoveVideos))]
    private string _moveVideosResult = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanMoveVideos))]
    private bool _isMovingVideos;

    [ObservableProperty]
    private int _moveVideosDone;

    public bool IsMoveVideosOpen => MisplacedVideos != null;
    public bool HasMoveVideosResult => !string.IsNullOrEmpty(MoveVideosResult);
    public bool CanMoveVideos => !IsMovingVideos && !HasMoveVideosResult;

    private string AppDownloadFolder => DownloadService.AppDownloadFolder(_settings);

    private static Microsoft.EntityFrameworkCore.IDbContextFactory<MakeItOfflineDbContext> DbFactory =>
        App.ServiceProvider?.GetService<Microsoft.EntityFrameworkCore.IDbContextFactory<MakeItOfflineDbContext>>() ?? new SimpleDbContextFactory();

    private MisplacedVideoMover CreateMover() => new(DbFactory, _logger);

    /// <summary>Lists every channel's videos that were downloaded into the app's folder instead of the channel's folder.</summary>
    [RelayCommand]
    private Task FindMisplacedVideosAsync() => FindMisplacedAsync(null);

    /// <summary>Lists this channel's videos that were downloaded into the app's folder instead of its folder.</summary>
    [RelayCommand]
    private Task FindMisplacedChannelVideosAsync(Channel? channel) =>
        channel == null ? Task.CompletedTask : FindMisplacedAsync(channel);

    private async Task FindMisplacedAsync(Channel? channel)
    {
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick,
            new { Action = "FindMisplacedVideos", ChannelId = channel?.Id, ChannelName = channel?.Name });
        var appFolder = AppDownloadFolder;
        try
        {
            var mover = CreateMover();
            var found = await Task.Run(() => mover.FindAsync(appFolder, Services.Import.TartubeLocator.FindDataDirectory(), channel?.Id));
            var leftovers = await Task.Run(() => mover.FindLeftoversAsync(appFolder, channel?.Id));
            if (found.Count == 0 && leftovers.Count == 0)
            {
                _ = ShowCheckStatusAsync(channel == null
                    ? "Nothing to move: every channel's videos and their files are in its folder"
                    : $"{channel.Name}: nothing to move", 4000);
                return;
            }

            _leftovers = leftovers;
            MoveVideosSummary = DescribeMisplaced(found, appFolder, leftovers.Count);
            MoveVideosResult = string.Empty;
            MoveVideosDone = 0;
            MisplacedVideos = found;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not look for misplaced videos in {Folder}", appFolder);
            _ = ShowCheckStatusAsync($"Could not look for videos to move: {ex.Message}", 5000);
        }
    }

    internal static string DescribeMisplaced(IReadOnlyList<MisplacedVideo> videos, string appFolder, int leftoverFiles = 0)
    {
        var lines = new List<string>();
        if (videos.Count > 0)
        {
            var channels = videos.GroupBy(v => (v.ChannelName, v.TargetFolder))
                .OrderByDescending(g => g.Count())
                .ThenBy(g => g.Key.ChannelName, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
            lines.Add($"{videos.Count} video(s) of {channels.Count} channel(s) are in {appFolder}. They move to:");
            lines.AddRange(channels.Take(15).Select(g => $"• {g.Key.ChannelName} → {g.Key.TargetFolder} ({g.Count()})"));
            if (channels.Count > 15)
                lines.Add($"…and {channels.Count - 15} more channel(s)");
            lines.Add("Thumbnails, info files and subtitles move with them.");
        }

        if (leftoverFiles > 0)
            lines.Add($"{leftoverFiles} thumbnail, subtitle and info file(s) in {appFolder} belong to videos already in their folders. They move next to their videos.");
        lines.Add("The library keeps track of every file at its new place. Nothing is overwritten: a file whose name is already taken there stays where it is.");
        return string.Join(Environment.NewLine, lines);
    }

    private IReadOnlyList<LeftoverFile> _leftovers = Array.Empty<LeftoverFile>();

    /// <summary>How many steps the move takes: each video and each left-behind file.</summary>
    public int MoveVideosTotal => (MisplacedVideos?.Count ?? 0) + _leftovers.Count;

    /// <summary>Moves the listed videos into their channels' folders.</summary>
    [RelayCommand]
    private async Task ConfirmMoveVideosAsync()
    {
        var videos = MisplacedVideos;
        if (videos == null || !CanMoveVideos)
            return;

        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick,
            new { Action = "MoveMisplacedVideos", Count = videos.Count });
        IsMovingVideos = true;
        var appFolder = AppDownloadFolder;
        try
        {
            var progress = new Progress<int>(done => MoveVideosDone = done);
            var leftovers = _leftovers;
            var result = await Task.Run(() => CreateMover().MoveAsync(videos, appFolder, progress, default, leftovers));
            var lines = new List<string>();
            if (videos.Count > 0)
                lines.Add($"Moved {result.Moved} of {videos.Count} video(s).");
            if (leftovers.Count > 0)
                lines.Add($"Moved {result.FilesMoved} of {leftovers.Count} thumbnail, subtitle and info file(s).");
            if (result.Skipped.Count > 0)
            {
                lines.Add($"{result.Skipped.Count} stayed where they are:");
                lines.AddRange(result.Skipped.Select(reason => "• " + reason));
            }

            MoveVideosResult = string.Join(Environment.NewLine, lines);
            await LoadSubscriptionsAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Moving misplaced videos failed");
            MoveVideosResult = $"Moving stopped: {ex.Message}";
        }
        finally
        {
            IsMovingVideos = false;
        }
    }

    [RelayCommand]
    private void CloseMoveVideos()
    {
        if (IsMovingVideos)
            return;
        MisplacedVideos = null;
        _leftovers = Array.Empty<LeftoverFile>();
        MoveVideosResult = string.Empty;
    }

    // ===== Channel addresses =====

    /// <summary>The channel whose addresses are being edited; the dialog is open while set.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEditUrlsOpen))]
    private Channel? _editingUrlsChannel;

    /// <summary>The addresses being edited, one per line; the first is the main one.</summary>
    [ObservableProperty]
    private string _editUrlsText = string.Empty;

    [ObservableProperty]
    private string _editUrlsError = string.Empty;

    public bool IsEditUrlsOpen => EditingUrlsChannel != null;

    [RelayCommand]
    private void EditChannelUrls(Channel? channel)
    {
        if (channel == null)
            return;

        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick,
            new { Action = "EditChannelUrls", ChannelId = channel.Id, ChannelName = channel.Name });
        EditUrlsText = string.Join(Environment.NewLine, channel.AllUrls);
        EditUrlsError = string.Empty;
        EditingUrlsChannel = channel;
    }

    [RelayCommand]
    private void CancelEditChannelUrls()
    {
        EditingUrlsChannel = null;
        EditUrlsError = string.Empty;
    }

    /// <summary>
    /// Saves the edited addresses of the channel. Its next check reads all of them.
    /// </summary>
    [RelayCommand]
    private async Task SaveChannelUrlsAsync()
    {
        var channel = EditingUrlsChannel;
        if (channel == null)
            return;

        try
        {
            var saved = await _subscriptionService.UpdateChannelUrlsAsync(channel.Id, Channel.ParseUrls(EditUrlsText));
            EditingUrlsChannel = null;
            EditUrlsError = string.Empty;
            await LoadSubscriptionsAsync();
            _ = ShowCheckStatusAsync($"{saved.Name}: {saved.AllUrls.Count} address(es) saved");
        }
        catch (ArgumentException ex)
        {
            EditUrlsError = ex.Message.Split(" (Parameter")[0];
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving the addresses of channel {ChannelId}", channel.Id);
            EditUrlsError = $"Could not save: {ex.Message}";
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
        try
        {
            await RunChannelCheckAsync(channel);
            await LoadSubscriptionsAsync();
            await LoadStatsAsync();
        }
        finally
        {
            IsCheckingChannel = false;
            CheckingChannelId = null;
        }
    }

    /// <summary>
    /// Checks one channel as its own operation, with its live output in a terminal and a download button for what it finds.
    /// </summary>
    /// <returns>The number of videos found that are not downloaded.</returns>
    private async Task<int> RunChannelCheckAsync(Channel channel)
    {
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
            return newVideoCount;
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
            return 0;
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
        try
        {
            await RunPlaylistCheckAsync(playlist);
            await LoadSubscriptionsAsync();
            await LoadStatsAsync();
        }
        finally
        {
            IsCheckingPlaylist = false;
            CheckingPlaylistId = null;
        }
    }

    /// <summary>
    /// Checks one playlist as its own operation, with its live output in a terminal and a download button for what it finds.
    /// </summary>
    /// <returns>The number of videos found that are not downloaded.</returns>
    private async Task<int> RunPlaylistCheckAsync(Playlist playlist)
    {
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
            return newVideoCount;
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
            return 0;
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

        // Each channel and playlist is its own operation with its own terminal (the pool reuses the oldest
        // finished one) and its own download button for what it finds. The check itself queues nothing.
        try
        {
            var channelsList = Channels.ToList();
            var playlistsList = Playlists.ToList();
            CheckProgressTotal = channelsList.Count + playlistsList.Count;
            CheckProgressCurrent = 0;
            _logger.LogInformation("Checking all subscriptions: Channels={Channels}, Playlists={Playlists}",
                channelsList.Count, playlistsList.Count);

            var totalFound = 0;
            foreach (var channel in channelsList)
            {
                CheckProgressMessage = $"Checking {channel.Name}...";
                CheckingChannelId = channel.Id;
                totalFound += await RunChannelCheckAsync(channel);
                CheckProgressCurrent++;
            }
            CheckingChannelId = null;

            foreach (var playlist in playlistsList)
            {
                CheckProgressMessage = $"Checking {playlist.Name}...";
                CheckingPlaylistId = playlist.Id;
                totalFound += await RunPlaylistCheckAsync(playlist);
                CheckProgressCurrent++;
            }
            CheckingPlaylistId = null;

            CheckProgressMessage = totalFound > 0
                ? $"Found {totalFound} video(s) to download, listed per channel in the Queue"
                : "No new videos found";
            _logger.LogInformation("Checked all subscriptions: Found={Found}", totalFound);

            await LoadSubscriptionsAsync();
            await LoadStatsAsync();

            // Keep message visible briefly
            await Task.Delay(2000);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking all subscriptions");
            CheckProgressMessage = "Error during check";
        }
        finally
        {
            CheckingChannelId = null;
            CheckingPlaylistId = null;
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
