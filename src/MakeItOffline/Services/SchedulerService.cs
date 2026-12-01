using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Background service for managing scheduled downloads
/// </summary>
public class SchedulerService : IDisposable
{
    private readonly IScheduledDownloadRepository _repository;
    private readonly IDownloadQueueManager _queueManager;
    private readonly IChannelCheckRunner _checkRunner;
    private readonly FoundVideoQueuer _foundVideoQueuer;
    private readonly Func<bool> _isUpdatingYtDlp;
    private readonly Func<DateTime> _utcNow;
    private readonly ILoggerService _logger;
    private Timer? _timer;
    private bool _isProcessing;
    private bool _disposed;
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    /// <summary>
    /// Interval for checking schedules (in seconds)
    /// Default: 60 seconds (1 minute)
    /// </summary>
    public int CheckIntervalSeconds { get; set; } = 60;

    /// <param name="isUpdatingYtDlp">Whether yt-dlp is being replaced right now; schedules wait until it is done.</param>
    /// <param name="utcNow">The current time; the clock by default.</param>
    /// <param name="onUi">Changes what the screen shows; on the UI thread by default.</param>
    public SchedulerService(
        IScheduledDownloadRepository repository,
        IDownloadQueueManager queueManager,
        IChannelCheckRunner checkRunner,
        Func<bool>? isUpdatingYtDlp = null,
        Func<DateTime>? utcNow = null,
        Func<Action, Task>? onUi = null)
    {
        _repository = repository;
        _queueManager = queueManager;
        _checkRunner = checkRunner;
        _foundVideoQueuer = new FoundVideoQueuer(queueManager, onUi);
        _isUpdatingYtDlp = isUpdatingYtDlp ?? (() => YtDlpUpdateGate.IsUpdating);
        _utcNow = utcNow ?? (() => DateTime.UtcNow);
        _logger = LoggerService.ForContext<SchedulerService>();

        _logger.LogInformation("SchedulerService initialized with {Interval}s check interval", CheckIntervalSeconds);
    }

    #region Service Lifecycle

    /// <summary>
    /// Start the scheduler background service
    /// </summary>
    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("SchedulerService starting...");

        // Start timer to check schedules periodically
        _timer = new Timer(
            async _ => await ProcessSchedulesAsync(),
            null,
            TimeSpan.Zero, // Start immediately
            TimeSpan.FromSeconds(CheckIntervalSeconds));

