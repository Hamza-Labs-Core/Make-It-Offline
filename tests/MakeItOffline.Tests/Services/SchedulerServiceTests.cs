using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Tests.Fixtures;
using Moq;
using Xunit;

using DownloadPriority = MakeItOffline.Avalonia.Models.DownloadPriority;

namespace MakeItOffline.Tests.Services;

/// <summary>
/// Unit tests for SchedulerService - Scheduled Downloads feature
/// </summary>
public class SchedulerServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly MakeItOfflineDbContext _context;
    private readonly TestDbContextFactory _contextFactory;
    private readonly ScheduledDownloadRepository _scheduledDownloadRepository;
    private readonly Mock<IDownloadQueueManager> _mockQueueManager;
    private readonly SchedulerService _service;

    public SchedulerServiceTests()
    {
        // Create in-memory database
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new MakeItOfflineDbContext(options);
        _context.Database.EnsureCreated();

        _contextFactory = new TestDbContextFactory(options);
        _scheduledDownloadRepository = new ScheduledDownloadRepository(_contextFactory);
        _mockQueueManager = new Mock<IDownloadQueueManager>();

        _service = new SchedulerService(_scheduledDownloadRepository, _mockQueueManager.Object);
    }

    public void Dispose()
    {
        _service?.Dispose();
        _context?.Dispose();
        _connection?.Dispose();
    }

    #region Schedule Calculation Tests

    [Fact]
    public void CalculateNextRunTime_DailySchedule_ShouldReturnNextDay()
    {
        // Arrange
        var baseTime = new DateTime(2025, 1, 15, 14, 30, 0, DateTimeKind.Utc);
        var scheduleType = ScheduleType.Daily;

        // Act
        var result = SchedulerService.CalculateNextRunTime(scheduleType, baseTime);

        // Assert
        result.Should().Be(new DateTime(2025, 1, 16, 14, 30, 0, DateTimeKind.Utc));
        result.Day.Should().Be(16);
        result.Hour.Should().Be(14);
        result.Minute.Should().Be(30);
    }

    [Fact]
    public void CalculateNextRunTime_WeeklySchedule_ShouldReturnNextWeek()
    {
        // Arrange - Wednesday, January 15, 2025
        var baseTime = new DateTime(2025, 1, 15, 14, 30, 0, DateTimeKind.Utc);
        var scheduleType = ScheduleType.Weekly;

        // Act
        var result = SchedulerService.CalculateNextRunTime(scheduleType, baseTime);

        // Assert - Should be next Wednesday
        result.Should().Be(new DateTime(2025, 1, 22, 14, 30, 0, DateTimeKind.Utc));
        result.DayOfWeek.Should().Be(baseTime.DayOfWeek);
        result.Hour.Should().Be(14);
        result.Minute.Should().Be(30);
    }

    [Fact]
    public void CalculateNextRunTime_MonthlySchedule_ShouldReturnNextMonth()
    {
        // Arrange
        var baseTime = new DateTime(2025, 1, 15, 14, 30, 0, DateTimeKind.Utc);
        var scheduleType = ScheduleType.Monthly;

        // Act
        var result = SchedulerService.CalculateNextRunTime(scheduleType, baseTime);

        // Assert
        result.Should().Be(new DateTime(2025, 2, 15, 14, 30, 0, DateTimeKind.Utc));
        result.Day.Should().Be(15);
        result.Hour.Should().Be(14);
        result.Minute.Should().Be(30);
    }

    [Fact]
    public void CalculateNextRunTime_MonthlySchedule_EndOfMonth_ShouldHandleCorrectly()
    {
        // Arrange - January 31st
        var baseTime = new DateTime(2025, 1, 31, 14, 30, 0, DateTimeKind.Utc);
        var scheduleType = ScheduleType.Monthly;

        // Act
        var result = SchedulerService.CalculateNextRunTime(scheduleType, baseTime);

        // Assert - February only has 28 days in 2025, should use last day of month
        result.Should().Be(new DateTime(2025, 2, 28, 14, 30, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void CalculateNextRunTime_MonthlySchedule_LeapYear_ShouldHandleCorrectly()
    {
        // Arrange - January 29, 2024 (leap year)
        var baseTime = new DateTime(2024, 1, 29, 14, 30, 0, DateTimeKind.Utc);
        var scheduleType = ScheduleType.Monthly;

        // Act
        var result = SchedulerService.CalculateNextRunTime(scheduleType, baseTime);

        // Assert - February has 29 days in 2024
        result.Should().Be(new DateTime(2024, 2, 29, 14, 30, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void CalculateNextRunTime_OnceSchedule_ShouldReturnSameTime()
    {
        // Arrange
        var baseTime = new DateTime(2025, 1, 15, 14, 30, 0, DateTimeKind.Utc);
        var scheduleType = ScheduleType.Once;

        // Act
        var result = SchedulerService.CalculateNextRunTime(scheduleType, baseTime);

        // Assert - Should return same time (no recurrence)
        result.Should().Be(baseTime);
    }

    #endregion

    #region Cron Expression Tests

    [Fact]
    public void ParseCronExpression_DailyAt2AM_ShouldCalculateCorrectly()
    {
        // Arrange
        var cronExpression = "0 2 * * *"; // Every day at 2:00 AM
        var baseTime = new DateTime(2025, 1, 15, 14, 30, 0, DateTimeKind.Utc);

        // Act
        var result = SchedulerService.ParseCronExpression(cronExpression, baseTime);

        // Assert - Should be next day at 2 AM (since current time is 2:30 PM)
        result.Should().Be(new DateTime(2025, 1, 16, 2, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void ParseCronExpression_EveryHour_ShouldCalculateCorrectly()
    {
        // Arrange
        var cronExpression = "0 * * * *"; // Every hour at minute 0
        var baseTime = new DateTime(2025, 1, 15, 14, 30, 0, DateTimeKind.Utc);

        // Act
        var result = SchedulerService.ParseCronExpression(cronExpression, baseTime);

        // Assert - Should be next hour at minute 0
        result.Should().Be(new DateTime(2025, 1, 15, 15, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void ParseCronExpression_WeekdaysAt9AM_ShouldCalculateCorrectly()
    {
        // Arrange
        var cronExpression = "0 9 * * 1-5"; // Weekdays at 9 AM (Mon-Fri)
        var baseTime = new DateTime(2025, 1, 15, 14, 30, 0, DateTimeKind.Utc); // Wednesday 2:30 PM

        // Act
        var result = SchedulerService.ParseCronExpression(cronExpression, baseTime);

        // Assert - Should be next weekday (Thursday) at 9 AM
        result.Should().Be(new DateTime(2025, 1, 16, 9, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void ParseCronExpression_InvalidExpression_ShouldReturnNextDay()
    {
        // Arrange
        var cronExpression = "invalid cron";
        var baseTime = new DateTime(2025, 1, 15, 14, 30, 0, DateTimeKind.Utc);

        // Act
        var result = SchedulerService.ParseCronExpression(cronExpression, baseTime);

        // Assert - Fallback to daily schedule
        result.Should().Be(new DateTime(2025, 1, 16, 14, 30, 0, DateTimeKind.Utc));
    }

    #endregion

    #region Due Schedule Detection Tests

    [Fact]
    public async Task GetDueSchedulesAsync_NoDueSchedules_ShouldReturnEmpty()
    {
        // Arrange - Create schedule in the future
        var schedule = new ScheduledDownload
        {
            Name = "Future Schedule",
            Url = "https://youtube.com/watch?v=test",
            ScheduleType = ScheduleType.Daily,
            NextRunTime = DateTime.UtcNow.AddHours(2),
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow
        };
        await _scheduledDownloadRepository.AddAsync(schedule);

        // Act
        var result = await _service.GetDueSchedulesAsync();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetDueSchedulesAsync_OneDueSchedule_ShouldReturnIt()
    {
        // Arrange - Create schedule that is due
        var schedule = new ScheduledDownload
        {
            Name = "Due Schedule",
            Url = "https://youtube.com/watch?v=test",
            ScheduleType = ScheduleType.Daily,
            NextRunTime = DateTime.UtcNow.AddMinutes(-5), // 5 minutes ago
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow
        };
        await _scheduledDownloadRepository.AddAsync(schedule);

        // Act
        var result = await _service.GetDueSchedulesAsync();

        // Assert
        result.Should().HaveCount(1);
        result.First().Name.Should().Be("Due Schedule");
    }

    [Fact]
    public async Task GetDueSchedulesAsync_DisabledSchedule_ShouldNotReturn()
    {
        // Arrange - Create disabled schedule
        var schedule = new ScheduledDownload
        {
            Name = "Disabled Schedule",
            Url = "https://youtube.com/watch?v=test",
            ScheduleType = ScheduleType.Daily,
            NextRunTime = DateTime.UtcNow.AddMinutes(-5),
            IsEnabled = false,
            CreatedAt = DateTime.UtcNow
        };
        await _scheduledDownloadRepository.AddAsync(schedule);

        // Act
        var result = await _service.GetDueSchedulesAsync();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetDueSchedulesAsync_MultipleDueSchedules_ShouldReturnAll()
    {
        // Arrange
        var schedule1 = new ScheduledDownload
        {
            Name = "Schedule 1",
            Url = "https://youtube.com/watch?v=test1",
            ScheduleType = ScheduleType.Daily,
            NextRunTime = DateTime.UtcNow.AddMinutes(-10),
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow
        };

        var schedule2 = new ScheduledDownload
        {
            Name = "Schedule 2",
            Url = "https://youtube.com/watch?v=test2",
            ScheduleType = ScheduleType.Weekly,
            NextRunTime = DateTime.UtcNow.AddMinutes(-5),
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow
        };

        await _scheduledDownloadRepository.AddAsync(schedule1);
        await _scheduledDownloadRepository.AddAsync(schedule2);

        // Act
        var result = await _service.GetDueSchedulesAsync();

        // Assert
        result.Should().HaveCount(2);
    }

    #endregion

    #region Schedule Execution Tests

    [Fact]
    public async Task ExecuteScheduleAsync_ValidSchedule_ShouldQueueDownload()
    {
        // Arrange
        var schedule = new ScheduledDownload
        {
            Name = "Test Schedule",
            Url = "https://youtube.com/watch?v=test",
            ScheduleType = ScheduleType.Daily,
            NextRunTime = DateTime.UtcNow,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow
        };
        schedule = await _scheduledDownloadRepository.AddAsync(schedule);

        // Act
        await _service.ExecuteScheduleAsync(schedule.Id);

        // Assert - Verify download was queued
        _mockQueueManager.Verify(
            m => m.AddToQueueAsync(schedule.Url, It.IsAny<DownloadPriority>()),
            Times.Once);
    }

    [Fact]
    public async Task ExecuteScheduleAsync_DailySchedule_ShouldUpdateNextRunTime()
    {
        // Arrange
        var initialTime = new DateTime(2025, 1, 15, 14, 30, 0, DateTimeKind.Utc);
        var schedule = new ScheduledDownload
        {
            Name = "Daily Schedule",
            Url = "https://youtube.com/watch?v=test",
            ScheduleType = ScheduleType.Daily,
            NextRunTime = initialTime,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow
        };
        schedule = await _scheduledDownloadRepository.AddAsync(schedule);

        // Act
        await _service.ExecuteScheduleAsync(schedule.Id);

        // Assert - Next run time should be updated to next day
        var updated = await _scheduledDownloadRepository.GetByIdAsync(schedule.Id);
        updated.Should().NotBeNull();
        updated!.LastRunTime.Should().NotBeNull();
        updated.NextRunTime.Should().BeAfter(initialTime);
        updated.NextRunTime.Day.Should().Be(initialTime.Day + 1);
    }

    [Fact]
    public async Task ExecuteScheduleAsync_OnceSchedule_ShouldDisableAfterExecution()
    {
        // Arrange
        var schedule = new ScheduledDownload
        {
            Name = "One-time Schedule",
            Url = "https://youtube.com/watch?v=test",
            ScheduleType = ScheduleType.Once,
            NextRunTime = DateTime.UtcNow,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow
        };
        schedule = await _scheduledDownloadRepository.AddAsync(schedule);

        // Act
        await _service.ExecuteScheduleAsync(schedule.Id);

        // Assert - Schedule should be disabled
        var updated = await _scheduledDownloadRepository.GetByIdAsync(schedule.Id);
        updated.Should().NotBeNull();
        updated!.IsEnabled.Should().BeFalse();
    }

    [Fact]
    public async Task ExecuteScheduleAsync_ChannelSchedule_ShouldQueueChannelUrl()
    {
        // Arrange - Create channel
        var channel = new Channel
        {
            Name = "Test Channel",
            Url = "https://youtube.com/@testchannel",
            CreatedAt = DateTime.UtcNow
        };
        _context.Channels.Add(channel);
        await _context.SaveChangesAsync();

        var schedule = new ScheduledDownload
        {
            Name = "Channel Schedule",
            ChannelId = channel.Id,
            ScheduleType = ScheduleType.Daily,
            NextRunTime = DateTime.UtcNow,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow
        };
        schedule = await _scheduledDownloadRepository.AddAsync(schedule);

        // Act
        await _service.ExecuteScheduleAsync(schedule.Id);

        // Assert - Should queue channel URL
        _mockQueueManager.Verify(
            m => m.AddToQueueAsync(channel.Url, It.IsAny<DownloadPriority>()),
            Times.Once);
    }

    #endregion

    #region Background Scheduler Tests

    [Fact]
    public async Task ProcessSchedulesAsync_WithDueSchedule_ShouldExecute()
    {
        // Arrange
        var schedule = new ScheduledDownload
        {
            Name = "Auto Execute",
            Url = "https://youtube.com/watch?v=test",
            ScheduleType = ScheduleType.Daily,
            NextRunTime = DateTime.UtcNow.AddMinutes(-1),
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow
        };
        await _scheduledDownloadRepository.AddAsync(schedule);

        // Act
        await _service.ProcessSchedulesAsync();

        // Assert
        _mockQueueManager.Verify(
            m => m.AddToQueueAsync(It.IsAny<string>(), It.IsAny<DownloadPriority>()),
            Times.Once);
    }

    [Fact]
    public async Task StartAsync_ShouldBeginProcessing()
    {
        // Act
        await _service.StartAsync(CancellationToken.None);

        // Wait for initial processing to complete (timer fires immediately)
        await Task.Delay(100);

        // Assert - Service should be running
        var stats = await _service.GetStatisticsAsync();
        stats.Should().NotBeNull();
    }

    [Fact]
    public async Task StopAsync_ShouldStopProcessing()
    {
        // Arrange
        await _service.StartAsync(CancellationToken.None);
        await Task.Delay(100); // Wait for initial processing

        // Act
        await _service.StopAsync(CancellationToken.None);

        // Assert - Service should be stopped (no error on stop)
        var stats = await _service.GetStatisticsAsync();
        stats.Should().NotBeNull();
    }

    #endregion

    #region CRUD Operation Tests

    [Fact]
    public async Task CreateScheduleAsync_ValidSchedule_ShouldCreateSuccessfully()
    {
        // Arrange
        var schedule = new ScheduledDownload
        {
            Name = "New Schedule",
            Url = "https://youtube.com/watch?v=test",
            ScheduleType = ScheduleType.Weekly,
            NextRunTime = DateTime.UtcNow.AddDays(1),
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow
        };

        // Act
        var result = await _service.CreateScheduleAsync(schedule);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().BeGreaterThan(0);
        result.Name.Should().Be("New Schedule");
    }

    [Fact]
    public async Task UpdateScheduleAsync_ExistingSchedule_ShouldUpdate()
    {
        // Arrange
        var schedule = new ScheduledDownload
        {
            Name = "Original Name",
            Url = "https://youtube.com/watch?v=test",
            ScheduleType = ScheduleType.Daily,
            NextRunTime = DateTime.UtcNow.AddDays(1),
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow
        };
        schedule = await _scheduledDownloadRepository.AddAsync(schedule);

        // Act
        schedule.Name = "Updated Name";
        var result = await _service.UpdateScheduleAsync(schedule);

        // Assert
        result.Name.Should().Be("Updated Name");
        result.UpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task DeleteScheduleAsync_ExistingSchedule_ShouldDelete()
    {
        // Arrange
        var schedule = new ScheduledDownload
        {
            Name = "To Delete",
            Url = "https://youtube.com/watch?v=test",
            ScheduleType = ScheduleType.Daily,
            NextRunTime = DateTime.UtcNow.AddDays(1),
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow
        };
        schedule = await _scheduledDownloadRepository.AddAsync(schedule);

        // Act
        await _service.DeleteScheduleAsync(schedule.Id);

        // Assert
        var deleted = await _scheduledDownloadRepository.GetByIdAsync(schedule.Id);
        deleted.Should().BeNull();
    }

    [Fact]
    public async Task GetStatisticsAsync_ShouldReturnCorrectCounts()
    {
        // Arrange - Create mix of enabled/disabled schedules
        await _scheduledDownloadRepository.AddAsync(new ScheduledDownload
        {
            Name = "Enabled 1",
            Url = "https://youtube.com/watch?v=1",
            ScheduleType = ScheduleType.Daily,
            NextRunTime = DateTime.UtcNow.AddDays(1),
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow
        });

        await _scheduledDownloadRepository.AddAsync(new ScheduledDownload
        {
            Name = "Enabled 2",
            Url = "https://youtube.com/watch?v=2",
            ScheduleType = ScheduleType.Weekly,
            NextRunTime = DateTime.UtcNow.AddDays(1),
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow
        });

        await _scheduledDownloadRepository.AddAsync(new ScheduledDownload
        {
            Name = "Disabled",
            Url = "https://youtube.com/watch?v=3",
            ScheduleType = ScheduleType.Monthly,
            NextRunTime = DateTime.UtcNow.AddDays(1),
            IsEnabled = false,
            CreatedAt = DateTime.UtcNow
        });

        // Act
        var stats = await _service.GetStatisticsAsync();

        // Assert
        stats.TotalSchedules.Should().Be(3);
        stats.EnabledSchedules.Should().Be(2);
        stats.DisabledSchedules.Should().Be(1);
    }

    #endregion
}
