using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Logging;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.ViewModels;

/// <summary>One discovered split video + audio pair shown in the Repair Split Downloads window.</summary>
public sealed partial class SplitDownloadRow : ObservableObject
{
    public SplitDownloadRow(SplitDownloadPair pair)
    {
        Pair = pair;
        _isSelected = !pair.MergedFileAlreadyExists;
        _statusLabel = pair.MergedFileAlreadyExists ? "Merged exists" : "Ready";
    }

    public SplitDownloadPair Pair { get; }

    public string Title => Pair.BaseStem;

    public string TargetLabel => $"→ {Path.GetFileName(Pair.OutputPath)}";

    public string SourceBadge => Pair.SourceKind == SplitPairSourceKind.FormatPiece ? "yt-dlp split" : "same-stem split";

    public string StreamDetails
    {
        get
        {
            var videoName = Path.GetFileName(Pair.VideoPath);
            var audioName = Path.GetFileName(Pair.AudioPath);
            var videoCodec = FormatVideoProbe(Pair.VideoProbe);
            var audioCodec = FormatAudioProbe(Pair.AudioProbe);
            var vSize = BackupService.FormatSize(Pair.VideoSizeBytes);
            var aSize = BackupService.FormatSize(Pair.AudioSizeBytes);

            var vPart = string.IsNullOrEmpty(videoCodec)
                ? $"Video: {videoName} ({vSize})"
                : $"Video: {videoName} ({videoCodec}, {vSize})";
            var aPart = string.IsNullOrEmpty(audioCodec)
                ? $"Audio: {audioName} ({aSize})"
                : $"Audio: {audioName} ({audioCodec}, {aSize})";

            return $"{vPart}  +  {aPart}";
        }
    }

    public string FolderDetails => Pair.MergedFileAlreadyExists && !string.IsNullOrEmpty(Pair.ExistingMergedPath)
        ? $"{Pair.Folder}  ·  Existing: {Path.GetFileName(Pair.ExistingMergedPath)}"
        : Pair.Folder;

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanMerge))]
    private bool _isMerging;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanMerge))]
    [NotifyPropertyChangedFor(nameof(CanPlay))]
    private bool _isRepaired;

    [ObservableProperty]
    private bool _hasFailed;

    [ObservableProperty]
    private string _statusLabel;

    [ObservableProperty]
    private string? _statusDetail;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanPlay))]
    private string? _repairedOutputPath;

    public bool IsWarning => !IsRepaired && !HasFailed && Pair.MergedFileAlreadyExists;

    public bool CanMerge => !IsMerging && !IsRepaired && !Pair.MergedFileAlreadyExists;

    public string? PlayPath => !string.IsNullOrEmpty(RepairedOutputPath)
        ? RepairedOutputPath
        : Pair.MergedFileAlreadyExists ? Pair.ExistingMergedPath : null;

    public bool CanPlay => !string.IsNullOrEmpty(PlayPath);

    public string MergeTip => $"Merge {Title} into {Path.GetFileName(Pair.OutputPath)}";

    public string ShowInFolderTip => $"Show files for {Title} in folder";

    public string PlayTip => $"Play {Title}";

    private static string FormatVideoProbe(MediaStreamSummary? probe)
    {
        if (probe == null)
            return string.Empty;
        var parts = new List<string>();
        if (probe.Width is > 0 && probe.Height is > 0)
            parts.Add($"{probe.Width}×{probe.Height}");
        if (!string.IsNullOrEmpty(probe.VideoCodec))
            parts.Add(probe.VideoCodec);
        return string.Join(" ", parts);
    }

    private static string FormatAudioProbe(MediaStreamSummary? probe)
    {
        if (probe == null || string.IsNullOrEmpty(probe.AudioCodec))
            return string.Empty;
        return probe.AudioCodec;
    }
}

/// <summary>
/// Library → Repair Split Downloads: finds downloads split into separate video + audio files,
/// merges them losslessly via FFmpeg (-c copy), optionally deletes the split originals, and links the DB.
/// </summary>
public partial class SplitDownloadRepairViewModel : ViewModelBase
{
    private readonly SplitDownloadRepairService _service;
    private readonly ILoggerService _logger;
    private CancellationTokenSource? _workCts;

    public SplitDownloadRepairViewModel(SplitDownloadRepairService service, ILoggerService? logger = null)
    {
        _service = service;
        _logger = logger ?? LoggerService.ForContext<SplitDownloadRepairViewModel>();
        _isFFmpegAvailable = _service.IsFFmpegAvailable();
    }

    public ObservableCollection<SplitDownloadRow> Rows { get; } = [];

    public event Action? CloseRequested;