        _logger.LogInformation("SchedulerService started successfully");
        return Task.CompletedTask;
    }

    /// <summary>
    /// Stop the scheduler background service
    /// </summary>
    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("SchedulerService stopping...");

        _timer?.Change(Timeout.Infinite, 0);

        // Wait for any in-progress processing to complete
        await _semaphore.WaitAsync(cancellationToken);
        try
        {
            _logger.LogInformation("SchedulerService stopped successfully");
        }
        finally
        {
            _semaphore.Release();
        }
    }

    #endregion

    #region Schedule Processing

    /// <summary>
    /// Process all due schedules (called by background timer)
    /// </summary>
    public async Task ProcessSchedulesAsync()
    {
        // Prevent processing if disposed
        if (_disposed)
        {
            return;
        }

        // Prevent concurrent processing
        if (_isProcessing)
        {
            _logger.LogDebug("Schedule processing already in progress, skipping this cycle");
            return;
        }

        await _semaphore.WaitAsync();
        try
        {
            _isProcessing = true;
            var stopwatch = Stopwatch.StartNew();

            var dueSchedules = await GetDueSchedulesAsync();
            var scheduleCount = dueSchedules.Count();

            if (scheduleCount == 0)
            {
                _logger.LogDebug("No due schedules found");
                return;
            }

            _logger.LogInformation("Processing {Count} due schedule(s)", scheduleCount);

            foreach (var schedule in dueSchedules)
            {
                try
                {
                    await ExecuteScheduleAsync(schedule.Id);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to execute schedule: {ScheduleName} (ID: {ScheduleId})",
                        schedule.Name, schedule.Id);
                }
            }

            stopwatch.Stop();
            _logger.LogPerformance("ProcessSchedules", stopwatch.Elapsed, new
            {
                SchedulesProcessed = scheduleCount,
                Duration = stopwatch.ElapsedMilliseconds
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during schedule processing");
        }
        finally
        {
            _isProcessing = false;
            if (!_disposed)
            {
                try
                {
                    _semaphore.Release();
                }
                catch (ObjectDisposedException)
                {
                    // Semaphore was disposed during processing - ignore
                }
            }
        }
    }

    /// <summary>
    /// Get all schedules that are due to run now
    /// </summary>
    public async Task<IEnumerable<ScheduledDownload>> GetDueSchedulesAsync()
    {
        try
        {
            return await _repository.GetDueSchedulesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve due schedules");
            return Array.Empty<ScheduledDownload>();
        }
    }

    /// <summary>What a schedule run says when its channel was removed. The schedule is switched off.</summary>
    public const string ChannelGone = "Channel no longer exists";

    /// <summary>What a schedule run says when yt-dlp was being updated. It runs in the next cycle.</summary>
    public const string WaitingForUpdate = "Waiting: yt-dlp is being updated";

    /// <summary>
    /// Run a schedule: a channel schedule checks the channel as its own operation and queues what it finds on the
    /// channel's route; a URL schedule queues the URL. Then the next run is set to its next time in the future, so a
    /// schedule missed while the app was closed runs once.
    /// </summary>
    /// <param name="runNow">The user asked for it: it runs even when switched off, and its next run stays as it is.</param>
    /// <returns>What happened, as saved in the schedule's last result; null when it did not run.</returns>
    public async Task<string?> ExecuteScheduleAsync(int scheduleId, bool runNow = false)
    {
        var stopwatch = Stopwatch.StartNew();
        _logger.LogDebug("ExecuteScheduleAsync started: ScheduleId={ScheduleId}, RunNow={RunNow}", scheduleId, runNow);

        var schedule = await _repository.GetByIdAsync(scheduleId);
        if (schedule == null)
        {
            _logger.LogWarning("Schedule not found: ScheduleId={ScheduleId}", scheduleId);
            return null;
        }

        if (!schedule.IsEnabled && !runNow)
        {
            _logger.LogDebug("Schedule is disabled, skipping: {ScheduleName} (ID: {ScheduleId})",
                schedule.Name, scheduleId);
            return null;
        }

        if (_isUpdatingYtDlp())
        {
            // Nothing is saved: the next cycle runs it once the update is done
            _logger.LogInformation("Schedule {ScheduleName} (ID: {ScheduleId}) waits: yt-dlp is being updated, it runs in the next cycle",
                schedule.Name, scheduleId);
            return WaitingForUpdate;
        }

        try
        {
            _logger.LogInformation("Schedule started: {ScheduleName} (ID: {ScheduleId}, Type: {ScheduleType}, RunNow: {RunNow})",
                schedule.Name, scheduleId, schedule.ScheduleType, runNow);

            string result;
            if (!string.IsNullOrWhiteSpace(schedule.Url))
            {
                await _queueManager.AddToQueueAsync(schedule.Url, Models.DownloadPriority.Normal);
                result = $"Queued {schedule.Url}";
                _logger.LogInformation("Queued download for schedule: {ScheduleName}, URL: {Url}", schedule.Name, schedule.Url);
            }
            else if (schedule.ChannelId is int channelId && schedule.Channel != null)
            {
                result = await CheckChannelAndQueueAsync(schedule, channelId);
            }
            else
            {
                // Removing a channel clears the schedule's channel; checking nothing every minute helps no one
                schedule.IsEnabled = false;
                schedule.LastResult = ChannelGone;
                await _repository.UpdateAsync(schedule);
                _logger.LogWarning("Schedule {ScheduleName} (ID: {ScheduleId}) switched off: {Result}", schedule.Name, scheduleId, ChannelGone);
                return ChannelGone;
            }

            var now = _utcNow();
            schedule.LastRunTime = now;
            schedule.LastResult = result;
            if (!runNow)
            {
                SetNextRun(schedule, now);
            }

            await _repository.UpdateAsync(schedule);

            stopwatch.Stop();
            _logger.LogPerformance("ExecuteSchedule", stopwatch.Elapsed, new
            {
                ScheduleId = scheduleId,
                ScheduleName = schedule.Name,
                ScheduleType = schedule.ScheduleType,
                Result = result,
                NextRunTime = schedule.NextRunTime
            });

            _logger.LogInformation("Schedule finished: {ScheduleName}: {Result}. Next run: {NextRunTime} (enabled: {IsEnabled})",
                schedule.Name, result, schedule.NextRunTime, schedule.IsEnabled);
            return result;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Failed to execute schedule: {ScheduleName} (ID: {ScheduleId})",
                schedule.Name, scheduleId);
            throw;
        }
    }

    /// <summary>
    /// Checks the channel as its own operation, then queues the videos it found on the channel's route, as the
    /// operation's Download All button does.
    /// </summary>
    private async Task<string> CheckChannelAndQueueAsync(ScheduledDownload schedule, int channelId)
    {
        _logger.LogInformation("Schedule {ScheduleName} checks channel {ChannelName} (ID: {ChannelId})",
            schedule.Name, schedule.Channel?.Name ?? "", channelId);
        var run = await _checkRunner.CheckChannelAsync(channelId, CheckTrigger.Schedule);
        if (!run.Result.Success)
        {
            return $"Check failed: {run.Result.ErrorMessage}";
        }

        var found = run.Result.NewVideos.Count;
        if (found == 0)
        {
            return "No new videos";
        }

        var queued = await _foundVideoQueuer.QueueAsync(run.Operation);
        _logger.LogInformation("Schedule {ScheduleName} queued {Queued} of {Found} video(s) of channel {ChannelId}",
            schedule.Name, queued, found, channelId);
        return $"Queued {queued} of {found} videos";
    }

    private void SetNextRun(ScheduledDownload schedule, DateTime now)
    {
        if (schedule.ScheduleType == ScheduleType.Once)
        {
            // Disable one-time schedules after execution
            schedule.IsEnabled = false;
            _logger.LogInformation("Disabled one-time schedule after execution: {ScheduleName}", schedule.Name);
            return;
        }

        if (schedule.ScheduleType == ScheduleType.Custom && !string.IsNullOrWhiteSpace(schedule.CronExpression))
        {
            // Cron times are the user's local times
            var nextLocal = ParseCronExpression(schedule.CronExpression, now.ToLocalTime());
            schedule.NextRunTime = DateTime.SpecifyKind(nextLocal, DateTimeKind.Local).ToUniversalTime();
        }
        else
        {
            schedule.NextRunTime = NextOccurrenceAfter(schedule.ScheduleType, schedule.NextRunTime, now);
        }

        _logger.LogDebug("Next run calculated: {NextRunTime} (Type: {ScheduleType})", schedule.NextRunTime, schedule.ScheduleType);
    }

    #endregion

    #region Schedule Calculation

    /// <summary>
    /// The first time after <paramref name="now"/> that a repeating schedule last due at <paramref name="anchor"/>
    /// runs again, in UTC. However many runs were missed, the answer is in the future, so they are made up once.
    /// The time of day stays the same in local time, also across a daylight saving change; a monthly schedule keeps
    /// its day, or the month's last day when the month is shorter.
    /// </summary>
    public static DateTime NextOccurrenceAfter(ScheduleType type, DateTime anchor, DateTime now, TimeZoneInfo? zone = null)
    {
        zone ??= TimeZoneInfo.Local;
        var anchorLocal = TimeZoneInfo.ConvertTimeFromUtc(AsUtc(anchor), zone);
        var nowUtc = AsUtc(now);

        Func<int, DateTime> step = type switch
        {
            ScheduleType.Weekly => n => anchorLocal.AddDays(7.0 * n),
            ScheduleType.Monthly => n => anchorLocal.AddMonths(n),
            _ => n => anchorLocal.AddDays(n)
        };

        // Start near now, so a schedule missed for years does not count every day
        var period = type switch { ScheduleType.Weekly => 7.0, ScheduleType.Monthly => 31.0, _ => 1.0 };
        var n = Math.Max(1, (int)((nowUtc - AsUtc(anchor)).TotalDays / period) - 1);
        while (true)
        {
            var utc = ToUtc(step(n), zone);
            if (utc > nowUtc)
            {
                return utc;
            }

            n++;
        }
    }

    private static DateTime AsUtc(DateTime time) => time.Kind switch
    {
        DateTimeKind.Local => time.ToUniversalTime(),
        _ => DateTime.SpecifyKind(time, DateTimeKind.Utc)
    };

    private static DateTime ToUtc(DateTime local, TimeZoneInfo zone)
    {
        local = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        // A time the clocks skip in spring happens an hour later that day
        while (zone.IsInvalidTime(local))
        {
            local = local.AddMinutes(30);
        }

        return TimeZoneInfo.ConvertTimeToUtc(local, zone);
    }

    /// <summary>
    /// Parse cron expression and calculate next run time
    /// Format: "minute hour day month dayOfWeek"
    /// Example: "0 2 * * *" = Every day at 2:00 AM
    /// </summary>
    public static DateTime ParseCronExpression(string cronExpression, DateTime baseTime)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(cronExpression))
                return baseTime.AddDays(1);

            var parts = cronExpression.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 5)
            {
                // Invalid cron format, fallback to daily
                return baseTime.AddDays(1);
            }

            var minute = parts[0];
            var hour = parts[1];
            var day = parts[2];
            var month = parts[3];
            var dayOfWeek = parts[4];

            // Simple cron parser - handles basic cases
            var nextRun = baseTime;

            // Parse hour and minute
            if (int.TryParse(hour, out var hourValue) && hourValue >= 0 && hourValue <= 23)
            {
                var minuteValue = 0;
                if (int.TryParse(minute, out var parsedMinute) && parsedMinute >= 0 && parsedMinute <= 59)
                {
                    minuteValue = parsedMinute;
                }

                nextRun = new DateTime(
                    nextRun.Year,
                    nextRun.Month,
                    nextRun.Day,
                    hourValue,
                    minuteValue,
                    0,
                    nextRun.Kind);

                // If the calculated time is in the past, move to next occurrence
                if (nextRun <= baseTime)
                {
                    if (day == "*" && month == "*" && (dayOfWeek == "*" || dayOfWeek == "1-5"))
                    {
                        // Daily or weekday schedule
                        if (dayOfWeek == "1-5")
                        {
                            // Weekdays only (Mon-Fri)
                            nextRun = nextRun.AddDays(1);
                            while (nextRun.DayOfWeek == DayOfWeek.Saturday || nextRun.DayOfWeek == DayOfWeek.Sunday)
                            {
                                nextRun = nextRun.AddDays(1);
                            }
                        }
                        else
                        {
                            // Every day
                            nextRun = nextRun.AddDays(1);
                        }
                    }
                    else
                    {
                        // Default to next day
                        nextRun = nextRun.AddDays(1);
                    }
                }
            }
            else if (hour == "*")
            {
                // Every hour
                var minuteValue = 0;
                if (int.TryParse(minute, out var parsedMinute))
                {
                    minuteValue = parsedMinute;
                }

                nextRun = new DateTime(
                    nextRun.Year,
                    nextRun.Month,
                    nextRun.Day,
                    nextRun.Hour,
                    minuteValue,
                    0,
                    nextRun.Kind);

                // Move to next hour if current time passed
                if (nextRun <= baseTime)
                {
                    nextRun = nextRun.AddHours(1);
                }
            }
            else
            {
                // Fallback to daily
                nextRun = baseTime.AddDays(1);
            }

            return nextRun;
        }
        catch (Exception)
        {
            // Parse error, fallback to daily schedule
            return baseTime.AddDays(1);
        }
    }

    #endregion

    #region CRUD Operations

    /// <summary>
    /// Create a new scheduled download
    /// </summary>
    public async Task<ScheduledDownload> CreateScheduleAsync(ScheduledDownload schedule)
    {
        _logger.LogInformation("Creating new schedule: {ScheduleName}, Type: {ScheduleType}",
            schedule.Name, schedule.ScheduleType);

        if (!schedule.IsValid())
        {
            throw new ArgumentException("Invalid schedule configuration", nameof(schedule));
        }

        var result = await _repository.AddAsync(schedule);

        _logger.LogInformation("Schedule created: {ScheduleName} (ID: {ScheduleId}), Next run: {NextRunTime}",
            result.Name, result.Id, result.NextRunTime);

        return result;
    }

    /// <summary>
    /// Update an existing scheduled download
    /// </summary>
    public async Task<ScheduledDownload> UpdateScheduleAsync(ScheduledDownload schedule)
    {
        _logger.LogInformation("Updating schedule: {ScheduleName} (ID: {ScheduleId})",
            schedule.Name, schedule.Id);

        var result = await _repository.UpdateAsync(schedule);

        _logger.LogInformation("Schedule updated: {ScheduleName} (ID: {ScheduleId})",
            result.Name, result.Id);

        return result;
    }

    /// <summary>
    /// Delete a scheduled download
    /// </summary>
    public async Task DeleteScheduleAsync(int scheduleId)
    {
        _logger.LogInformation("Deleting schedule: ScheduleId={ScheduleId}", scheduleId);

        await _repository.DeleteAsync(scheduleId);

        _logger.LogInformation("Schedule deleted: ScheduleId={ScheduleId}", scheduleId);
    }

    /// <summary>
    /// Get schedule statistics
    /// </summary>
    public async Task<ScheduleStatistics> GetStatisticsAsync()
    {
        var total = await _repository.GetTotalCountAsync();
        var enabled = await _repository.GetEnabledCountAsync();

        return new ScheduleStatistics
        {
            TotalSchedules = total,
            EnabledSchedules = enabled,
            DisabledSchedules = total - enabled
        };
    }

    #endregion

    #region IDisposable

    public void Dispose()
    {
        _disposed = true;
        _timer?.Dispose();
        _semaphore?.Dispose();
    }

    #endregion
}

/// <summary>
/// Statistics for scheduled downloads
/// </summary>
public class ScheduleStatistics
{
    public int TotalSchedules { get; set; }
    public int EnabledSchedules { get; set; }
    public int DisabledSchedules { get; set; }
}
