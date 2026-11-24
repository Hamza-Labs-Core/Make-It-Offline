using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MakeItOffline.Tests.Services;

public class FileScannerServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _downloadsDir;
    private readonly SqliteConnection _connection;
    private readonly MakeItOfflineDbContext _context;

    public FileScannerServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "MakeItOfflineTests", "FileScanner", Guid.NewGuid().ToString("N"));
        _downloadsDir = Path.Combine(_tempDir, "downloads");
        Directory.CreateDirectory(_downloadsDir);

        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new MakeItOfflineDbContext(options);
        _context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();

        if (Directory.Exists(_tempDir))
        {
            try
            {
                Directory.Delete(_tempDir, true);
            }
            catch
            {
                // Ignore best-effort temp cleanup errors
            }
        }
    }

    [Fact]
    public async Task ScanAndMatchFilesAsync_WhenDirectoryDoesNotExist_ShouldReturnFailure()
    {
        var service = new FileScannerService(_context);
        var missingDir = Path.Combine(_tempDir, "does-not-exist");

        var result = await service.ScanAndMatchFilesAsync(missingDir);

        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Contain("Directory not found");
    }

    [Fact]
    public async Task ScanAndMatchFilesAsync_ShouldMatchExactNormalizedAndFuzzyFilesWithThumbnails()
    {
        // Arrange videos in DB
        var exactVideo = new Video
        {
            Url = "https://example.com/v1",
            Title = "Exact Match Video",
            Status = DownloadStatus.Queued
        };
        var normalizedVideo = new Video
        {
            Url = "https://example.com/v2",
            Title = "What's New: C# 13?  Part 1 — Deep Dive!",
            Status = DownloadStatus.Queued
        };
        var fuzzyVideo = new Video
        {
            Url = "https://example.com/v3",
            Title = "Rust Ownership Tutorial",
            Status = DownloadStatus.Queued
        };
        var reverseFuzzyVideo = new Video
        {
            Url = "https://example.com/v4",
            Title = "Full Conference Keynote 2026 Extended Cut",
            Status = DownloadStatus.Queued
        };
        var unmatchedVideo = new Video
        {
            Url = "https://example.com/v5",
            Title = "Completely Missing Video Title That Exceeds Fifty Characters In Length",
            Status = DownloadStatus.Queued
        };
        var untitledVideo = new Video
        {
            Url = "https://example.com/v6",
            Title = "   ",
            Status = DownloadStatus.Queued
        };

        _context.Videos.AddRange(exactVideo, normalizedVideo, fuzzyVideo, reverseFuzzyVideo, unmatchedVideo, untitledVideo);
        await _context.SaveChangesAsync();

        // Arrange files on disk (including nested subfolder)
        var subDir = Path.Combine(_downloadsDir, "ChannelA");
        Directory.CreateDirectory(subDir);

        var exactFile = Path.Combine(_downloadsDir, "Exact Match Video.mp4");
        var exactThumbJpg = Path.Combine(_downloadsDir, "Exact Match Video.jpg");
        var exactThumbPng = Path.Combine(_downloadsDir, "Exact Match Video.png");
        var normalizedFile = Path.Combine(subDir, "Whats New C# 13 Part 1 - Deep Dive.mkv");
        var fuzzyFile = Path.Combine(_downloadsDir, "[2026] Rust Ownership Tutorial (1080p).webm");
        var reverseFuzzyFile = Path.Combine(_downloadsDir, "Conference Keynote 2026.mp4");

        await File.WriteAllBytesAsync(exactFile, new byte[1024]);
        await File.WriteAllBytesAsync(exactThumbJpg, new byte[128]);
        await File.WriteAllBytesAsync(exactThumbPng, new byte[128]);
        await File.WriteAllBytesAsync(normalizedFile, new byte[512]);
        await File.WriteAllBytesAsync(fuzzyFile, new byte[256]);
        await File.WriteAllBytesAsync(reverseFuzzyFile, new byte[256]);

        var progressEvents = new List<FileScanProgress>();
        var progress = new SyncProgress<FileScanProgress>(p => progressEvents.Add(p));

        var service = new FileScannerService(_context);

        // Act
        var result = await service.ScanAndMatchFilesAsync(_downloadsDir, progress);

        // Assert result metrics
        result.Success.Should().BeTrue();
        result.TotalVideosWithoutPaths.Should().Be(6);
        result.TotalFilesFound.Should().Be(4);
        result.TotalThumbnailsFound.Should().Be(2);
        result.MatchedVideos.Should().Be(4);
        result.ThumbnailsMatched.Should().Be(1);
        result.Duration.Should().BeGreaterThanOrEqualTo(TimeSpan.Zero);

        // Assert persisted entities
        exactVideo.FilePath.Should().Be(exactFile);
        exactVideo.ThumbnailFilePath.Should().Be(exactThumbJpg, "jpg should be preferred over png");
        exactVideo.Status.Should().Be(DownloadStatus.Complete);

        normalizedVideo.FilePath.Should().Be(normalizedFile);
        normalizedVideo.Status.Should().Be(DownloadStatus.Complete);

        fuzzyVideo.FilePath.Should().Be(fuzzyFile);
        reverseFuzzyVideo.FilePath.Should().Be(reverseFuzzyFile);

        unmatchedVideo.FilePath.Should().BeNull();
        untitledVideo.FilePath.Should().BeNull();

        // Assert all stages reported
        progressEvents.Select(p => p.Stage).Should().Contain(new[]
        {
            ScanStage.LoadingDatabase,
            ScanStage.ScanningDirectory,
            ScanStage.MatchingFiles,
            ScanStage.SavingChanges,
            ScanStage.Complete
        });
        progressEvents.Last().ProgressPercent.Should().Be(100);
    }

    [Fact]
    public async Task ScanAndMatchFilesAsync_Phase2_ShouldMatchMissingThumbnailsForExistingVideos()
    {
        var existingFile = Path.Combine(_downloadsDir, "Already Linked Video.mp4");
        var thumbFile = Path.Combine(_downloadsDir, "Already Linked Video.webp");
        await File.WriteAllBytesAsync(existingFile, new byte[512]);
        await File.WriteAllBytesAsync(thumbFile, new byte[128]);

        var videoWithFileNoThumb = new Video
        {
            Url = "https://example.com/existing",
            Title = "Already Linked Video With A Very Long Descriptive Title Exceeding Forty Characters",
            FilePath = existingFile,
            ThumbnailFilePath = null,
            Status = DownloadStatus.Complete
        };
        _context.Videos.Add(videoWithFileNoThumb);
        await _context.SaveChangesAsync();

        var service = new FileScannerService(_context);

        var result = await service.ScanAndMatchFilesAsync(_downloadsDir);

        result.Success.Should().BeTrue();
        result.TotalVideosWithoutPaths.Should().Be(0);
        result.VideosWithMissingThumbnails.Should().Be(1);
        result.MatchedVideos.Should().Be(0);
        result.ThumbnailsMatched.Should().Be(1);
        videoWithFileNoThumb.ThumbnailFilePath.Should().Be(thumbFile);
    }

    [Fact]
    public async Task ScanAndMatchFilesAsync_WhenCancelled_ShouldReturnCancelledResult()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var service = new FileScannerService(_context);

        var result = await service.ScanAndMatchFilesAsync(_downloadsDir, cancellationToken: cts.Token);

        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task ScanAndMatchFilesAsync_WhenNoMatchesFound_ShouldSucceedWithoutSaving()
    {
        _context.Videos.Add(new Video
        {
            Url = "https://example.com/orphan",
            Title = "No File Here",
            Status = DownloadStatus.Queued
        });
        await _context.SaveChangesAsync();

        var service = new FileScannerService(_context);

        var result = await service.ScanAndMatchFilesAsync(_downloadsDir);

        result.Success.Should().BeTrue();
        result.MatchedVideos.Should().Be(0);
        result.ThumbnailsMatched.Should().Be(0);
    }

    private sealed class SyncProgress<T> : IProgress<T>
    {
        private readonly Action<T> _handler;
        public SyncProgress(Action<T> handler) => _handler = handler;
        public void Report(T value) => _handler(value);
    }
}