    /// <summary>Raised after at least one split download was repaired so the library refreshes.</summary>
    public event Action? LibraryChanged;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowFFmpegWarning))]
    private bool _isFFmpegAvailable;

    public bool ShowFFmpegWarning => !IsFFmpegAvailable;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    [NotifyCanExecuteChangedFor(nameof(ScanCommand))]
    [NotifyCanExecuteChangedFor(nameof(RepairSelectedCommand))]
    private bool _isBusy;

    public bool IsNotBusy => !IsBusy;

    [ObservableProperty]
    private bool _useCustomFolder;

    [ObservableProperty]
    private string _customFolderPath = string.Empty;

    [ObservableProperty]
    private bool _probeStreams = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OriginalsModeHint))]
    private bool _deleteOriginals;

    [ObservableProperty]
    private bool _updateDatabase = true;

    [ObservableProperty]
    private string? _progressText;

    [ObservableProperty]
    private double _progressPercent;

    [ObservableProperty]
    private bool _isIndeterminateProgress = true;

    [ObservableProperty]
    private string _statusText = "Scan your library folders to find downloads split into separate video and audio files.";

    public int SelectedCount => Rows.Count(r => r.IsSelected && r.CanMerge);

    public string RepairSelectedLabel => SelectedCount > 0
        ? $"Repair Selected ({SelectedCount})"
        : "Repair Selected";

    public string OriginalsModeHint => DeleteOriginals
        ? "Deletes the original split video and audio files after the merged file is created and verified (sidecar .info.json and thumbnails are kept)."
        : "Keeps the original split files on disk after merging. Check 'Delete original split files after verified merge' to clean them up automatically.";

    partial void OnIsBusyChanged(bool value) => NotifySelectionChanged();

    private void NotifySelectionChanged()
    {
        OnPropertyChanged(nameof(SelectedCount));
        OnPropertyChanged(nameof(RepairSelectedLabel));
        RepairSelectedCommand.NotifyCanExecuteChanged();
    }

    private bool CanRepairSelected() => IsNotBusy && IsFFmpegAvailable && SelectedCount > 0;

    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private async Task ScanAsync()
    {
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick,
            new { Action = "ScanSplitDownloads", UseCustomFolder, CustomFolderPath, ProbeStreams });

        _workCts = new CancellationTokenSource();
        IsBusy = true;
        IsIndeterminateProgress = true;
        ProgressPercent = 0;
        ProgressText = "Scanning folders for split video + audio files…";
        IsFFmpegAvailable = _service.IsFFmpegAvailable();

        try
        {
            IReadOnlyList<string> folders;
            if (UseCustomFolder)
            {
                if (string.IsNullOrWhiteSpace(CustomFolderPath))
                {
                    StatusText = "Choose a folder to scan, or uncheck 'Scan a specific folder' to scan the whole library.";
                    return;
                }

                folders = [CustomFolderPath.Trim()];
            }
            else
            {
                folders = await _service.GetLibraryScanFoldersAsync(_workCts.Token);
            }

            var progress = new Progress<SplitScanProgress>(p =>
            {
                ProgressText = $"Scanned {p.FoldersScanned} folder{(p.FoldersScanned == 1 ? "" : "s")} · {p.FilesExamined} files · {p.PairsFound} split pair{(p.PairsFound == 1 ? "" : "s")} found";
            });

            var result = await Task.Run(
                () => _service.ScanAsync(folders, ProbeStreams, progress, _workCts.Token),
                _workCts.Token);

            IsFFmpegAvailable = result.FFmpegAvailable;
            ClearRows();
            foreach (var pair in result.Pairs)
            {
                var row = new SplitDownloadRow(pair);
                row.PropertyChanged += (_, args) =>
                {
                    if (args.PropertyName == nameof(SplitDownloadRow.IsSelected))
                        NotifySelectionChanged();
                };
                Rows.Add(row);
            }

            NotifySelectionChanged();

            if (!string.IsNullOrEmpty(result.ErrorMessage))
            {
                StatusText = result.ErrorMessage;
            }
            else if (result.Pairs.Count == 0)
            {
                var skippedNote = result.PartialFilesSkipped > 0
                    ? $" ({result.PartialFilesSkipped} incomplete .part/.temp file{(result.PartialFilesSkipped == 1 ? "" : "s")} skipped)"
                    : string.Empty;
                StatusText = $"No split video + audio downloads found across {result.FoldersScanned.Count} folder{(result.FoldersScanned.Count == 1 ? "" : "s")}{skippedNote}.";
            }
            else
            {
                var readyCount = result.Pairs.Count(p => !p.MergedFileAlreadyExists);
                var existingCount = result.Pairs.Count - readyCount;
                var existingNote = existingCount > 0 ? $" ({existingCount} already have a merged file)" : string.Empty;
                StatusText = $"Found {result.Pairs.Count} split download{(result.Pairs.Count == 1 ? "" : "s")}: {readyCount} ready to merge{existingNote}.";
            }
        }
        catch (OperationCanceledException)
        {
            StatusText = "Scan stopped.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Split download scan failed");
            StatusText = $"Scan failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
            ProgressText = null;
            _workCts?.Dispose();
            _workCts = null;
        }
    }

    [RelayCommand(CanExecute = nameof(CanRepairSelected))]
    private async Task RepairSelectedAsync()
    {
        var targets = Rows.Where(r => r.IsSelected && r.CanMerge).ToList();
        if (targets.Count == 0)
            return;

        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick,
            new { Action = "RepairSelectedSplitDownloads", Count = targets.Count, DeleteOriginals, UpdateDatabase });

        await RepairRowsAsync(targets);
    }

    [RelayCommand]
    private async Task RepairRowAsync(SplitDownloadRow? row)
    {
        if (row == null || !row.CanMerge || IsBusy)
            return;

        if (!IsFFmpegAvailable)
        {
            IsFFmpegAvailable = _service.IsFFmpegAvailable();
            if (!IsFFmpegAvailable)
            {
                StatusText = "FFmpeg was not found. Configure FFmpeg in Settings → External Tools.";
                return;
            }
        }

        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick,
            new { Action = "RepairSingleSplitDownload", Stem = row.Title, DeleteOriginals, UpdateDatabase });

        await RepairRowsAsync([row]);
    }

    private async Task RepairRowsAsync(IReadOnlyList<SplitDownloadRow> targets)
    {
        _workCts = new CancellationTokenSource();
        IsBusy = true;
        IsIndeterminateProgress = false;
        ProgressPercent = 0;

        var succeeded = 0;
        var failed = 0;

        try
        {
            for (var i = 0; i < targets.Count; i++)
            {
                _workCts.Token.ThrowIfCancellationRequested();
                var row = targets[i];
                row.IsMerging = true;
                row.HasFailed = false;
                row.StatusLabel = "Merging…";
                row.StatusDetail = null;
                ProgressText = $"Merging {i + 1} of {targets.Count}: {row.Title}";
                ProgressPercent = (double)i / targets.Count * 100.0;

                var result = await Task.Run(
                    () => _service.RepairPairAsync(row.Pair, DeleteOriginals, UpdateDatabase, _workCts.Token),
                    _workCts.Token);

                row.IsMerging = false;
                if (result.Success)
                {
                    succeeded++;
                    row.IsRepaired = true;
                    row.IsSelected = false;
                    row.RepairedOutputPath = result.OutputPath;
                    row.StatusLabel = "Repaired";
                    var sizeText = BackupService.FormatSize(result.OutputSizeBytes);
                    var dbNote = result.LinkedVideoId != null ? " · Linked in library" : string.Empty;
                    var cleanNote = result.DeletedOriginals ? " · Originals removed" : string.Empty;
                    row.StatusDetail = $"Saved {Path.GetFileName(result.OutputPath)} ({sizeText}){dbNote}{cleanNote}";
                }
                else
                {
                    failed++;
                    row.HasFailed = true;
                    row.StatusLabel = "Failed";
                    row.StatusDetail = result.ErrorMessage;
                }

                ProgressPercent = (double)(i + 1) / targets.Count * 100.0;
            }

            if (succeeded > 0)
                LibraryChanged?.Invoke();

            StatusText = failed == 0
                ? $"Repaired {succeeded} split download{(succeeded == 1 ? "" : "s")}."
                : $"Repaired {succeeded}, failed {failed}. Check individual rows or the log for details.";
        }
        catch (OperationCanceledException)
        {
            foreach (var row in targets.Where(r => r.IsMerging))
            {
                row.IsMerging = false;
                row.StatusLabel = "Ready";
            }

            if (succeeded > 0)
                LibraryChanged?.Invoke();

            StatusText = $"Stopped after repairing {succeeded} of {targets.Count} split download{(targets.Count == 1 ? "" : "s")}.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Batch split repair failed");
            StatusText = $"Repair stopped with an error: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
            ProgressText = null;
            IsIndeterminateProgress = true;
            NotifySelectionChanged();
            _workCts?.Dispose();
            _workCts = null;
        }
    }

    [RelayCommand]
    private void SelectAll()
    {
        foreach (var row in Rows)
        {
            if (row.CanMerge)
                row.IsSelected = true;
        }

        NotifySelectionChanged();
    }

    [RelayCommand]
    private void SelectNone()
    {
        foreach (var row in Rows)
            row.IsSelected = false;

        NotifySelectionChanged();
    }

    [RelayCommand]
    private void CancelWork()
    {
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick, new { Action = "CancelSplitRepair" });
        _workCts?.Cancel();
    }

    [RelayCommand]
    private void ShowInFolder(SplitDownloadRow? row)
    {
        if (row == null)
            return;

        var target = !string.IsNullOrEmpty(row.RepairedOutputPath) && File.Exists(row.RepairedOutputPath)
            ? row.RepairedOutputPath
            : File.Exists(row.Pair.VideoPath)
                ? row.Pair.VideoPath
                : row.Pair.AudioPath;

        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick,
            new { Action = "ShowSplitDownloadInFolder", Target = target, Folder = row.Pair.Folder });

        try
        {
            SystemShell.RevealFile(target, row.Pair.Folder);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not reveal split download file {Target}", target);
            StatusText = $"Could not open folder: {ex.Message}";
        }
    }

    [RelayCommand]
    private void Close()
    {
        _workCts?.Cancel();
        CloseRequested?.Invoke();
    }

    private void ClearRows()
    {
        Rows.Clear();
    }
}
