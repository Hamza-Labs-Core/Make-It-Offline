using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;
using Moq;
using Xunit;
using Xunit.Abstractions;

namespace MakeItOffline.Tests.E2E;

[Trait("Category", "E2E")]
[Trait("Category", "RequiresNetwork")]
public class DownloadE2ETests : IDisposable
{
    private const string TestVideoUrl = "https://www.youtube.com/watch?v=-RVLVoaukww";

    private readonly string _testDownloadFolder;
    private readonly ITestOutputHelper _output;

    public DownloadE2ETests(ITestOutputHelper output)
    {
        _output = output;
        _testDownloadFolder = Path.Combine(Path.GetTempPath(), "MakeItOfflineE2E", Guid.NewGuid().ToString());
        Directory.CreateDirectory(_testDownloadFolder);
        _output.WriteLine($"Test download folder: {_testDownloadFolder}");
    }

    public void Dispose()
    {
        if (Directory.Exists(_testDownloadFolder))
        {
            try
            {
                Directory.Delete(_testDownloadFolder, true);
            }
            catch (Exception ex)
            {
                _output.WriteLine($"Cleanup warning: {ex.Message}");
            }
        }
    }

    private (DownloadService service, Mock<ILoggerService> logger) CreateService(string subfolder)
    {
        var folder = Path.Combine(_testDownloadFolder, subfolder);
        Directory.CreateDirectory(folder);

        var settings = new AppSettings
        {
            DownloadFolder = folder,
            MaxConcurrentDownloads = 1,
            YtDlpPath = "yt-dlp",
            FFmpegPath = "ffmpeg"
        };

        var mockLogger = new Mock<ILoggerService>();
        // Pipe log messages to test output for diagnostics
        mockLogger.Setup(l => l.LogInformation(It.IsAny<string>(), It.IsAny<object[]>()))
            .Callback<string, object[]>((msg, args) => _output.WriteLine($"[INFO] {msg}"));
        mockLogger.Setup(l => l.LogDebug(It.IsAny<string>(), It.IsAny<object[]>()))
            .Callback<string, object[]>((msg, args) => _output.WriteLine($"[DEBUG] {msg}"));
        mockLogger.Setup(l => l.LogWarning(It.IsAny<string>(), It.IsAny<object[]>()))
            .Callback<string, object[]>((msg, args) => _output.WriteLine($"[WARN] {msg}"));
        mockLogger.Setup(l => l.LogError(It.IsAny<Exception>(), It.IsAny<string>(), It.IsAny<object[]>()))
            .Callback<Exception, string, object[]>((ex, msg, args) => _output.WriteLine($"[ERROR] {msg} {ex?.Message}"));

        var mockVideoRepo = new Mock<IVideoRepository>();
        var nextId = 1;
        mockVideoRepo.Setup(r => r.GetByUrlAsync(It.IsAny<string>()))
            .ReturnsAsync((Video?)null);
        mockVideoRepo.Setup(r => r.AddAsync(It.IsAny<Video>()))
            .ReturnsAsync((Video v) =>
            {
                if (v.Id == 0) v.Id = nextId++;
                return v;
            });
        mockVideoRepo.Setup(r => r.UpdateAsync(It.IsAny<Video>()))
            .ReturnsAsync((Video v) => v);

        var service = new DownloadService(settings, mockVideoRepo.Object, mockLogger.Object);
        return (service, mockLogger);
    }

    [Fact(Timeout = 60_000)]
    public async Task FetchVideoInfo_ShouldReturnMetadata()
    {
        // Arrange
        var (service, _) = CreateService("info");
        var item = new DownloadItem { Url = TestVideoUrl, Title = "Fetching..." };

        // Act
        var info = await service.FetchVideoInfoAsync(item);

        // Assert
        _output.WriteLine($"Video title: {info?.Title}");
        _output.WriteLine($"Video duration: {info?.Duration}");

        info.Should().NotBeNull("yt-dlp should be able to fetch video metadata");
        info!.Title.Should().NotBeNullOrWhiteSpace("video should have a title");
    }

    [Fact(Timeout = 300_000)]
    public async Task Download_DefaultStrategy_ShouldSucceed()
    {
        // Arrange
        var (service, _) = CreateService("default");
        var item = new DownloadItem { Url = TestVideoUrl, Title = "E2E Default" };

        // Act
        _output.WriteLine("Starting default download (bestvideo+bestaudio)...");
        var result = await service.DownloadVideoAsync(item);

        // Assert
        _output.WriteLine($"Download result: {result}, Status: {item.Status}");
        LogDownloadedFiles("default");

        result.Should().BeTrue("default strategy download should succeed");
        GetDownloadedFiles("default").Should().NotBeEmpty("at least one file should exist on disk");
    }

