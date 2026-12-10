using System;
using System.IO;
using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;
using Xunit;
using YoutubeDLSharp.Options;

namespace MakeItOffline.Tests.Services;

public class DownloadArchiveTests : IDisposable
{
    private readonly string _tempDir;

    public DownloadArchiveTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"mio_archive_tests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, true);
        }
        catch
        {
            // Best-effort cleanup.
        }
    }

    [Fact]
    public void ApplyDownloadArchive_WhenDisabled_DoesNotAddOption()
    {
        var settings = new DownloadSettings { UseDownloadArchive = false };
        var opts = new OptionSet();

        DownloadService.ApplyDownloadArchive(opts, settings);

        opts.ToString().Should().NotContain("--download-archive");
        settings.ResolveDownloadArchivePath().Should().BeNull();
    }

    [Fact]
    public void ApplyDownloadArchive_WhenEnabled_AddsOptionAndCreatesParentDir()
    {
        var customPath = Path.Combine(_tempDir, "nested", "my-archive.txt");
        var settings = new DownloadSettings
        {
            UseDownloadArchive = true,
            DownloadArchivePath = customPath
        };
        var opts = new OptionSet();

        DownloadService.ApplyDownloadArchive(opts, settings);

        opts.ToString().Should().Contain("--download-archive").And.Contain("my-archive.txt");
        Directory.Exists(Path.GetDirectoryName(customPath)!).Should().BeTrue();

        var clone = settings.Clone();
        clone.UseDownloadArchive.Should().BeTrue();
        clone.DownloadArchivePath.Should().Be(customPath);
    }

    [Fact]
    public void SettingsDefaults_ResetDownloads_ClearsArchiveSettings()
    {
        var app = new AppSettings();
        app.Download.UseDownloadArchive = true;
        app.Download.DownloadArchivePath = Path.Combine(_tempDir, "archive.txt");

        SettingsDefaults.Reset(app, SettingsSection.Downloads);

        app.Download.UseDownloadArchive.Should().BeFalse();
        app.Download.DownloadArchivePath.Should().BeNull();
    }
}
