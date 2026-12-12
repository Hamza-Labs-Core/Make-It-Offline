using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Logging;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.ViewModels;

public partial class SubscriptionsViewModel
{
    private readonly IDownloadQueueManager? _queue;
    private readonly ISettingsService? _settingsService;
    public ObservableCollection<SubscriptionCheckProfile> CheckProfiles { get; } = [];

    [ObservableProperty] private SubscriptionCheckProfile? _selectedCheckProfile;
    [ObservableProperty] private string _checkProfileName = string.Empty;
    [ObservableProperty] private int _selectedCheckCount;

    private void LogSelection(string action, object? source = null) =>
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick,
            new { Action = action, Source = source, SelectedCheckCount, ProfileId = SelectedCheckProfile?.Id });

    private void ReplaceRows(IEnumerable<Channel> channels, IEnumerable<Playlist> playlists)
    {
        var channelIds = Channels.Where(c => c.IsCheckedForRun).Select(c => c.Id).ToHashSet();
        var playlistIds = Playlists.Where(p => p.IsCheckedForRun).Select(p => p.Id).ToHashSet();
        foreach (var row in Channels.Cast<ObservableObject>().Concat(Playlists))
            row.PropertyChanged -= RowChanged;

        Channels = new(channels);
        Playlists = new(playlists);
        foreach (var channel in Channels)
            channel.IsCheckedForRun = channelIds.Contains(channel.Id);
        foreach (var playlist in Playlists)
            playlist.IsCheckedForRun = playlistIds.Contains(playlist.Id);
        SelectedCheckCount = Channels.Count(c => c.IsCheckedForRun) + Playlists.Count(p => p.IsCheckedForRun);
        foreach (var row in Channels.Cast<ObservableObject>().Concat(Playlists))
            row.PropertyChanged += RowChanged;
    }

    private void RowChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(Channel.IsCheckedForRun))
            return;
        SelectedCheckCount += sender is Channel { IsCheckedForRun: true } or Playlist { IsCheckedForRun: true } ? 1 : -1;
    }

    [RelayCommand]
    private void SelectAll() => SetSelection(true);

    [RelayCommand]
    private void SelectNone() => SetSelection(false);

    private void SetSelection(bool select, SubscriptionCheckProfile? profile = null)
    {
        var channels = profile?.ChannelIds.ToHashSet();
        var playlists = profile?.PlaylistIds.ToHashSet();
        foreach (var channel in Channels)
            channel.IsCheckedForRun = channels?.Contains(channel.Id) ?? select;
        foreach (var playlist in Playlists)
            playlist.IsCheckedForRun = playlists?.Contains(playlist.Id) ?? select;
        LogSelection(profile != null ? "ApplyCheckProfile" : select ? "SelectAll" : "SelectNone");
    }

    partial void OnSelectedCheckProfileChanged(SubscriptionCheckProfile? value)
    {
        if (value != null)
            SetSelection(false, value);
    }

    [RelayCommand]
    private Task CheckSelectedAsync()
    {
        LogSelection("CheckSelected");
        return SelectedCheckCount == 0 ? Task.CompletedTask : RunChecksAsync(
            Channels.Where(c => c.IsCheckedForRun).ToList(), Playlists.Where(p => p.IsCheckedForRun).ToList());
    }

    [RelayCommand]
    private Task CheckProfileAsync()
    {
        if (SelectedCheckProfile == null)
            return Task.CompletedTask;
        LogSelection("CheckProfile");
        SetSelection(false, SelectedCheckProfile);
        if (SelectedCheckCount == 0)
            return ShowCheckStatusAsync("No subscriptions from this profile remain.");
        return CheckSelectedAsync();
    }

    [RelayCommand]
    private async Task SaveCheckProfileAsync()
    {
        var name = CheckProfileName.Trim();
        LogSelection("SaveCheckProfile");
        if (name.Length == 0 || SelectedCheckCount == 0)
        {
            _ = ShowCheckStatusAsync("Select subscriptions and enter a profile name.");
            return;
        }
        if (CheckProfiles.Any(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            _ = ShowCheckStatusAsync("That check profile name is already in use.");
            return;
        }
        var profile = new SubscriptionCheckProfile(Guid.NewGuid(), name,
            Channels.Where(c => c.IsCheckedForRun).Select(c => c.Id).ToList(),
            Playlists.Where(p => p.IsCheckedForRun).Select(p => p.Id).ToList());
        if (await PersistProfilesAsync([.. CheckProfiles, profile]))
        {
            CheckProfiles.Add(profile);
            SelectedCheckProfile = profile;
            CheckProfileName = string.Empty;
        }
    }

    [RelayCommand]
    private async Task DeleteCheckProfileAsync()
    {
        if (SelectedCheckProfile is not { } profile)
            return;
        LogSelection("DeleteCheckProfile");
        if (await PersistProfilesAsync(CheckProfiles.Where(p => p.Id != profile.Id).ToList()))
        {
            SelectedCheckProfile = null;
            CheckProfiles.Remove(profile);
        }
    }

    private async Task<bool> PersistProfilesAsync(List<SubscriptionCheckProfile> profiles)
    {
        if (_settings == null)
            return false;
        var previous = _settings.SubscriptionCheckProfiles;
        try
        {
            _settings.SubscriptionCheckProfiles = profiles;
            if (_settingsService != null)
                await _settingsService.SaveSettingsAsync(_settings);
            return true;
        }
        catch (Exception ex)
        {
            _settings.SubscriptionCheckProfiles = previous;
            _logger.LogError(ex, "Could not save check profiles");
            _ = ShowCheckStatusAsync("Could not save check profiles.");
            return false;
        }
    }

    [RelayCommand]
    private async Task DownloadPendingAsync(object? row)
    {
        if (_queue == null)
            return;
        var channelId = (row as Channel)?.Id;
        var playlistId = (row as Playlist)?.Id;
        LogSelection("DownloadPending", new { ChannelId = channelId, PlaylistId = playlistId });
        try
        {
            var items = await _subscriptionService.GetPendingDownloadsAsync(channelId, playlistId);
            var limits = _settings == null ? BatchLimits.None : BatchLimits.FromSettings(_settings);
            if (items.Count == 0)
            {
                await RefreshAsync();
                _ = ShowCheckStatusAsync("No downloads pending.");
                return;
            }
            if (!limits.IsOff)
            {
                var batch = await _queue.AddBatchToQueueAsync(items, limits);
                _ = ShowCheckStatusAsync($"Queued {batch.Queued} of {items.Count} videos ({limits.Describe()}).");
                return;
            }

            var failed = 0;
            foreach (var item in items)
            {
                try
                {
                    await _queue.AddToQueueAsync(item.Url, Models.DownloadPriority.Normal, item.VpnRoute, item.ProfileId);
                }
                catch (Exception ex)
                {
                    failed++;
                    _logger.LogError(ex, "Could not queue pending video {Url}", item.Url);
                }
            }
            _ = ShowCheckStatusAsync($"Sent {items.Count - failed} of {items.Count} pending videos to the queue.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not queue pending subscription downloads");
            _ = ShowCheckStatusAsync("Could not queue all pending downloads.");
        }
    }
}
