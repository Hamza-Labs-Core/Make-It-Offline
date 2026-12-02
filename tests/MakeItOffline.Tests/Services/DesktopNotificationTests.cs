using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.Services.DesktopNotifications;
using Moq;
using Xunit;

namespace MakeItOffline.Tests.Services;

/// <summary>Records what would be shown, instead of the operating system.</summary>
internal sealed class RecordingNotifier : IDesktopNotifier
{
    public List<DesktopNotification> Shown { get; } = [];

    public Action? LastClick { get; private set; }

    public string Name => "recording";

    public void Show(DesktopNotification notification, Action onClick)
    {
        Shown.Add(notification);
        LastClick = onClick;
    }
}

public sealed class DesktopNotificationTests
{
    private readonly AppSettings _settings = new();
    private readonly RecordingNotifier _notifier = new();
    private DateTime _now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private readonly List<TaskCompletionSource> _delays = [];

    private DesktopNotificationGate Gate(bool foreground = false) => new(() => _settings, _notifier, () => _now, _ =>
    {
        var wait = new TaskCompletionSource();
        _delays.Add(wait);
        return wait.Task;
    })
    { IsInForeground = () => foreground };

    private static DesktopNotification Finished(string title = "Talk — Channel: X") => new(AppEvent.DownloadFinished, "Download finished", title, "Queue");

    [Fact]
    public void Offer_InTheBackground_ShouldNotify()
    {
        var gate = Gate();

        gate.Offer(Finished()).Should().BeTrue();

        _notifier.Shown.Should().ContainSingle().Which.Body.Should().Be("Talk — Channel: X");
        gate.LastNotified!.Title.Should().Be("Download finished");
    }

    [Fact]
    public void Offer_WhileTheWindowIsInFront_ShouldNotNotifyUnlessAskedTo()
    {
        Gate(foreground: true).Offer(Finished()).Should().BeFalse();

        _settings.Notifications.OnlyWhenInBackground = false;
        Gate(foreground: true).Offer(Finished()).Should().BeTrue();
        _notifier.Shown.Should().ContainSingle();
    }

    [Theory]
    [InlineData(AppEvent.DownloadFinished)]
    [InlineData(AppEvent.DownloadFailed)]
    [InlineData(AppEvent.NewVideos)]
    [InlineData(AppEvent.BackupFailed)]
    [InlineData(AppEvent.LivestreamStarted)]
    [InlineData(AppEvent.LivestreamEnded)]
    [InlineData(AppEvent.LowDiskSpace)]
    [InlineData(AppEvent.AutoDeleted)]
    public void EachEvent_ShouldHaveItsOwnSwitch(AppEvent appEvent)
    {
        _settings.Notifications.Storage = appEvent is not (AppEvent.LowDiskSpace or AppEvent.AutoDeleted);
        _settings.Notifications.Livestreams = appEvent is not (AppEvent.LivestreamStarted or AppEvent.LivestreamEnded);
        _settings.Notifications.DownloadFinished = appEvent != AppEvent.DownloadFinished;
        _settings.Notifications.DownloadFailed = appEvent != AppEvent.DownloadFailed;
        _settings.Notifications.NewVideos = appEvent != AppEvent.NewVideos;
        _settings.Notifications.BackupFailed = appEvent != AppEvent.BackupFailed;

        Gate().Offer(new DesktopNotification(appEvent, "t", "b")).Should().BeFalse();
        _notifier.Shown.Should().BeEmpty();
    }

    [Fact]
    public void NotificationsOff_ShouldStopEverything()
    {
        _settings.Notifications.Enabled = false;
        var gate = Gate();

        gate.Offer(Finished()).Should().BeFalse();
        gate.ShowNow(Finished());

        _notifier.Shown.Should().BeEmpty();
    }

