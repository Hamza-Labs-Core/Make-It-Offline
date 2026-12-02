using FluentAssertions;
using MakeItOffline.Avalonia.Models.Data;
using Microsoft.EntityFrameworkCore;
using DownloadStatus = MakeItOffline.Avalonia.Models.Data.DownloadStatus;

namespace MakeItOffline.Cli.Tests;

/// <summary>
/// Settings > Storage: drives, Analyze, pausing downloads before a drive fills up, and auto-delete of old downloads
/// (issue plan 02, stories 10 and 12). Every file it deletes is in the test's scratch data root.
/// </summary>
[Collection(AppCollection.Name)]
public sealed class StorageTests(AppFixture app) : IAsyncLifetime
{
    private const string Items = "#QueueItemsControl";

    public async Task InitializeAsync()
    {
        await app.RunAsync("home");
        await app.RunAsync("open", "settings", "Library");
    }

    public async Task DisposeAsync()
    {
        await app.RunAsync("home");
    }

    private async Task<string> ScreenAsync() => await app.RunAsync("text");

    [Fact]
    public async Task Drives_ShouldListTheDriveOfTheDownloadFolder_AndAnalyzeShouldFillTheTotals()
    {
        var root = Path.GetPathRoot(app.Downloads)!;
        await app.RunAsync("click", "button:Refresh drives");
        await AppFixture.EventuallyAsync(async () => (await ScreenAsync()).Contains("used by the library"), "the drives are read");
        var screen = await ScreenAsync();
        screen.Should().Contain(root).And.Contain($"{AppFixture.FakeFreeSpaceGb}.0 GB free");

        await app.RunAsync("click", "button:Analyze");
        await AppFixture.EventuallyAsync(async () => (await ScreenAsync()).Contains("downloaded video"), "the totals are shown");
        screen = await ScreenAsync();
        screen.Should().Contain("Largest videos").And.Contain("A seeded video 10").And.Contain("No channel");
    }

    [Fact]
    public async Task DriveBelowTheLimit_ShouldPauseTheQueueWithTheDiskMessage_AndResumeAllShouldDownloadIt()
    {
        const string id = "diskfull001";
        await app.RunAsync("set", "Pause below free GB", (AppFixture.FakeFreeSpaceGb * 2).ToString());
        try
        {
            await app.RunAsync("open", "queue");
            await app.RunAsync("click", "tab:Downloads");
            await app.RunAsync("click", "Stop queue");
            await app.RunAsync("vm", "run", "Queue.ClearAll");
            await app.RunAsync("click", "#AddUrlButton");
            await app.RunAsync("type", "textbox:URL", $"https://www.youtube.com/watch?v={id}");
            await app.RunAsync("click", "button:Add");
            await app.RunAsync("click", "Start queue");

            await AppFixture.EventuallyAsync(
                async () => (await app.RunAsync("rows", Items)).Split("\n").Any(l => l.Contains(id) && l.Contains("Low disk space")),
                "the download stops for disk space", explain: async () => await app.RunAsync("rows", Items));
            (await ScreenAsync()).Should().Contain("Downloads paused: low disk space").And.Contain("Not enough free space on");
            (await app.ReadYtDlpLogAsync()).Should().NotContain(l => l.Contains(id), "yt-dlp never ran for it");
            await app.RunAsync("click", "button:Dismiss");

            // Room again: Resume all checks it again and it downloads
            await app.RunAsync("open", "settings", "Library");
            await app.RunAsync("set", "Pause below free GB", "2");
            await app.RunAsync("open", "queue");
            await app.RunAsync("click", "Resume all");
            await AppFixture.EventuallyAsync(
                async () => (await app.RunAsync("rows", Items)).Split("\n").Any(l => l.Contains(id) && l.Contains("Complete")),
                "it downloads after Resume all", seconds: 60, explain: async () => await app.RunAsync("rows", Items));
        }
        finally
        {
            await app.RunAsync("open", "settings", "Library");
            await app.RunAsync("set", "Pause below free GB", "2");
            await app.RunAsync("open", "queue");
            await app.TryRunAsync("click", "Stop queue");
            await app.TryRunAsync("vm", "run", "Queue.ClearAll");
        }
    }

