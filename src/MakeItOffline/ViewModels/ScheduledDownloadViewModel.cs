using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Logging;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.ViewModels;

/// <summary>
/// The Schedules tab of Subscriptions: lists the schedules, and adds, edits, deletes and runs them.
/// Nothing is loaded until the tab is first shown.
/// </summary>
public partial class ScheduledDownloadViewModel : ViewModelBase
{
    private readonly IScheduledDownloadRepository _repository;
    private readonly IChannelRepository _channelRepository;
    private readonly SchedulerService _schedulerService;
    private readonly ILoggerService _logger;
    private Task? _firstLoad;

    [ObservableProperty]
    private ObservableCollection<ScheduledDownload> _schedules = new();

    [ObservableProperty]
    private ObservableCollection<Channel> _availableChannels = new();

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private bool _isLoaded;

    // ===== The add/edit form =====

    /// <summary>The schedule being edited; null while adding one.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FormTitle), nameof(SaveLabel))]
    private ScheduledDownload? _editingSchedule;

    [ObservableProperty]
    private bool _isFormOpen;

    [ObservableProperty]
    private string _newScheduleName = string.Empty;

    [ObservableProperty]
    private Channel? _newScheduleChannel;

    [ObservableProperty]
    private string _newScheduleUrl = string.Empty;

    [ObservableProperty]
    private ScheduleType _newScheduleType = ScheduleType.Daily;

    [ObservableProperty]
    private DateTimeOffset? _newScheduleDate;

    [ObservableProperty]
    private TimeSpan? _newScheduleTime;

    /// <summary>Use a cron expression instead of the repeat, date and time (Advanced).</summary>
    [ObservableProperty]
    private bool _useCronExpression;

