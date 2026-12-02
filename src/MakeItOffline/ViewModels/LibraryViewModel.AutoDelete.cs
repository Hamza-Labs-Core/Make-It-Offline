using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.ViewModels.Settings;

namespace MakeItOffline.Avalonia.ViewModels;

/// <summary>"Auto-delete…" in the menu of a channel in the Library sidebar.</summary>
public partial class LibraryViewModel
{
    /// <summary>Opens the auto-delete dialog of a channel.</summary>
    [RelayCommand]
    private Task AutoDeleteChannelAsync(Channel? channel) =>
        channel == null ? Task.CompletedTask : AutoDeleteItemViewModel.OpenAsync(AutoDeleteItemKind.Channel, channel.Id, channel.Name);
}
