using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.ViewModels.Settings;

namespace MakeItOffline.Avalonia.ViewModels;

/// <summary>"Auto-delete…" of a channel or playlist row: its own switch and days.</summary>
public partial class SubscriptionsViewModel
{
    /// <summary>Opens the auto-delete dialog of a channel.</summary>
    [RelayCommand]
    private Task AutoDeleteChannelAsync(Channel? channel) =>
        channel == null ? Task.CompletedTask : AutoDeleteItemViewModel.OpenAsync(AutoDeleteItemKind.Channel, channel.Id, channel.Name);

    /// <summary>Opens the auto-delete dialog of a playlist.</summary>
    [RelayCommand]
    private Task AutoDeletePlaylistAsync(Playlist? playlist) =>
        playlist == null ? Task.CompletedTask : AutoDeleteItemViewModel.OpenAsync(AutoDeleteItemKind.Playlist, playlist.Id, playlist.Name);

    /// <summary>Reads the channels and playlists again, so their "Auto-delete on" shows.</summary>
    [RelayCommand]
    public Task ReloadAsync() => LoadSubscriptionsAsync();
}
