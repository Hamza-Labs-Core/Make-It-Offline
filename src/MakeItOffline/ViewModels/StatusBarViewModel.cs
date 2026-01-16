using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.ViewModels;

/// <summary>
/// ViewModel for the bottom status bar
/// </summary>
public partial class StatusBarViewModel : ViewModelBase
{
    [ObservableProperty]
    private ObservableCollection<BackgroundJob> _activeJobs = new();

    [ObservableProperty]
    private ObservableCollection<BackgroundJob> _completedJobs = new();

    [ObservableProperty]
    private bool _isExpanded = false;

    [ObservableProperty]
    private bool _hasActiveJobs = false;

    [ObservableProperty]
    private string _statusSummary = "Ready";

    [ObservableProperty]
    private int _totalActiveJobs = 0;

    [ObservableProperty]
    private int _downloadingCount = 0;

    [ObservableProperty]
    private int _queuedDownloadsCount = 0;

    [ObservableProperty]
    private double _overallProgress = 0.0;

    public StatusBarViewModel()
    {
        ActiveJobs.CollectionChanged += (s, e) => UpdateStatusSummary();
    }

    /// <summary>
    /// Adds a new background job to track
    /// </summary>
    public void AddJob(BackgroundJob job)
    {
        ActiveJobs.Add(job);
        job.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(BackgroundJob.Status))
            {
                UpdateStatusSummary();

                // Move to completed when done
                if (job.Status == BackgroundJobStatus.Complete ||
                    job.Status == BackgroundJobStatus.Failed ||
                    job.Status == BackgroundJobStatus.Cancelled)
                {
                    RemoveJobAfterDelay(job);
                }
            }
        };
        UpdateStatusSummary();
    }

    /// <summary>
    /// Removes a job from active list after a delay
    /// </summary>
    private async void RemoveJobAfterDelay(BackgroundJob job)
    {
        await System.Threading.Tasks.Task.Delay(3000); // Keep completed jobs visible for 3 seconds

        if (ActiveJobs.Contains(job))
        {
            ActiveJobs.Remove(job);
            CompletedJobs.Insert(0, job);

            // Keep only last 50 completed jobs
            while (CompletedJobs.Count > 50)
            {
                CompletedJobs.RemoveAt(CompletedJobs.Count - 1);
            }
        }
    }

    /// <summary>
    /// Updates the status summary text
    /// </summary>
    private void UpdateStatusSummary()
    {
        TotalActiveJobs = ActiveJobs.Count;
        HasActiveJobs = TotalActiveJobs > 0;

        DownloadingCount = ActiveJobs.Count(j =>
            j.JobType == BackgroundJobType.Download &&
            j.Status == BackgroundJobStatus.Running);

        QueuedDownloadsCount = ActiveJobs.Count(j =>
            j.JobType == BackgroundJobType.Download &&
            j.Status == BackgroundJobStatus.Queued);

        if (!HasActiveJobs)
        {
            StatusSummary = "Ready";
            OverallProgress = 0;
            return;
        }

        var runningJobs = ActiveJobs.Where(j => j.Status == BackgroundJobStatus.Running).ToList();

        if (runningJobs.Any())
        {
            // Calculate overall progress from running jobs
            OverallProgress = runningJobs.Average(j => j.Progress);

            if (runningJobs.Count == 1)
            {
                StatusSummary = runningJobs[0].Summary;
            }
            else
            {
                var downloadJobs = runningJobs.Where(j => j.JobType == BackgroundJobType.Download).Count();
                var otherJobs = runningJobs.Count - downloadJobs;

                if (downloadJobs > 0 && otherJobs == 0)
                {
                    StatusSummary = $"{downloadJobs} download{(downloadJobs > 1 ? "s" : "")} active";
                }
                else if (downloadJobs == 0 && otherJobs > 0)
                {
                    StatusSummary = $"{otherJobs} background job{(otherJobs > 1 ? "s" : "")} running";
                }
                else
                {
                    StatusSummary = $"{runningJobs.Count} jobs running";
                }
            }
        }
        else
        {
            var queuedCount = ActiveJobs.Count(j => j.Status == BackgroundJobStatus.Queued);
            StatusSummary = $"{queuedCount} job{(queuedCount > 1 ? "s" : "")} queued";
            OverallProgress = 0;
        }
    }

    /// <summary>
    /// Toggles the expanded state of the status bar
    /// </summary>
    [RelayCommand]
    private void ToggleExpanded()
    {
        IsExpanded = !IsExpanded;
    }

    /// <summary>
    /// Pauses all pausable jobs
    /// </summary>
    [RelayCommand]
    private void PauseAll()
    {
        foreach (var job in ActiveJobs.Where(j => j.IsPausable && j.Status == BackgroundJobStatus.Running))
        {
            job.Status = BackgroundJobStatus.Paused;
        }
    }

    /// <summary>
    /// Cancels all cancellable jobs
    /// </summary>
    [RelayCommand]
    private void CancelAll()
    {
        foreach (var job in ActiveJobs.Where(j => j.IsCancellable).ToList())
        {
            job.Status = BackgroundJobStatus.Cancelled;
        }
    }

    /// <summary>
    /// Clears all completed jobs from history
    /// </summary>
    [RelayCommand]
    private void ClearCompleted()
    {
        CompletedJobs.Clear();
    }

    /// <summary>
    /// Cancels a specific job
    /// </summary>
    [RelayCommand]
    private void CancelJob(BackgroundJob job)
    {
        if (job.IsCancellable)
        {
            job.Status = BackgroundJobStatus.Cancelled;
        }
    }

    /// <summary>
    /// Shows details for a specific job
    /// </summary>
    [RelayCommand]
    private void ShowJobDetails(BackgroundJob job)
    {
        // This will be connected to a detail panel or popup
        // For now, just expand the status bar
        IsExpanded = true;
    }
}