    [Fact]
    public async Task AutoDelete_PreviewThenDeleteNow_ShouldRemoveOnlyOldFiles_AndTheLibraryCanDownloadItAgain()
    {
        // Scratch videos downloaded 400 days ago: one plain, one archived (never deleted)
        var folder = Path.Combine(app.Downloads, "Auto-delete test");
        Directory.CreateDirectory(folder);
        var oldFile = Path.Combine(folder, "Old auto-delete video.mp4");
        var oldThumb = Path.Combine(folder, "Old auto-delete video.jpg");
        var archivedFile = Path.Combine(folder, "Archived auto-delete video.mp4");
        await File.WriteAllBytesAsync(oldFile, new byte[4096]);
        await File.WriteAllBytesAsync(oldThumb, new byte[64]);
        await File.WriteAllBytesAsync(archivedFile, new byte[2048]);
        const string oldUrl = "https://www.youtube.com/watch?v=autodel0001";
        const string archivedUrl = "https://www.youtube.com/watch?v=autodel0002";
        await using (var context = app.OpenDatabase())
        {
            var longAgo = DateTime.UtcNow.AddDays(-400);
            context.Videos.Add(new Video
            {
                Url = oldUrl,
                Title = "Old auto-delete video",
                FilePath = oldFile,
                FileSizeBytes = 4096,
                Status = DownloadStatus.Complete,
                DownloadedAt = longAgo,
                CreatedAt = longAgo
            });
            context.Videos.Add(new Video
            {
                Url = archivedUrl,
                Title = "Archived auto-delete video",
                FilePath = archivedFile,
                FileSizeBytes = 2048,
                Status = DownloadStatus.Complete,
                DownloadedAt = longAgo,
                CreatedAt = longAgo,
                IsArchived = true,
                ArchivedAt = longAgo
            });
            await context.SaveChangesAsync();
        }

        try
        {
            await app.RunAsync("set", "Auto-delete after days", "300");
            await app.RunAsync("click", "button:Preview auto-delete");
            await AppFixture.EventuallyAsync(async () => (await ScreenAsync()).Contains("1 video would be deleted"), "Preview lists one video",
                explain: ScreenAsync);
            (await ScreenAsync()).Should().Contain("Old auto-delete video").And.NotContain("Archived auto-delete video");
            File.Exists(oldFile).Should().BeTrue("Preview deletes nothing");

            // Delete now asks first; Cancel keeps everything
            await app.RunAsync("click", "button:Delete now");
            await app.RunAsync("click", "button:Cancel delete");
            File.Exists(oldFile).Should().BeTrue();

            await app.RunAsync("click", "button:Delete now");
            await app.RunAsync("click", "button:Confirm delete");
            await AppFixture.EventuallyAsync(async () => (await ScreenAsync()).Contains("Auto-delete: 1 video"), "Delete now reports",
                explain: ScreenAsync);
            File.Exists(oldFile).Should().BeFalse();
            File.Exists(oldThumb).Should().BeFalse("its side files go with it");
            File.Exists(archivedFile).Should().BeTrue("archived videos are never deleted");

            await using (var context = app.OpenDatabase())
            {
                var row = await context.Videos.AsNoTracking().SingleAsync(v => v.Url == oldUrl);
                row.FilePath.Should().BeNull();
                row.FileRemovedAt.Should().NotBeNull();
                row.Status.Should().Be(DownloadStatus.Complete, "the next check must not find it again");
            }

            // The Library shows it as removed and can download it again
            await app.RunAsync("open", "library");
            await app.RunAsync("vm", "run", "Library.ClearChannelFilter");
            await app.RunAsync("vm", "set", "Library.IncludeSubfolders", "true");
            await app.RunAsync("set", "Show", "All Videos");
            await app.RunAsync("vm", "run", "Library.GoToPage", "1");
            await app.RunAsync("type", "Search videos...", "Old auto-delete");
            await app.RunAsync("wait", "#VideoListBox >> row:Old auto-delete video", "--timeout", "30");
            (await app.RunAsync("text", "#VideoListBox >> row:Old auto-delete video")).Should().Contain("Removed (auto-delete)");
            await app.RunAsync("menu", "#VideoListBox >> row:Old auto-delete video", "Download again");
            await AppFixture.EventuallyAsync(async () =>
            {
                await using var context = app.OpenDatabase();
                return await context.DownloadQueue.AnyAsync(q => q.Url == oldUrl);
            }, "Download again queues it");
        }
        finally
        {
            await app.RunAsync("open", "settings", "Library");
            await app.RunAsync("set", "Auto-delete after days", "30");
            await app.RunAsync("open", "library");
            await app.TryRunAsync("clear", "Search videos...");
            await app.RunAsync("open", "queue");
            await app.TryRunAsync("click", "Stop queue");
            await app.TryRunAsync("vm", "run", "Queue.ClearAll");
            await using var context = app.OpenDatabase();
            await context.Videos.Where(v => v.Url == oldUrl || v.Url == archivedUrl).ExecuteDeleteAsync();
            Directory.Delete(folder, recursive: true);
        }
    }
}
