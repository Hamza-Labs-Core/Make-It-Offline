using FluentAssertions;
using MakeItOffline.Avalonia.Models.Data;
using Microsoft.EntityFrameworkCore;

namespace MakeItOffline.Cli.Tests;

/// <summary>Subscriptions → Schedules: list, add, edit, switch, run now and delete schedules.</summary>
[Collection(AppCollection.Name)]
public sealed class ScheduleTests(AppFixture app) : IAsyncLifetime
{
    private static string InAWeek => DateTime.Today.AddDays(7).ToString("yyyy-MM-dd");

    public async Task InitializeAsync()
    {
        await app.RunAsync("home");
        await app.RunAsync("open", "subscriptions");
        await app.RunAsync("clear", "textbox:Search channels and playlists...");
        await app.RunAsync("click", "tab:Schedules");
        await app.RunAsync("vm", "run", "ScheduledDownload.CloseForm");
        await app.RunAsync("vm", "run", "ScheduledDownload.CancelDelete");
        await app.RunAsync("vm", "run", "ScheduledDownload.CloseRunResult");
    }

    public async Task DisposeAsync()
    {
        await app.RunAsync("click", "tab:Channels");
    }

    [Fact]
    public async Task SeededSchedule_ShouldBeListedWithItsChannelAndTimes()
    {
        await app.RunAsync("wait", $"row:{AppFixture.SeededSchedule}");
        var row = await app.RunAsync("text", $"row:{AppFixture.SeededSchedule}");
        row.Should().Contain("Seeded channel").And.Contain("Daily at").And.Contain("Next:").And.Contain("Never run");
    }

    [Fact]
    public async Task Add_ShouldListTheScheduleKeepItAndDeleteItAfterAsking()
    {
        await app.RunAsync("click", "+ Add schedule");
        await app.RunAsync("type", "Schedule name", "Weekly talks");
        await app.RunAsync("set", "combobox:Channel to check", "Seeded channel");
        await app.RunAsync("set", "combobox:Repeat", "Weekly");
        await app.RunAsync("set", "Date", InAWeek);
        await app.RunAsync("set", "Time", "03:00");
        await app.RunAsync("click", "button:Save schedule");
        await app.RunAsync("wait", "row:Weekly talks");

        await using (var context = app.OpenDatabase())
        {
            var saved = await context.ScheduledDownloads.Include(s => s.Channel).SingleAsync(s => s.Name == "Weekly talks");
            saved.Channel!.Name.Should().Be("Seeded channel");
            saved.ScheduleType.Should().Be(ScheduleType.Weekly);
            DateTime.SpecifyKind(saved.NextRunTime, DateTimeKind.Utc).ToLocalTime()
                .Should().Be(DateTime.Today.AddDays(7).AddHours(3), "the time is the user's local time");
        }

        // It is still there when the tab loads again
        await app.RunAsync("vm", "run", "ScheduledDownload.Load");
        await app.RunAsync("wait", "row:Weekly talks", "--value", "Weekly on");

        // Edit: the form opens with what was saved
        await app.RunAsync("click", "row:Weekly talks >> Edit schedule");
        (await app.RunAsync("text")).Should().Contain("Edit schedule");
        (await app.RunAsync("get", "Schedule name")).Should().Be("Weekly talks");
        (await app.RunAsync("get", "combobox:Repeat")).Should().Be("Weekly");
        await app.RunAsync("type", "Schedule name", "Weekly talks, renamed");
        await app.RunAsync("click", "button:Save schedule");
        await app.RunAsync("wait", "row:Weekly talks, renamed");

        // Switched off and on
        await app.RunAsync("click", "row:Weekly talks, renamed >> Schedule on");
        await app.RunAsync("wait", "row:Weekly talks, renamed", "--value", "Off");
        await app.RunAsync("click", "row:Weekly talks, renamed >> Schedule on");
        await app.RunAsync("wait", "row:Weekly talks, renamed", "--value", "Next:");

        // Deleting asks first
        await app.RunAsync("click", "row:Weekly talks, renamed >> Delete schedule");
        (await app.RunAsync("text")).Should().Contain("Delete this schedule?");
        await app.RunAsync("click", "button:Keep schedule");
        await app.RunAsync("wait", "button:Confirm delete", "--gone");
        await app.RunAsync("wait", "row:Weekly talks, renamed");

        await app.RunAsync("click", "row:Weekly talks, renamed >> Delete schedule");
        await app.RunAsync("click", "button:Confirm delete");
        await app.RunAsync("wait", "row:Weekly talks, renamed", "--gone");
        await using (var context = app.OpenDatabase())
            (await context.ScheduledDownloads.CountAsync(s => s.Name.StartsWith("Weekly talks"))).Should().Be(0);
    }