    [ObservableProperty]
    private string _newScheduleCronExpression = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasValidationMessage))]
    private string _validationMessage = string.Empty;

    public bool HasValidationMessage => ValidationMessage.Length > 0;

    public string FormTitle => EditingSchedule == null ? "Add schedule" : "Edit schedule";

    public string SaveLabel => EditingSchedule == null ? "Add schedule" : "Save schedule";

    /// <summary>The repeats offered in the form; cron is under Advanced.</summary>
    public static ScheduleType[] RepeatTypes { get; } = [ScheduleType.Once, ScheduleType.Daily, ScheduleType.Weekly, ScheduleType.Monthly];

    // ===== Delete, run now =====

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDeleteConfirmOpen))]
    private ScheduledDownload? _pendingDelete;

    public bool IsDeleteConfirmOpen => PendingDelete != null;

    [ObservableProperty]
    private bool _isRunning;

    /// <summary>What the last "Run now" did; shown with the log actions until closed.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRunResult))]
    private string _runResult = string.Empty;

    public bool HasRunResult => RunResult.Length > 0;

    public ScheduledDownloadViewModel(
        IScheduledDownloadRepository repository,
        IChannelRepository channelRepository,
        SchedulerService schedulerService)
    {
        _logger = LoggerService.ForContext<ScheduledDownloadViewModel>();
        _repository = repository;
        _channelRepository = channelRepository;
        _schedulerService = schedulerService;
    }

    /// <summary>Loads the schedules the first time the tab is shown; later calls wait for that same load.</summary>
    public Task EnsureLoadedAsync() => _firstLoad ??= LoadAsync();

    /// <summary>Reloads the schedules and the channels to choose from.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            IsLoading = true;
            await LoadSchedulesAsync();
            var channels = await _channelRepository.GetAllAsync();
            AvailableChannels = new ObservableCollection<Channel>(channels.OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase));
            IsLoaded = true;
            _logger.LogDebug("Schedules tab loaded: {Schedules} schedule(s), {Channels} channel(s)", Schedules.Count, AvailableChannels.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading scheduled downloads");
            RunResult = $"Could not load the schedules: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task LoadSchedulesAsync()
    {
        var schedules = await _repository.GetAllAsync();
        Schedules = new ObservableCollection<ScheduledDownload>(schedules);
    }

    // ===== Form =====

    [RelayCommand]
    private async Task ShowAddDialogAsync()
    {
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick, new { Action = "AddSchedule" });
        await EnsureLoadedAsync();
        OpenForm(null);
    }

    /// <summary>Opens the form to add a schedule for this channel.</summary>
    public async Task ShowAddForChannelAsync(Channel channel)
    {
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick,
            new { Action = "ScheduleChannel", ChannelId = channel.Id, ChannelName = channel.Name });
        await EnsureLoadedAsync();
        OpenForm(null);
        NewScheduleChannel = AvailableChannels.FirstOrDefault(c => c.Id == channel.Id);
        if (NewScheduleChannel == null)
        {
            AvailableChannels.Add(channel);
            NewScheduleChannel = channel;
        }

        NewScheduleName = $"Check {channel.Name}";
    }

    [RelayCommand]
    private void ShowEditDialog(ScheduledDownload? schedule)
    {
        if (schedule == null)
            return;

        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick,
            new { Action = "EditSchedule", ScheduleId = schedule.Id, ScheduleName = schedule.Name });
        OpenForm(schedule);
        NewScheduleName = schedule.Name;
        NewScheduleUrl = schedule.Url ?? string.Empty;
        NewScheduleChannel = schedule.ChannelId is int channelId ? AvailableChannels.FirstOrDefault(c => c.Id == channelId) : null;
        UseCronExpression = schedule.ScheduleType == ScheduleType.Custom;
        NewScheduleType = UseCronExpression ? ScheduleType.Daily : schedule.ScheduleType;
        NewScheduleCronExpression = schedule.CronExpression ?? string.Empty;
        var local = schedule.LocalNextRunTime;
        NewScheduleDate = new DateTimeOffset(local.Date);
        NewScheduleTime = local.TimeOfDay;
    }

    private void OpenForm(ScheduledDownload? editing)
    {
        EditingSchedule = editing;
        var inAnHour = DateTime.Now.AddHours(1);
        NewScheduleName = string.Empty;
        NewScheduleChannel = null;
        NewScheduleUrl = string.Empty;
        NewScheduleType = ScheduleType.Daily;
        NewScheduleDate = new DateTimeOffset(inAnHour.Date);
        NewScheduleTime = new TimeSpan(inAnHour.Hour, 0, 0);
        UseCronExpression = false;
        NewScheduleCronExpression = string.Empty;
        ValidationMessage = string.Empty;
        IsFormOpen = true;
    }

    [RelayCommand]
    private void ClearChannel() => NewScheduleChannel = null;

    [RelayCommand]
    private void CloseForm()
    {
        IsFormOpen = false;
        EditingSchedule = null;
        ValidationMessage = string.Empty;
    }

    /// <summary>
    /// Why the form cannot be saved, or null when it can. <paramref name="nextRunUtc"/> is when it runs first.
    /// </summary>
    internal string? Validate(DateTime nowUtc, out DateTime nextRunUtc)
    {
        nextRunUtc = default;
        if (string.IsNullOrWhiteSpace(NewScheduleName))
            return "Give the schedule a name";

        var url = NewScheduleUrl.Trim();
        if (NewScheduleChannel == null && url.Length == 0)
            return "Choose a channel or enter a URL";
        if (NewScheduleChannel != null && url.Length > 0)
            return "Choose a channel or enter a URL, not both";
        if (url.Length > 0 && !(Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)))
            return $"Not a web address: {url}";

        if (UseCronExpression)
        {
            if (!IsCronExpression(NewScheduleCronExpression))
                return "Not a cron expression: use five parts, minute hour day month weekday, e.g. 0 2 * * *";
            var nextLocal = SchedulerService.ParseCronExpression(NewScheduleCronExpression.Trim(), nowUtc.ToLocalTime());
            nextRunUtc = DateTime.SpecifyKind(nextLocal, DateTimeKind.Local).ToUniversalTime();
            return null;
        }

        if (NewScheduleDate is not { } date || NewScheduleTime is not { } time)
            return "Choose a date and a time";

        var chosenUtc = DateTime.SpecifyKind(date.Date + time, DateTimeKind.Local).ToUniversalTime();
        if (chosenUtc > nowUtc)
        {
            nextRunUtc = chosenUtc;
            return null;
        }

        if (NewScheduleType == ScheduleType.Once)
            return "That time has passed: choose a time in the future";

        // A repeating schedule starts at its next time from now
        nextRunUtc = SchedulerService.NextOccurrenceAfter(NewScheduleType, chosenUtc, nowUtc);
        return null;
    }

    /// <summary>Five parts, each a number, a range, a list, * or */n.</summary>
    internal static bool IsCronExpression(string? expression)
    {
        var parts = (expression ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 5 && parts.All(p => Regex.IsMatch(p, @"^(\*(/\d+)?|\d+(-\d+)?(,\d+(-\d+)?)*)$"));
    }

    /// <summary>Adds the schedule, or saves the one being edited. Shows why when it cannot.</summary>
    [RelayCommand]
    private async Task SaveScheduleAsync()
    {
        var editing = EditingSchedule;
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick, new
        {
            Action = editing == null ? "SaveNewSchedule" : "SaveSchedule",
            ScheduleId = editing?.Id,
            Name = NewScheduleName,
            ChannelId = NewScheduleChannel?.Id,
            Url = NewScheduleUrl,
            Type = UseCronExpression ? ScheduleType.Custom : NewScheduleType
        });

        var problem = Validate(DateTime.UtcNow, out var nextRun);
        if (problem != null)
        {
            ValidationMessage = problem;
            _logger.LogWarning("Schedule not saved: {Problem}", problem);
            return;
        }

        var schedule = editing ?? new ScheduledDownload { Name = NewScheduleName.Trim(), CreatedAt = DateTime.UtcNow };
        schedule.Name = NewScheduleName.Trim();
        schedule.Url = NewScheduleChannel == null ? NewScheduleUrl.Trim() : null;
        schedule.ChannelId = NewScheduleChannel?.Id;
        schedule.ScheduleType = UseCronExpression ? ScheduleType.Custom : NewScheduleType;
        schedule.CronExpression = UseCronExpression ? NewScheduleCronExpression.Trim() : null;
        schedule.NextRunTime = nextRun;
        // The queue has no download profiles, so schedules do not offer one
        schedule.DownloadProfileId = null;
        if (editing == null)
            schedule.IsEnabled = true;

        try
        {
            if (editing == null)
            {
                schedule.Channel = null;
                await _schedulerService.CreateScheduleAsync(schedule);
            }
            else
            {
                await _schedulerService.UpdateScheduleAsync(schedule);
            }

            CloseForm();
            await LoadSchedulesAsync();
            _logger.LogInformation("Schedule saved: {ScheduleName} (ID: {ScheduleId}), next run {NextRunTime:u}",
                schedule.Name, schedule.Id, schedule.NextRunTime);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving schedule: {ScheduleName}", schedule.Name);
            ValidationMessage = $"Could not save: {ex.Message}";
        }
    }

    // ===== Row actions =====

    [RelayCommand]
    private void RequestDeleteSchedule(ScheduledDownload? schedule) => PendingDelete = schedule;

    [RelayCommand]
    private void CancelDelete() => PendingDelete = null;

    [RelayCommand]
    private async Task ConfirmDeleteAsync()
    {
        var schedule = PendingDelete;
        PendingDelete = null;
        if (schedule == null)
            return;

        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick,
            new { Action = "DeleteSchedule", ScheduleId = schedule.Id, ScheduleName = schedule.Name });
        try
        {
            await _schedulerService.DeleteScheduleAsync(schedule.Id);
            Schedules.Remove(schedule);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting schedule: {ScheduleName}", schedule.Name);
            RunResult = $"Could not delete {schedule.Name}: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task ToggleScheduleAsync(ScheduledDownload? schedule)
    {
        if (schedule == null)
            return;

        schedule.IsEnabled = !schedule.IsEnabled;
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick,
            new { Action = "ToggleSchedule", ScheduleId = schedule.Id, ScheduleName = schedule.Name, schedule.IsEnabled });
        try
        {
            if (schedule.IsEnabled && schedule.NextRunTime <= DateTime.UtcNow)
            {
                // Switched back on: it runs at its next time from now, not straight away for every missed time
                if (schedule.ScheduleType == ScheduleType.Once)
                {
                    schedule.IsEnabled = false;
                    RunResult = $"{schedule.Name}: its time has passed. Edit it to choose a new time.";
                    return;
                }

                schedule.NextRunTime = schedule.ScheduleType == ScheduleType.Custom && schedule.CronExpression is { } cron
                    ? DateTime.SpecifyKind(SchedulerService.ParseCronExpression(cron, DateTime.Now), DateTimeKind.Local).ToUniversalTime()
                    : SchedulerService.NextOccurrenceAfter(schedule.ScheduleType, schedule.NextRunTime, DateTime.UtcNow);
            }

            await _schedulerService.UpdateScheduleAsync(schedule);
            await LoadSchedulesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error toggling schedule: {ScheduleName}", schedule.Name);
            schedule.IsEnabled = !schedule.IsEnabled;
            RunResult = $"Could not switch {schedule.Name}: {ex.Message}";
        }
    }

    /// <summary>Runs the schedule now. A channel's check shows in Queue → Operations with its own Download All.</summary>
    [RelayCommand]
    private async Task ExecuteNowAsync(ScheduledDownload? schedule)
    {
        if (schedule == null || IsRunning)
            return;

        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick,
            new { Action = "RunScheduleNow", ScheduleId = schedule.Id, ScheduleName = schedule.Name });
        IsRunning = true;
        RunResult = $"{schedule.Name}: running…";
        try
        {
            var result = await Task.Run(() => _schedulerService.ExecuteScheduleAsync(schedule.Id, runNow: true));
            RunResult = $"{schedule.Name}: {result ?? "it no longer exists"}";
            _logger.LogInformation("Schedule run by the user: {ScheduleName}: {Result}", schedule.Name, result ?? "not run");
            await LoadSchedulesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing schedule: {ScheduleName}", schedule.Name);
            RunResult = $"{schedule.Name} failed: {ex.Message}";
        }
        finally
        {
            IsRunning = false;
        }
    }

    [RelayCommand]
    private void CloseRunResult() => RunResult = string.Empty;
}
