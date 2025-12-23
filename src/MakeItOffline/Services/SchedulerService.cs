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

    public SchedulerService(
        IScheduledDownloadRepository repository,
        IDownloadQueueManager queueManager)
    {
        _repository = repository;
        _queueManager = queueManager;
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

    /// <summary>
    /// Execute a specific scheduled download
    /// </summary>
    public async Task ExecuteScheduleAsync(int scheduleId)
    {
        var stopwatch = Stopwatch.StartNew();
        _logger.LogDebug("ExecuteScheduleAsync started: ScheduleId={ScheduleId}", scheduleId);

        var schedule = await _repository.GetByIdAsync(scheduleId);
        if (schedule == null)
        {
            _logger.LogWarning("Schedule not found: ScheduleId={ScheduleId}", scheduleId);
            return;
        }

        if (!schedule.IsEnabled)
        {
            _logger.LogDebug("Schedule is disabled, skipping: {ScheduleName} (ID: {ScheduleId})",
                schedule.Name, scheduleId);
            return;
        }

        try
        {
            _logger.LogInformation("Executing schedule: {ScheduleName} (ID: {ScheduleId}, Type: {ScheduleType})",
                schedule.Name, scheduleId, schedule.ScheduleType);

            // Determine URL to queue
            string? urlToQueue = null;

            if (!string.IsNullOrWhiteSpace(schedule.Url))
            {
                urlToQueue = schedule.Url;
            }
            else if (schedule.ChannelId.HasValue && schedule.Channel != null)
            {
                urlToQueue = schedule.Channel.Url;
                _logger.LogDebug("Using channel URL: {ChannelUrl} from Channel ID: {ChannelId}",
                    urlToQueue, schedule.ChannelId.Value);
            }

            if (string.IsNullOrWhiteSpace(urlToQueue))
            {
                _logger.LogWarning("Schedule has no valid URL or Channel: {ScheduleName} (ID: {ScheduleId})",
                    schedule.Name, scheduleId);
                return;
            }

            // Queue the download
            await _queueManager.AddToQueueAsync(urlToQueue, Models.DownloadPriority.Normal);
            _logger.LogInformation("Queued download for schedule: {ScheduleName}, URL: {Url}",
                schedule.Name, urlToQueue);

            // Update last run time
            schedule.LastRunTime = DateTime.UtcNow;

            // Calculate next run time based on schedule type
            if (schedule.ScheduleType == ScheduleType.Once)
            {
                // Disable one-time schedules after execution
                schedule.IsEnabled = false;
                _logger.LogInformation("Disabled one-time schedule after execution: {ScheduleName}", schedule.Name);
            }
            else if (schedule.ScheduleType == ScheduleType.Custom && !string.IsNullOrWhiteSpace(schedule.CronExpression))
            {
                // Calculate next run from cron expression
                schedule.NextRunTime = ParseCronExpression(schedule.CronExpression, DateTime.UtcNow);
                _logger.LogDebug("Next run calculated from cron: {NextRunTime}", schedule.NextRunTime);
            }
            else
            {
                // Calculate next run for recurring schedules based on the current schedule time
                // This ensures proper interval calculation (e.g., daily at 2:30 PM stays at 2:30 PM)
                schedule.NextRunTime = CalculateNextRunTime(schedule.ScheduleType, schedule.NextRunTime);
                _logger.LogDebug("Next run calculated: {NextRunTime} (Type: {ScheduleType})",
                    schedule.NextRunTime, schedule.ScheduleType);
            }

            // Save changes
            await _repository.UpdateAsync(schedule);

            stopwatch.Stop();
            _logger.LogPerformance("ExecuteSchedule", stopwatch.Elapsed, new
            {
                ScheduleId = scheduleId,
                ScheduleName = schedule.Name,
                ScheduleType = schedule.ScheduleType,
                Url = urlToQueue,
                NextRunTime = schedule.NextRunTime
            });

            _logger.LogInformation("Schedule executed successfully: {ScheduleName}, Next run: {NextRunTime}",
                schedule.Name, schedule.NextRunTime);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Failed to execute schedule: {ScheduleName} (ID: {ScheduleId})",
                schedule.Name, scheduleId);
            throw;
        }
    }

    #endregion

    #region Schedule Calculation

    /// <summary>
    /// Calculate the next run time based on schedule type
    /// </summary>
    public static DateTime CalculateNextRunTime(ScheduleType scheduleType, DateTime baseTime)
    {
        return scheduleType switch
        {
            ScheduleType.Once => baseTime, // No recurrence
            ScheduleType.Daily => baseTime.AddDays(1),
            ScheduleType.Weekly => baseTime.AddDays(7),
            ScheduleType.Monthly => CalculateNextMonthlyRunTime(baseTime),
            ScheduleType.Custom => baseTime.AddDays(1), // Fallback to daily
            _ => baseTime.AddDays(1)
        };
    }

    /// <summary>
    /// Calculate next monthly run time, handling month-end edge cases
    /// </summary>
    private static DateTime CalculateNextMonthlyRunTime(DateTime baseTime)
    {
        var nextMonth = baseTime.AddMonths(1);
        var daysInNextMonth = DateTime.DaysInMonth(nextMonth.Year, nextMonth.Month);

        // If original day doesn't exist in next month (e.g., Jan 31 -> Feb 28)
        // use the last day of next month
        var day = Math.Min(baseTime.Day, daysInNextMonth);

        return new DateTime(
            nextMonth.Year,
            nextMonth.Month,
            day,
            baseTime.Hour,
            baseTime.Minute,
            baseTime.Second,
            baseTime.Kind);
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