    [Fact(Timeout = 300_000)]
    public async Task Download_AudioOnly_ShouldSucceed()
    {
        // Arrange
        var (service, _) = CreateService("audio");
        var item = new DownloadItem { Url = TestVideoUrl, Title = "E2E Audio" };
        var profile = new DownloadProfile
        {
            Name = "AudioOnly",
            AudioOnly = true,
            AudioFormat = "mp3"
        };

        // Act
        _output.WriteLine("Starting audio-only download (mp3)...");
        var result = await service.DownloadVideoAsync(item, profile);

        // Assert
        _output.WriteLine($"Download result: {result}, Status: {item.Status}");
        LogDownloadedFiles("audio");

        result.Should().BeTrue("audio-only download should succeed");
        GetDownloadedFiles("audio").Should().NotBeEmpty("at least one audio file should exist on disk");
    }

    [Fact(Timeout = 300_000)]
    public async Task Download_LowQuality_ShouldSucceed()
    {
        // Arrange
        var (service, _) = CreateService("lowq");
        var item = new DownloadItem { Url = TestVideoUrl, Title = "E2E LowQ" };
        var profile = new DownloadProfile
        {
            Name = "LowQuality",
            VideoQuality = "worst"
        };

        // Act
        _output.WriteLine("Starting low-quality download (worst)...");
        var result = await service.DownloadVideoAsync(item, profile);

        // Assert
        _output.WriteLine($"Download result: {result}, Status: {item.Status}");
        LogDownloadedFiles("lowq");

        result.Should().BeTrue("low quality download should succeed");
        GetDownloadedFiles("lowq").Should().NotBeEmpty("at least one file should exist on disk");
    }

    [Fact(Timeout = 600_000)]
    public async Task Download_MultiStrategyRetry_AtLeastOneSucceeds()
    {
        // Define strategies from most preferred to most compatible
        var strategies = new (string name, DownloadProfile? profile)[]
        {
            ("default", null),
            ("audio-only", new DownloadProfile { Name = "AudioOnly", AudioOnly = true, AudioFormat = "mp3" }),
            ("low-quality", new DownloadProfile { Name = "LowQuality", VideoQuality = "worst" }),
            ("720p", new DownloadProfile { Name = "720p", VideoQuality = "720" }),
        };

        var failures = new System.Collections.Generic.List<(string strategy, string error)>();
        var succeeded = false;

        foreach (var (name, profile) in strategies)
        {
            _output.WriteLine($"\n=== Trying strategy: {name} ===");

            try
            {
                var (service, _) = CreateService($"multi-{name}");
                var item = new DownloadItem { Url = TestVideoUrl, Title = $"E2E Multi ({name})" };

                using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(2));
                bool result;

                if (profile != null)
                    result = await service.DownloadVideoAsync(item, profile, terminal: null, cts.Token);
                else
                    result = await service.DownloadVideoAsync(item, cts.Token);

                if (result && GetDownloadedFiles($"multi-{name}").Length > 0)
                {
                    _output.WriteLine($"Strategy '{name}' SUCCEEDED");
                    LogDownloadedFiles($"multi-{name}");
                    succeeded = true;
                    break;
                }

                var failMsg = $"Download returned {result}, files found: {GetDownloadedFiles($"multi-{name}").Length}";
                _output.WriteLine($"Strategy '{name}' FAILED: {failMsg}");
                failures.Add((name, failMsg));
            }
            catch (Exception ex)
            {
                _output.WriteLine($"Strategy '{name}' FAILED with exception: {ex.Message}");
                failures.Add((name, ex.Message));
            }
        }

        // Log all failures for diagnostics
        if (failures.Count > 0)
        {
            _output.WriteLine("\n=== Failure Summary ===");
            foreach (var (strategy, error) in failures)
                _output.WriteLine($"  [{strategy}]: {error}");
        }

        succeeded.Should().BeTrue(
            $"at least one download strategy should succeed. " +
            $"All {failures.Count} strategies failed: {string.Join("; ", failures.Select(f => $"{f.strategy}: {f.error}"))}");
    }

    private string[] GetDownloadedFiles(string subfolder)
    {
        var folder = Path.Combine(_testDownloadFolder, subfolder);
        if (!Directory.Exists(folder))
            return Array.Empty<string>();

        return Directory.GetFiles(folder, "*.*", SearchOption.AllDirectories)
            .Where(f => !f.EndsWith(".part") && !f.EndsWith(".ytdl"))
            .ToArray();
    }

    private void LogDownloadedFiles(string subfolder)
    {
        var files = GetDownloadedFiles(subfolder);
        _output.WriteLine($"Downloaded files ({files.Length}):");
        foreach (var file in files)
        {
            var info = new FileInfo(file);
            _output.WriteLine($"  {info.Name} ({info.Length:N0} bytes)");
        }
    }
}
