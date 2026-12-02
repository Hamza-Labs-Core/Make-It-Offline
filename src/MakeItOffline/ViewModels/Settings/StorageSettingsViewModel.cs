using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Logging;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.ViewModels.Settings;

/// <summary>
/// The Storage part of Settings: free space of every drive the library uses, library totals on Analyze, the
/// free-space limit that pauses downloads, and auto-delete of old downloads (Preview, Delete now with confirmation).
/// </summary>
public partial class StorageSettingsViewModel : ViewModelBase
{
    private readonly Func<AppSettings> _getSettings;
    private readonly StorageOverview _overview;
    private readonly IAutoDeleteService _autoDelete;
    private readonly IOperationsHistoryService? _history;
    private readonly ILoggerService _logger;
    private bool _drivesLoaded;

    public StorageSettingsViewModel(Func<AppSettings> getSettings, StorageOverview overview, IAutoDeleteService autoDelete,
        IOperationsHistoryService? history = null)
    {
        _getSettings = getSettings;
        _overview = overview;
        _autoDelete = autoDelete;
        _history = history;
        _logger = LoggerService.ForContext<StorageSettingsViewModel>();
        Candidates.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasCandidates));
    }

    /// <summary>The settings the storage values are saved in.</summary>
    public AppSettings Settings => _getSettings();

    public ObservableCollection<DriveUsage> Drives { get; } = new();

    [ObservableProperty]
    private string _drivesText = "Drives are read when this page opens.";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTotals))]
    private StorageTotals? _totals;

    public bool HasTotals => Totals != null;

    public ObservableCollection<AutoDeleteCandidate> Candidates { get; } = new();

    public bool HasCandidates => Candidates.Count > 0;

    [ObservableProperty]
    private string? _previewText;

    /// <summary>Delete now was pressed and waits for Confirm or Cancel.</summary>
    [ObservableProperty]
    private bool _isConfirmingDelete;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    [NotifyCanExecuteChangedFor(nameof(AnalyzeCommand), nameof(PreviewDeleteCommand), nameof(DeleteNowCommand), nameof(ConfirmDeleteCommand))]
    private bool _isBusy;

    public bool IsNotBusy => !IsBusy;

    /// <summary>What the last action did, or what went wrong. Shown with the log buttons.</summary>
    [ObservableProperty]
    private string? _statusText;

    /// <summary>Reads the drives the first time the Settings page is shown, never at startup.</summary>
    public void EnsureDrivesLoaded()
    {
        if (_drivesLoaded)
            return;
        _drivesLoaded = true;
        _ = RefreshDrivesAsync();
    }

    [RelayCommand]
    private async Task RefreshDrivesAsync()
    {
        _drivesLoaded = true;
        DrivesText = "Reading drives…";
        try
        {
            var drives = await _overview.GetDrivesAsync(Settings.DownloadFolder);
            Drives.Clear();
            foreach (var drive in drives)
                Drives.Add(drive);
            DrivesText = drives.Count == 0 ? "No download folders found." : $"{drives.Count} drive{(drives.Count == 1 ? "" : "s")} used by the library";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Reading the drives failed");
            DrivesText = "Could not read the drives.";
            StatusText = $"Could not read the drives: {ex.Message}";
        }
    }

    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private async Task AnalyzeAsync()
    {
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick, new { Action = "AnalyzeStorage" });
        IsBusy = true;
        try
        {
            Totals = await _overview.AnalyzeAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Storage analysis failed");
            StatusText = $"Analyze failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private async Task PreviewDeleteAsync()
    {
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick, new { Action = "PreviewAutoDelete" });
        IsBusy = true;
        try
        {
            var candidates = await _autoDelete.PreviewAsync();
            Candidates.Clear();
            foreach (var candidate in candidates)
                Candidates.Add(candidate);
            PreviewText = candidates.Count == 0
                ? "Nothing to delete with these settings."
                : $"{candidates.Count} video{(candidates.Count == 1 ? "" : "s")} would be deleted, freeing {DiskSpace.Format(candidates.Sum(c => c.Bytes))}.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Auto-delete preview failed");
            StatusText = $"Preview failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private async Task DeleteNowAsync()
    {
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick, new { Action = "DeleteNow" });
        await PreviewDeleteAsync();
        IsConfirmingDelete = Candidates.Count > 0;
    }

    [RelayCommand]
    private void CancelDelete()
    {
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick, new { Action = "CancelDeleteNow" });
        IsConfirmingDelete = false;
    }

    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private async Task ConfirmDeleteAsync()
    {
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick, new { Action = "ConfirmDeleteNow" });
        IsConfirmingDelete = false;
        IsBusy = true;
        try
        {
            var result = await AutoDeleteRunner.RecordAsync(_autoDelete, _history);
            StatusText = result.Report;
            Candidates.Clear();
            PreviewText = null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Delete now failed");
            StatusText = $"Delete now failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
