using Avalonia.Threading;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.ViewModels.Settings;

namespace MakeItOffline.Avalonia.ViewModels;

/// <summary>The "Auto-delete…" dialogs of channels, playlists and library folders and the main window.</summary>
public partial class MainWindowViewModel
{
    private static MainWindowViewModel? _autoDeleteWindow;

    /// <summary>
    /// "Open Settings" in an item's auto-delete dialog shows Settings → Library &amp; storage; a saved item makes
    /// Subscriptions and the Library read their auto-delete indicators again. The newest main window handles them.
    /// </summary>
    private void HookAutoDelete()
    {
        if (_autoDeleteWindow == null)
        {
            AutoDeleteItemViewModel.OpenSettingsRequested += () => _autoDeleteWindow?.ShowAutoDeleteSettings();
            AutoDeleteItemViewModel.Changed += (kind, id, on) => _autoDeleteWindow?.OnAutoDeleteItemChanged(kind, id, on);
        }

        _autoDeleteWindow = this;
    }

    private void ShowAutoDeleteSettings() => Dispatcher.UIThread.Post(() =>
    {
        NavigateToSettings();
        SettingsScreen.ShowSection(Models.SettingsSection.Library);
    });

    private void OnAutoDeleteItemChanged(AutoDeleteItemKind kind, int id, bool on) => Dispatcher.UIThread.Post(() =>
    {
        _logger.LogInformation("Auto-delete of {Kind} {Id} is now {State}; refreshing the lists", kind, id, on ? "on" : "off");
        _ = _subscriptionsViewModel.ReloadAsync();
        _ = _libraryViewModel.ReloadLibraryFoldersAsync();
    });
}
