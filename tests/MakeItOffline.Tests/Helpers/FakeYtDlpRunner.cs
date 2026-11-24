using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Services;
using YoutubeDLSharp;
using YoutubeDLSharp.Metadata;
using YoutubeDLSharp.Options;

namespace MakeItOffline.Tests.Helpers;

/// <summary>
/// Configurable in-memory fake for <see cref="IYtDlpRunner"/> so unit tests
/// run deterministically without spawning real yt-dlp processes or hitting the network.
/// </summary>
internal sealed class FakeYtDlpRunner : IYtDlpRunner
{
    public string YoutubeDLPath { get; set; } = string.Empty;
    public string FFmpegPath { get; set; } = string.Empty;
    public string OutputFolder { get; set; } = string.Empty;
    public string OutputFileTemplate { get; set; } = string.Empty;

    public List<(string Url, OptionSet? Options)> FetchCalls { get; } = new();
    public List<(string Url, OptionSet? Options)> DownloadCalls { get; } = new();

    public Func<string, OptionSet?, CancellationToken, Task<RunResult<VideoData>>> FetchHandler { get; set; } =
        (url, _, ct) =>
        {
            ct.ThrowIfCancellationRequested();
            return Task.FromResult(new RunResult<VideoData>(
                false,
                new[] { $"ERROR: Unable to extract metadata for {url}" },
                null!));
        };

    public Func<string, IProgress<DownloadProgress>?, IProgress<string>?, CancellationToken, OptionSet?, Task<RunResult<string>>> DownloadHandler { get; set; } =
        (url, _, _, ct, _) =>
        {
            ct.ThrowIfCancellationRequested();
            return Task.FromResult(new RunResult<string>(
                false,
                new[] { $"ERROR: Download failed for {url}" },
                null!));
        };

    public Task<RunResult<VideoData>> RunVideoDataFetchAsync(
        string url,
        OptionSet? overrideOptions = null,
        CancellationToken ct = default)
    {
        lock (FetchCalls)
        {
            FetchCalls.Add((url, overrideOptions));
        }

        return FetchHandler(url, overrideOptions, ct);
    }

    public Task<RunResult<string>> RunVideoDownloadAsync(
        string url,
        IProgress<DownloadProgress>? progress = null,
        IProgress<string>? output = null,
        CancellationToken ct = default,
        OptionSet? overrideOptions = null)
    {
        lock (DownloadCalls)
        {
            DownloadCalls.Add((url, overrideOptions));
        }

        return DownloadHandler(url, progress, output, ct, overrideOptions);
    }
}