    [Fact]
    public async Task Add_WithMistakes_ShouldSayWhatIsWrongUnderTheForm()
    {
        await app.RunAsync("click", "+ Add schedule");
        await app.RunAsync("type", "Schedule name", "Mistakes");
        await app.RunAsync("click", "button:Save schedule");
        await app.RunAsync("wait", "text:Choose a channel or enter a URL");

        // A time in the past cannot run once
        await app.RunAsync("type", "Or a URL to download", "https://www.youtube.com/watch?v=past0001");
        await app.RunAsync("set", "combobox:Repeat", "Once");
        await app.RunAsync("set", "Date", "2020-01-01");
        await app.RunAsync("set", "Time", "10:00");
        await app.RunAsync("click", "button:Save schedule");
        await app.RunAsync("wait", "text:That time has passed: choose a time in the future");

        // A cron expression is under Advanced
        await app.RunAsync("set", "expander:Advanced", "on");
        await app.RunAsync("check", "Use a cron expression instead");
        await app.RunAsync("type", "Cron expression", "every night");
        await app.RunAsync("click", "button:Save schedule");
        await app.RunAsync("wait", "text:Not a cron expression");

        await app.RunAsync("click", "button:Cancel schedule");
        await app.RunAsync("wait", "button:Save schedule", "--gone");
        await using var context = app.OpenDatabase();
        (await context.ScheduledDownloads.CountAsync(s => s.Name == "Mistakes")).Should().Be(0);
    }

    [Fact]
    public async Task RunNow_ShouldCheckTheChannelAsItsOwnOperationAndQueueWhatItFinds()
    {
        // A channel of its own, scheduled from its row
        await app.RunAsync("click", "tab:Channels");
        await app.RunAsync("set", "Toggle List/Grid view", "off");
        await app.RunAsync("click", "+ Add");
        await app.RunAsync("type", "textbox:URL", "https://www.youtube.com/@scheduled");
        await app.RunAsync("click", "button:Add Subscription");
        await app.RunAsync("wait", "row:Fake scheduled", "--timeout", "30");
        await app.RunAsync("click", "row:Fake scheduled >> Schedule checks of Fake scheduled");

        // The Schedules tab opens with the channel chosen
        (await app.RunAsync("get", "combobox:Channel to check")).Should().Be("Fake scheduled");
        (await app.RunAsync("get", "Schedule name")).Should().Be("Check Fake scheduled");
        await app.RunAsync("click", "button:Save schedule");
        await app.RunAsync("wait", "row:Check Fake scheduled");

        await app.RunAsync("click", "row:Check Fake scheduled >> Run now");
        await app.RunAsync("wait", "text:Check Fake scheduled: Queued 3 of 3 videos", "--timeout", "60");
        await app.RunAsync("wait", "row:Check Fake scheduled", "--value", "Queued 3 of 3 videos");

        // The result, the log and its folder are one click away
        await app.RunAsync("click", "button:Open log folder");
        (await app.RunAsync("opened")).Should().Contain("logs");
        if (!AppFixture.IsVisible)
        {
            await app.RunAsync("click", "button:Copy result");
            (await app.RunAsync("clipboard")).Should().Contain("Queued 3 of 3 videos");
        }

        await app.RunAsync("click", "button:Close result");
        await app.RunAsync("wait", "button:Close result", "--gone");

        // The check is its own operation, and its videos were queued from it, not the channel's address
        await app.RunAsync("open", "queue");
        await app.RunAsync("click", "tab:Operations");
        await app.RunAsync("wait", "row:Check Fake scheduled (scheduled)", "--value", "Queued 3 of 3 videos");
        await app.RunAsync("click", "tab:Downloads");
        await AppFixture.EventuallyAsync(async () =>
        {
            await using var context = app.OpenDatabase();
            return await context.DownloadQueue.CountAsync(q => q.Url.Contains("scheduled")) == 3;
        }, "the three videos the check found are queued");

        // They finish here, so that no download of this test is still running when the next test starts
        await AppFixture.EventuallyAsync(async () =>
        {
            await using var context = app.OpenDatabase();
            return await context.DownloadQueue.CountAsync(q => q.Url.Contains("scheduled") && q.Status == DownloadStatus.Complete) == 3;
        }, "the three queued videos are downloaded", seconds: 60);
        await using (var context = app.OpenDatabase())
        {
            (await context.DownloadQueue.CountAsync(q => q.Url == "https://www.youtube.com/@scheduled")).Should().Be(0);
            var schedule = await context.ScheduledDownloads.SingleAsync(s => s.Name == "Check Fake scheduled");
            schedule.LastResult.Should().Be("Queued 3 of 3 videos");
            schedule.LastRunTime.Should().NotBeNull();
            schedule.NextRunTime.Should().BeAfter(DateTime.UtcNow, "running it now keeps its next time");
        }

        // Clean up
        await app.RunAsync("open", "subscriptions");
        await app.RunAsync("click", "tab:Schedules");
        await app.RunAsync("click", "row:Check Fake scheduled >> Delete schedule");
        await app.RunAsync("click", "button:Confirm delete");
        await app.RunAsync("wait", "row:Check Fake scheduled", "--gone");
        await app.RunAsync("click", "tab:Channels");
        await app.RunAsync("click", "row:Fake scheduled >> Unsubscribe");
    }
}
