using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.ViewModels;

/// <summary>
/// ViewModel for managing scheduled downloads
/// </summary>
public partial class ScheduledDownloadViewModel : ViewModelBase
{
    private readonly IScheduledDownloadRepository _repository;
    private readonly IChannelRepository _channelRepository;
    private readonly IProfileRepository _profileRepository;
    private readonly SchedulerService _schedulerService;
    private readonly ILoggerService _logger;

    [ObservableProperty]
    private ObservableCollection<ScheduledDownload> _schedules = new();

    [ObservableProperty]
    private ObservableCollection<Channel> _availableChannels = new();

    [ObservableProperty]
    private ObservableCollection<DownloadProfile> _availableProfiles = new();

    [ObservableProperty]
    private ScheduledDownload? _selectedSchedule;

    [ObservableProperty]
    private bool _isAddDialogOpen = false;

    [ObservableProperty]
    private bool _isEditDialogOpen = false;

    [ObservableProperty]
    private string _newScheduleName = string.Empty;

    [ObservableProperty]
    private string _newScheduleUrl = string.Empty;

    [ObservableProperty]
    private int? _newScheduleChannelId;

    [ObservableProperty]
    private ScheduleType _newScheduleType = ScheduleType.Daily;

    [ObservableProperty]
    private string _newScheduleCronExpression = string.Empty;

    [ObservableProperty]
    private DateTime _newScheduleNextRunTime = DateTime.Now.AddHours(1);

    [ObservableProperty]
    private int? _newScheduleProfileId;

    [ObservableProperty]
    private bool _newScheduleIsEnabled = true;

    [ObservableProperty]
    private ScheduleStatistics? _statistics;

    [ObservableProperty]
    private bool _isLoading = false;

    public ScheduledDownloadViewModel(
        IScheduledDownloadRepository repository,
        IChannelRepository channelRepository,
        IProfileRepository profileRepository,
        SchedulerService schedulerService)
    {
        _logger = LoggerService.ForContext<ScheduledDownloadViewModel>();
        _repository = repository;
        _channelRepository = channelRepository;
        _profileRepository = profileRepository;
        _schedulerService = schedulerService;

        // Load initial data
        _ = LoadSchedulesAsync();
        _ = LoadChannelsAsync();
        _ = LoadProfilesAsync();
        _ = LoadStatisticsAsync();
    }

    #region Data Loading

