using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Tests.Fixtures;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;
using DownloadStatus = MakeItOffline.Avalonia.Models.Data.DownloadStatus;

namespace MakeItOffline.Tests.Services;

/// <summary>
/// Auto-delete of old downloads (issue plan 02, story 12). Every file is in a scratch temp folder.
/// </summary>
public sealed class AutoDeleteServiceTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly SqliteConnection _connection;
    private readonly TestDbContextFactory _factory;
    private readonly string _scratch;
    private readonly AppSettings _settings = new() { AutoDeleteOlderThanDays = 30 };
    private readonly AutoDeleteService _service;

    public AutoDeleteServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>().UseSqlite(_connection).Options;
        using (var context = new MakeItOfflineDbContext(options))
            context.Database.EnsureCreated();
        _factory = new TestDbContextFactory(options);
        _scratch = Path.Combine(Path.GetTempPath(), "MakeItOfflineTests", "AutoDelete", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_scratch);
        _service = new AutoDeleteService(_factory, () => _settings, () => Now);
    }

    public void Dispose()
    {
        _connection.Dispose();
        try
        {
            Directory.Delete(_scratch, recursive: true);
        }
        catch (IOException)
        {
            // A file still open only leaves a temp folder behind
        }
    }

    private static int _nextUrl;

    private static Video Downloaded(int id, int daysAgo, string? path = "x.mp4") => new()
    {
        Id = id,
        Url = $"https://www.youtube.com/watch?v=video{Interlocked.Increment(ref _nextUrl)}",
        Title = $"Video {id}",
        FilePath = path,
        Status = DownloadStatus.Complete,
        DownloadedAt = Now.AddDays(-daysAgo),
        CreatedAt = Now.AddDays(-daysAgo)
    };

    [Fact]
    public void SelectCandidates_ShouldTakeOnlyVideosOlderThanTheCutOff()
    {
        var exactly = Downloaded(1, 30);
        var justOlder = Downloaded(2, 30);
        justOlder.DownloadedAt = Now.AddDays(-30).AddSeconds(-1);
        var recent = Downloaded(3, 2);

        AutoDeleteService.SelectCandidates([exactly, justOlder, recent], new HashSet<int>(), _settings, Now)
            .Select(v => v.Id).Should().Equal(2);
    }

    [Fact]
    public void SelectCandidates_ShouldNeverTakeArchivedVideos_AndKeepFavouritesWhenAsked()
    {
        var archived = Downloaded(1, 100);
        archived.IsArchived = true;
        var favourite = Downloaded(2, 100);
        favourite.IsFavorite = true;
        var plain = Downloaded(3, 100);
        var removed = Downloaded(4, 100);
        removed.FileRemovedAt = Now.AddDays(-50);
        var failed = Downloaded(5, 100);
        failed.Status = DownloadStatus.Failed;
        var noFile = Downloaded(6, 100, path: null);
        Video[] videos = [archived, favourite, plain, removed, failed, noFile];

        AutoDeleteService.SelectCandidates(videos, new HashSet<int>(), _settings, Now).Select(v => v.Id).Should().Equal(3);

        _settings.AutoDeleteKeepFavorites = false;
        AutoDeleteService.SelectCandidates(videos, new HashSet<int>(), _settings, Now).Select(v => v.Id).Should().BeEquivalentTo([2, 3]);
    }

    [Fact]
    public void SelectCandidates_WhenOnlyWatched_ShouldTakeOnlyWatchedVideos()
    {
        _settings.AutoDeleteOnlyWatched = true;

        AutoDeleteService.SelectCandidates([Downloaded(1, 100), Downloaded(2, 100)], new HashSet<int> { 2 }, _settings, Now)
            .Select(v => v.Id).Should().Equal(2);
    }

    [Fact]
    public void SelectCandidates_WithNoAge_ShouldTakeNothing()
    {
        _settings.AutoDeleteOlderThanDays = 0;

        AutoDeleteService.SelectCandidates([Downloaded(1, 1000)], new HashSet<int>(), _settings, Now).Should().BeEmpty();
    }

    private string Write(string relative, int bytes)
    {
        var path = Path.Combine(_scratch, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, new byte[bytes]);
        return path;
    }

    private async Task<int> AddAsync(Video video)
    {
        video.Id = 0;
        await using var context = _factory.CreateDbContext();
        context.Videos.Add(video);
        await context.SaveChangesAsync();
        return video.Id;
    }

    [Fact]
    public async Task Delete_ShouldRemoveTheVideoAndItsSideFiles_KeepOtherVideosFiles_AndKeepTheRow()
    {
        var oldVideo = Write("Channel/Old talk.mp4", 5000);
        var thumb = Write("Channel/Old talk.jpg", 100);
        var subtitle = Write("Channel/Old talk.en.vtt", 10);
        var info = Write("Channel/Old talk.info.json", 20);
        var thumbs = Write("Channel/.thumbs/Old talk.webp", 30);
        var partOne = Write("Channel/Old talk part 2.mp4", 700);
        var otherThumb = Write("Channel/Old talk part 2.jpg", 40);
        var archivedFile = Write("Channel/Kept.mp4", 900);

        var old = Downloaded(0, 100, oldVideo);
        old.ThumbnailFilePath = thumb;
        old.InfoJsonPath = info;
        old.FileSizeBytes = 5000;
        old.SubtitleFiles.Add(new SubtitleFile { LanguageCode = "en", Format = "vtt", FilePath = subtitle, Source = "Downloaded", DownloadedAt = Now });
        var oldUrl = old.Url;
        var oldId = await AddAsync(old);
        var recentId = await AddAsync(Downloaded(0, 3, partOne));
        var archived = Downloaded(0, 400, archivedFile);
        archived.IsArchived = true;
        var archivedId = await AddAsync(archived);

        var preview = await _service.PreviewAsync();
        preview.Select(c => c.VideoId).Should().Equal(oldId);
        File.Exists(oldVideo).Should().BeTrue("Preview changes nothing");

        var result = await _service.DeleteAsync();

        result.Deleted.Should().Be(1);
        result.Skipped.Should().Be(0);
        result.FreedBytes.Should().Be(5000 + 100 + 10 + 20 + 30);
        result.Summary.Should().Be("Auto-delete: 1 video, 5.0 KB");
        new[] { oldVideo, thumb, subtitle, info, thumbs }.Should().OnlyContain(f => !File.Exists(f));
        new[] { partOne, otherThumb, archivedFile }.Should().OnlyContain(f => File.Exists(f), "other videos' files stay");

        await using (var context = _factory.CreateDbContext())
        {
            var row = await context.Videos.Include(v => v.SubtitleFiles).SingleAsync(v => v.Id == oldId);
            row.Status.Should().Be(DownloadStatus.Complete);
            row.FilePath.Should().BeNull();
            row.FileRemovedAt.Should().Be(Now);
            row.ThumbnailFilePath.Should().BeNull();
            row.InfoJsonPath.Should().BeNull();
            row.SubtitleFiles.Should().BeEmpty();
            (await context.Videos.SingleAsync(v => v.Id == recentId)).FilePath.Should().Be(partOne);
            (await context.Videos.SingleAsync(v => v.Id == archivedId)).FilePath.Should().Be(archivedFile);
        }

        // Regression: the next channel check still knows the video, so it is not offered again
        (await new VideoRepository(_factory).IsDownloadedByVideoIdAsync(oldUrl[(oldUrl.IndexOf('=') + 1)..])).Should().BeTrue();
        (await _service.PreviewAsync()).Should().BeEmpty("a removed video is not deleted twice");
    }

    [Fact]
    public async Task Delete_ShouldSkipAVideoWhoseDriveOrFolderIsNotAvailable()
    {
        var missingFolder = Path.Combine(_scratch, "Unplugged drive", "Channel", "Talk.mp4");
        var id = await AddAsync(Downloaded(0, 100, missingFolder));

        var result = await _service.DeleteAsync();

        result.Deleted.Should().Be(0);
        result.Skipped.Should().Be(1);
        result.Lines.Should().ContainSingle().Which.Should().Contain("not available");
        await using var context = _factory.CreateDbContext();
        var row = await context.Videos.SingleAsync(v => v.Id == id);
        row.FilePath.Should().Be(missingFolder, "a drive that is not connected is not missing files");
        row.FileRemovedAt.Should().BeNull();
    }

    [Fact]
    public async Task Delete_ShouldNeverDeleteAFileAnotherLibraryVideoUses()
    {
        var shared = Write("Shared/Talk.mp4", 300);
        await AddAsync(Downloaded(0, 100, shared));
        await AddAsync(Downloaded(0, 1, shared));

        var result = await _service.DeleteAsync();

        result.Deleted.Should().Be(0);
        File.Exists(shared).Should().BeTrue();
    }

    [Fact]
    public async Task Delete_WhenOnlyWatched_ShouldReadTheWatchHistory()
    {
        _settings.AutoDeleteOnlyWatched = true;
        var watchedFile = Write("W/Watched.mp4", 10);
        var unwatchedFile = Write("W/Unwatched.mp4", 10);
        var watchedId = await AddAsync(Downloaded(0, 100, watchedFile));
        await AddAsync(Downloaded(0, 100, unwatchedFile));
        await using (var context = _factory.CreateDbContext())
        {
            context.WatchHistories.Add(new WatchHistory { VideoId = watchedId, IsWatched = true, LastWatchedAt = Now, CreatedAt = Now });
            await context.SaveChangesAsync();
        }

        (await _service.DeleteAsync()).Deleted.Should().Be(1);

        File.Exists(watchedFile).Should().BeFalse();
        File.Exists(unwatchedFile).Should().BeTrue();
    }

    [Fact]
    public void IsDue_ShouldBeOnlyWhenOnAndNotRunInTheLastDay()
    {
        _service.IsDue().Should().BeFalse("auto-delete is off by default");
        _settings.AutoDeleteEnabled = true;
        _service.IsDue().Should().BeTrue();
        _settings.AutoDeleteLastRunUtc = Now.AddHours(-23);
        _service.IsDue().Should().BeFalse();
        _settings.AutoDeleteLastRunUtc = Now.AddDays(-1);
        _service.IsDue().Should().BeTrue();
    }

    private sealed class CountingAutoDelete(bool due) : IAutoDeleteService
    {
        public int Runs { get; private set; }

        public Task<IReadOnlyList<AutoDeleteCandidate>> PreviewAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<AutoDeleteCandidate>>([]);

        public Task<AutoDeleteResult> DeleteAsync(CancellationToken cancellationToken = default)
        {
            Runs++;
            return Task.FromResult(new AutoDeleteResult(2, 2048, 0, ["Deleted 'A'", "Deleted 'B'"]));
        }

        public bool IsDue() => due && Runs == 0;
    }

    [Fact]
    public async Task RunInBackground_ShouldRunWhenDue_RememberItAndSaveTheSettings()
    {
        var autoDelete = new CountingAutoDelete(due: true);
        var saved = 0;
        using var stop = new CancellationTokenSource();

        var loop = AutoDeleteRunner.RunInBackgroundAsync(autoDelete, () => _settings, null,
            _ =>
            {
                saved++;
                stop.Cancel();
                return Task.CompletedTask;
            },
            TimeSpan.Zero, TimeSpan.FromMilliseconds(10), () => Now, stop.Token);
        await loop.WaitAsync(TimeSpan.FromSeconds(10));

        autoDelete.Runs.Should().Be(1);
        saved.Should().Be(1);
        _settings.AutoDeleteLastRunUtc.Should().Be(Now);
    }

    [Fact]
    public async Task RunInBackground_WhenNotDue_ShouldDeleteNothing()
    {
        var autoDelete = new CountingAutoDelete(due: false);
        using var stop = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));

        await AutoDeleteRunner.RunInBackgroundAsync(autoDelete, () => _settings, null, _ => Task.CompletedTask,
            TimeSpan.Zero, TimeSpan.FromMilliseconds(10), () => Now, stop.Token).WaitAsync(TimeSpan.FromSeconds(10));

        autoDelete.Runs.Should().Be(0);
        _settings.AutoDeleteLastRunUtc.Should().BeNull();
    }
}