    [Fact]
    public async Task SeveralWithinFiveSeconds_ShouldBeMergedIntoOne()
    {
        var gate = Gate();
        gate.Offer(Finished("one"));
        _now = _now.AddSeconds(1);
        gate.Offer(Finished("two"));
        gate.Offer(Finished("three"));

        _notifier.Shown.Should().ContainSingle("the others wait for the interval");
        _delays.Should().ContainSingle();
        _delays[0].SetResult();
        await Task.Delay(50);

        _notifier.Shown.Should().HaveCount(2);
        _notifier.Shown[1].Title.Should().Be("Make-It-Offline: 2 notifications");
        _notifier.Shown[1].Body.Should().Be("Download finished\nDownload finished");
        _notifier.Shown[1].Screen.Should().Be("Queue");
    }

    [Fact]
    public void Click_ShouldAskForTheScreen()
    {
        var gate = Gate();
        string? screen = null;
        gate.Activated += s => screen = s;

        gate.Offer(new DesktopNotification(AppEvent.NewVideos, "New videos", "3 new videos in X", "Subscriptions"));
        _notifier.LastClick!();

        screen.Should().Be("Subscriptions");
    }

    [Fact]
    public void ShowEvent_ShouldShowTheToastAndOfferTheOsNotificationWithWhereTheDetailsAre()
    {
        var gate = Gate();
        var service = new NotificationService(gate);
        var toasts = new List<AppNotification>();
        service.NotificationReceived += (_, n) => toasts.Add(n);

        service.ShowEvent(AppEvent.DownloadFailed, new AppNotification { Type = NotificationType.Error, Title = "Download failed", Message = "Talk" }, screen: "Queue");

        toasts.Should().ContainSingle();
        _notifier.Shown.Single().Body.Should().Be("Talk Open Make-It-Offline for details.");
    }

    [Fact]
    public void DownloadAlerts_ShouldNotifyFinishedAndFailedWithTheSource_AndOneSummaryPerCheck()
    {
        var gate = Gate();
        _settings.Notifications.OnlyWhenInBackground = false;
        var service = new NotificationService(gate);
        var toasts = new List<AppNotification>();
        service.NotificationReceived += (_, n) => toasts.Add(n);
        var queue = new Mock<IDownloadQueueManager>();
        queue.SetupGet(q => q.QueueItems).Returns(new ObservableCollection<DownloadItem>());
        using var alerts = new DownloadAlerts(queue.Object, service);

        alerts.OnDownloadEnded(null, new DownloadItem { Url = "u", Title = "Talk", Source = "Channel: Speaker", Status = DownloadStatus.Complete });
        gate.LastNotified!.Body.Should().Be("Talk — Channel: Speaker");
        toasts.Should().BeEmpty("a finished download shows in the queue, not as a toast");

        _now = _now.AddMinutes(1);
        alerts.OnDownloadEnded(null, new DownloadItem
        {
            Url = "https://example.com/v",
            Title = "Members talk",
            Status = DownloadStatus.Failed,
            ErrorType = YtDlpErrorType.AuthRequired,
            ErrorMessage = "ERROR: login required"
        });
        var toast = toasts.Should().ContainSingle().Subject;
        toast.Title.Should().Be("This site needs a login");
        toast.ActionText.Should().Be("Add login");
        toast.HasLogActions.Should().BeTrue();

        _now = _now.AddMinutes(1);
        ChannelCheckRunnerRaise("Speaker", 12);
        gate.LastNotified!.Body.Should().Be("12 new videos in Speaker");
    }

    private static void ChannelCheckRunnerRaise(string name, int count) => ChannelCheckRunner.RaiseNewVideosFound(name, count);

    [Fact]
    public void Scripts_ShouldEscapeTheText()
    {
        WindowsToastNotifier_BuildScript("It's <b> & \"x\"", "body").Should().Contain("It&apos;s &lt;b&gt; &amp; &quot;x&quot;");
        MacScript("a \"quoted\" title", "b\\c").Should().Be("display notification \"b\\\\c\" with title \"a \\\"quoted\\\" title\"\n");
    }

#pragma warning disable CA1416 // Only builds the script text; nothing runs
    private static string WindowsToastNotifier_BuildScript(string title, string body) => WindowsToastNotifier.BuildScript(title, body);

    private static string MacScript(string title, string body) => MacNotifier.BuildScript(title, body);
#pragma warning restore CA1416
}
