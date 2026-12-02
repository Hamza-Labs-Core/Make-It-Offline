using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Logging;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.ViewModels;

/// <summary>A video in a group, as the Find duplicates window shows it.</summary>
public sealed class DuplicateVideoRow(DuplicateVideo video)
{
    public DuplicateVideo Video { get; } = video;

    public string Title => Video.Title;

    public string Details => string.Join("  ·  ", new[]
    {
        Video.Channel == null ? null : $"Channel: {Video.Channel}",
        Video.Folder ?? "Not downloaded",
        Video.SizeBytes is long size ? BackupService.FormatSize(size) : null
    }.Where(p => !string.IsNullOrEmpty(p)));

    public bool HasFolder => Video.Folder != null;

    public string OpenFolderTip => $"Open the folder of {Video.Title}";

    public string RemoveTip => $"Remove {Video.Title} from the library";
}

/// <summary>A group of videos that are the same.</summary>
public sealed class DuplicateGroupRow(DuplicateGroup group)
{
    public string Reason => group.Reason;

    public ObservableCollection<DuplicateVideoRow> Videos { get; } = new(group.Videos.Select(v => new DuplicateVideoRow(v)));
}

/// <summary>
/// Library → Find duplicates: groups of the same video (by video ID, or by file contents), with Open folder and
/// Remove from library, and "Also delete files" after a confirmation.
/// </summary>
public partial class DuplicatesViewModel : ViewModelBase
{
    private readonly LibraryDuplicateFinder _finder;
    private readonly ILoggerService _logger;
    private CancellationTokenSource? _search;

    public DuplicatesViewModel(LibraryDuplicateFinder finder)
    {
        _finder = finder;
        _logger = LoggerService.ForContext<DuplicatesViewModel>();
    }

    public ObservableCollection<DuplicateGroupRow> Groups { get; } = [];

    public event Action? CloseRequested;

    /// <summary>Raised after a video was removed, so the library list reads it again.</summary>
    public event Action? LibraryChanged;

    /// <summary>Also hash files of the same size to find copies under other addresses (slower; hashes are kept).</summary>
    [ObservableProperty]
    private bool _compareFiles;

    /// <summary>Remove from library also deletes the video's file and its side files, after a confirmation.</summary>
    [ObservableProperty]
    private bool _alsoDeleteFiles;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    [NotifyCanExecuteChangedFor(nameof(FindCommand))]
    private bool _isBusy;

    [ObservableProperty]
    private string? _progressText;

    /// <summary>What the last search or removal did, or what went wrong; shown with the log buttons.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatus))]
    private string? _statusText;

    /// <summary>The video waiting for "Delete files" to be confirmed.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsConfirmingDelete), nameof(ConfirmText))]
    private DuplicateVideoRow? _pendingDelete;

    public bool IsNotBusy => !IsBusy;

    public bool HasStatus => !string.IsNullOrEmpty(StatusText);

    public bool IsConfirmingDelete => PendingDelete != null;

    public string ConfirmText => PendingDelete == null
        ? string.Empty
        : $"Delete {PendingDelete.Video.FilePath} and its thumbnail, subtitles and info file from the disk, and remove it from the library? This cannot be undone.";

    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private async Task FindAsync()
    {
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick, new { Action = "FindDuplicates", CompareFiles });
        _search = new CancellationTokenSource();
        IsBusy = true;
        ProgressText = "Looking for duplicates…";
        try
        {
            var progress = new Progress<(int Done, int Total)>(p =>
                ProgressText = p.Total == 0 ? "Comparing…" : $"Comparing files: {p.Done} of {p.Total}");
            var groups = await _finder.FindAsync(CompareFiles, progress, _search.Token);
            Groups.Clear();
            foreach (var group in groups)
                Groups.Add(new DuplicateGroupRow(group));
            StatusText = groups.Count == 0
                ? "No duplicates found."
                : $"Found {groups.Count} group{(groups.Count == 1 ? "" : "s")} of duplicates ({groups.Sum(g => g.Videos.Count)} videos).";
        }
        catch (OperationCanceledException)
        {
            StatusText = "Stopped. The files compared so far are remembered.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Finding duplicates failed");
            StatusText = $"Could not finish looking for duplicates: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
            ProgressText = null;
            _search.Dispose();
            _search = null;
        }
    }

    [RelayCommand]
    private void CancelFind()
    {
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick, new { Action = "CancelFindDuplicates" });
        _search?.Cancel();
    }

    [RelayCommand]
    private void OpenFolder(DuplicateVideoRow? row)
    {
        var folder = row?.Video.Folder;
        var existing = folder == null ? null : SubscriptionsViewModel.ExistingFolder(folder);
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick, new { Action = "OpenDuplicateFolder", Folder = folder });
        if (existing == null)
        {
            StatusText = $"{folder ?? "Its folder"} is not available.";
            return;
        }

        try
        {
            SystemShell.Start(new System.Diagnostics.ProcessStartInfo { FileName = existing, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not open {Folder}", existing);
            StatusText = $"Could not open {existing}: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task RemoveAsync(DuplicateVideoRow? row)
    {
        if (row == null)
            return;
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick,
            new { Action = "RemoveDuplicate", row.Video.Id, AlsoDeleteFiles });
        if (AlsoDeleteFiles && row.Video.FilePath != null)
        {
            PendingDelete = row;
            return;
        }

        await RemoveNowAsync(row, deleteFiles: false);
    }

    [RelayCommand]
    private async Task ConfirmDeleteAsync()
    {
        if (PendingDelete is { } row)
        {
            PendingDelete = null;
            await RemoveNowAsync(row, deleteFiles: true);
        }
    }

    [RelayCommand]
    private void CancelDelete() => PendingDelete = null;

    private async Task RemoveNowAsync(DuplicateVideoRow row, bool deleteFiles)
    {
        try
        {
            var deleted = await _finder.RemoveAsync(row.Video.Id, deleteFiles);
            foreach (var group in Groups.ToList())
            {
                group.Videos.Remove(row);
                if (group.Videos.Count < 2)
                    Groups.Remove(group);
            }

            StatusText = deleteFiles
                ? $"Removed {row.Title} from the library and deleted {deleted.Count} file{(deleted.Count == 1 ? "" : "s")}."
                : $"Removed {row.Title} from the library. Its files are still on the disk.";
            LibraryChanged?.Invoke();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not remove duplicate {VideoId}", row.Video.Id);
            StatusText = $"Could not remove {row.Title}: {ex.Message}";
        }
    }

    [RelayCommand]
    private void Close()
    {
        _search?.Cancel();
        CloseRequested?.Invoke();
    }
}
