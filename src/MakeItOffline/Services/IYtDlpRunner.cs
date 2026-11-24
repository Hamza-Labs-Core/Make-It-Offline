using System;
using System.Threading;
using System.Threading.Tasks;
using YoutubeDLSharp;
using YoutubeDLSharp.Metadata;
using YoutubeDLSharp.Options;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Abstraction over YoutubeDLSharp's <see cref="YoutubeDL"/> runner so download workflows
/// can be verified deterministically in unit tests without spawning external yt-dlp processes.
/// </summary>
internal interface IYtDlpRunner
{
    string YoutubeDLPath { get; set; }
    string FFmpegPath { get; set; }
    string OutputFolder { get; set; }
    string OutputFileTemplate { get; set; }

    Task<RunResult<VideoData>> RunVideoDataFetchAsync(
        string url,
        OptionSet? overrideOptions = null,
        CancellationToken ct = default);

    Task<RunResult<string>> RunVideoDownloadAsync(
        string url,
        IProgress<DownloadProgress>? progress = null,
        IProgress<string>? output = null,
        CancellationToken ct = default,
        OptionSet? overrideOptions = null);
}

internal sealed class YoutubeDlRunner : IYtDlpRunner
{
    private readonly YoutubeDL _ytdl = new();

    public string YoutubeDLPath
    {
        get => _ytdl.YoutubeDLPath;
        set => _ytdl.YoutubeDLPath = value;
    }

    public string FFmpegPath
    {
        get => _ytdl.FFmpegPath;
        set => _ytdl.FFmpegPath = value;
    }

    public string OutputFolder
    {
        get => _ytdl.OutputFolder;
        set => _ytdl.OutputFolder = value;
    }

    public string OutputFileTemplate
    {
        get => _ytdl.OutputFileTemplate;
        set => _ytdl.OutputFileTemplate = value;
    }

    public Task<RunResult<VideoData>> RunVideoDataFetchAsync(
        string url,
        OptionSet? overrideOptions = null,
        CancellationToken ct = default)
    {
        return _ytdl.RunVideoDataFetch(url, ct: ct, overrideOptions: overrideOptions);
    }

    public Task<RunResult<string>> RunVideoDownloadAsync(
        string url,
        IProgress<DownloadProgress>? progress = null,
        IProgress<string>? output = null,
        CancellationToken ct = default,
        OptionSet? overrideOptions = null)
    {
        return _ytdl.RunVideoDownload(
            url,
            progress: progress,
            output: output,
            ct: ct,
            overrideOptions: overrideOptions);
    }
}