    private async Task LoadSchedulesAsync()
    {
        try
        {
            IsLoading = true;
            var schedules = await _repository.GetAllAsync();
            Schedules = new ObservableCollection<ScheduledDownload>(schedules);
            _logger.LogDebug("Loaded {Count} scheduled downloads", Schedules.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading scheduled downloads");
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task LoadChannelsAsync()
    {
        try
        {
            var channels = await _channelRepository.GetAllAsync();
            AvailableChannels = new ObservableCollection<Channel>(channels);
            _logger.LogDebug("Loaded {Count} channels for schedule selection", AvailableChannels.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading channels");
        }
    }

    private async Task LoadProfilesAsync()
    {
        try
        {
            var profiles = await _profileRepository.GetAllAsync();
            AvailableProfiles = new ObservableCollection<DownloadProfile>(profiles);
            _logger.LogDebug("Loaded {Count} download profiles for schedule selection", AvailableProfiles.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading download profiles");
        }
    }

    private async Task LoadStatisticsAsync()
    {
        try
        {
            Statistics = await _schedulerService.GetStatisticsAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading schedule statistics");
        }
    }

    #endregion

    #region Commands

    [RelayCommand]
    private void ShowAddDialog()
    {
        ResetDialogFields();
        IsAddDialogOpen = true;
    }

    [RelayCommand]
    private void CloseAddDialog()
    {
        IsAddDialogOpen = false;
    }

    [RelayCommand]
    private async Task AddScheduleAsync()
    {
        if (string.IsNullOrWhiteSpace(NewScheduleName))
        {
            _logger.LogWarning("Cannot add schedule: Name is required");
            return;
        }

        if (string.IsNullOrWhiteSpace(NewScheduleUrl) && !NewScheduleChannelId.HasValue)
        {
            _logger.LogWarning("Cannot add schedule: Either URL or Channel must be specified");
            return;
        }

        try
        {
            var schedule = new ScheduledDownload
            {
                Name = NewScheduleName,
                Url = string.IsNullOrWhiteSpace(NewScheduleUrl) ? null : NewScheduleUrl,
                ChannelId = NewScheduleChannelId,
                ScheduleType = NewScheduleType,
                CronExpression = string.IsNullOrWhiteSpace(NewScheduleCronExpression) ? null : NewScheduleCronExpression,
                NextRunTime = NewScheduleNextRunTime.ToUniversalTime(),
                DownloadProfileId = NewScheduleProfileId,
                IsEnabled = NewScheduleIsEnabled,
                CreatedAt = DateTime.UtcNow
            };

            var created = await _schedulerService.CreateScheduleAsync(schedule);
            Schedules.Add(created);
            IsAddDialogOpen = false;

            await LoadStatisticsAsync();

            _logger.LogInformation("Added new schedule: {ScheduleName}", created.Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding schedule: {ScheduleName}", NewScheduleName);
        }
    }

    [RelayCommand]
    private void ShowEditDialog(ScheduledDownload? schedule)
    {
        if (schedule == null)
            return;

        SelectedSchedule = schedule;
        NewScheduleName = schedule.Name;
        NewScheduleUrl = schedule.Url ?? string.Empty;
        NewScheduleChannelId = schedule.ChannelId;
        NewScheduleType = schedule.ScheduleType;
        NewScheduleCronExpression = schedule.CronExpression ?? string.Empty;
        NewScheduleNextRunTime = schedule.NextRunTime.ToLocalTime();
        NewScheduleProfileId = schedule.DownloadProfileId;
        NewScheduleIsEnabled = schedule.IsEnabled;

        IsEditDialogOpen = true;
    }

    [RelayCommand]
    private void CloseEditDialog()
    {
        IsEditDialogOpen = false;
        SelectedSchedule = null;
    }

    [RelayCommand]
    private async Task UpdateScheduleAsync()
    {
        if (SelectedSchedule == null)
            return;

        try
        {
            SelectedSchedule.Name = NewScheduleName;
            SelectedSchedule.Url = string.IsNullOrWhiteSpace(NewScheduleUrl) ? null : NewScheduleUrl;
            SelectedSchedule.ChannelId = NewScheduleChannelId;
            SelectedSchedule.ScheduleType = NewScheduleType;
            SelectedSchedule.CronExpression = string.IsNullOrWhiteSpace(NewScheduleCronExpression) ? null : NewScheduleCronExpression;
            SelectedSchedule.NextRunTime = NewScheduleNextRunTime.ToUniversalTime();
            SelectedSchedule.DownloadProfileId = NewScheduleProfileId;
            SelectedSchedule.IsEnabled = NewScheduleIsEnabled;

            var updated = await _schedulerService.UpdateScheduleAsync(SelectedSchedule);

            // Update in collection
            var index = Schedules.IndexOf(SelectedSchedule);
            if (index >= 0)
            {
                Schedules[index] = updated;
            }

            IsEditDialogOpen = false;
            SelectedSchedule = null;

            await LoadStatisticsAsync();

            _logger.LogInformation("Updated schedule: {ScheduleName}", updated.Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating schedule: {ScheduleName}", SelectedSchedule?.Name);
        }
    }

    [RelayCommand]
    private async Task DeleteScheduleAsync(ScheduledDownload? schedule)
    {
        if (schedule == null)
            return;

        try
        {
            await _schedulerService.DeleteScheduleAsync(schedule.Id);
            Schedules.Remove(schedule);

            await LoadStatisticsAsync();

            _logger.LogInformation("Deleted schedule: {ScheduleName}", schedule.Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting schedule: {ScheduleName}", schedule.Name);
        }
    }

    [RelayCommand]
    private async Task ToggleScheduleAsync(ScheduledDownload? schedule)
    {
        if (schedule == null)
            return;

        try
        {
            schedule.IsEnabled = !schedule.IsEnabled;
            await _schedulerService.UpdateScheduleAsync(schedule);

            await LoadStatisticsAsync();

            _logger.LogInformation("Toggled schedule {ScheduleName}: IsEnabled={IsEnabled}",
                schedule.Name, schedule.IsEnabled);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error toggling schedule: {ScheduleName}", schedule?.Name ?? "Unknown");
            schedule.IsEnabled = !schedule.IsEnabled; // Revert on error
        }
    }

    [RelayCommand]
    private async Task ExecuteNowAsync(ScheduledDownload? schedule)
    {
        if (schedule == null)
            return;

        try
        {
            _logger.LogInformation("Manually executing schedule: {ScheduleName}", schedule.Name);
            await _schedulerService.ExecuteScheduleAsync(schedule.Id);

            // Reload schedules to reflect updated times
            await LoadSchedulesAsync();
            await LoadStatisticsAsync();

            _logger.LogInformation("Schedule executed successfully: {ScheduleName}", schedule.Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing schedule: {ScheduleName}", schedule.Name);
        }
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        await LoadSchedulesAsync();
        await LoadStatisticsAsync();
    }

    #endregion

    #region Helper Methods

    private void ResetDialogFields()
    {
        NewScheduleName = string.Empty;
        NewScheduleUrl = string.Empty;
        NewScheduleChannelId = null;
        NewScheduleType = ScheduleType.Daily;
        NewScheduleCronExpression = string.Empty;
        NewScheduleNextRunTime = DateTime.Now.AddHours(1);
        NewScheduleProfileId = null;
        NewScheduleIsEnabled = true;
    }

    /// <summary>
    /// Get display text for schedule type
    /// </summary>
    public static string GetScheduleTypeDisplay(ScheduleType type)
    {
        return type switch
        {
            ScheduleType.Once => "One-time",
            ScheduleType.Daily => "Daily",
            ScheduleType.Weekly => "Weekly",
            ScheduleType.Monthly => "Monthly",
            ScheduleType.Custom => "Custom (Cron)",
            _ => "Unknown"
        };
    }

    /// <summary>
    /// Get all schedule type options for UI binding
    /// </summary>
    public static ScheduleType[] ScheduleTypes => Enum.GetValues<ScheduleType>();

    #endregion
}
