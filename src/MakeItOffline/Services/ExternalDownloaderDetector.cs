using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;
using YoutubeDLSharp;
using YoutubeDLSharp.Options;

namespace MakeItOffline.Avalonia.Services;

internal static class ExternalDownloaderDetector
{
    public static ExternalDownloader? Resolve(AppSettings settings, DownloadProfile? profile, ILoggerService? logger = null)
    {
        var global = settings.Download;
        var selection = (profile?.ExternalDownloader ?? global?.ExternalDownloader)?.Trim();
        if (string.IsNullOrEmpty(selection) || selection == "native")
            return null;

        var program = selection switch
        {
            "aria2c" => profile?.Aria2Path ?? global?.Aria2Path,
            "streamlink" => profile?.StreamlinkPath ?? global?.StreamlinkPath,
            "ffmpeg" => settings.FFmpegPath,
            _ => null
        };
        var path = Find(string.IsNullOrWhiteSpace(program) ? selection : program.Trim(), settings.YtDlpPath);
        if (path == null)
        {
            logger?.LogWarning("ExternalDownloader {Downloader} not found or not executable. Using built-in yt-dlp", selection);
            return null;
        }

        var args = (profile?.ExternalDownloaderArgs ??
            (profile?.ExternalDownloader == null ? global?.ExternalDownloaderArgs : null))?.Trim();
        // YoutubeDLSharp serializes string options in double quotes. Never let a value terminate that argument.
        if (args?.IndexOfAny(['"', '\r', '\n', '\0']) >= 0 || args?.EndsWith('\\') == true)
        {
            logger?.LogWarning("Unsafe external downloader arguments ignored. Use single quotes inside arguments");
            args = null;
        }
        var streamlink = selection == "streamlink" ||
            Path.GetFileNameWithoutExtension(path).Equals("streamlink", StringComparison.OrdinalIgnoreCase);
        return new ExternalDownloader(path, args, streamlink);
    }

    private static string? Find(string program, string? ytDlpPath)
    {
        if (program.IndexOfAny(['"', '\r', '\n', '\0']) >= 0 || program.StartsWith('-'))
            return null;
        var directories = Path.IsPathFullyQualified(program)
            ? [string.Empty]
            : new[] { Path.GetDirectoryName(ytDlpPath) }
                .Concat((Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator));
        foreach (var directory in directories)
        {
            var folder = directory?.Trim('"');
            if (folder == null || (!Path.IsPathFullyQualified(program) && !Path.IsPathFullyQualified(folder)))
                continue;
            var candidate = Path.Combine(folder, program);
            if (OperatingSystem.IsWindows() && !Path.HasExtension(candidate))
                candidate += ".exe";
            if (!File.Exists(candidate) || candidate.Contains('"'))
                continue;
            if (OperatingSystem.IsWindows())
                return candidate.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? candidate : null;
            try
            {
                if ((File.GetUnixFileMode(candidate) & (UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute)) != 0)
                    return candidate;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return null;
    }
}

internal sealed record ExternalDownloader(string Executable, string? Arguments, bool IsStreamlink)
{
    public void Apply(OptionSet options)
    {
        if (IsStreamlink) return;
        options.AddCustomOption("--downloader", Executable);
        if (!string.IsNullOrEmpty(Arguments))
            options.AddCustomOption("--downloader-args", Arguments);
    }

    // Streamlink is not a yt-dlp downloader adapter. Capture its stdout without invoking a shell.
    internal ProcessStartInfo StreamlinkCommand(string url)
    {
        var start = new ProcessStartInfo(Executable)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true
        };
        var args = Arguments ?? "";
        if (args.StartsWith("streamlink:", StringComparison.OrdinalIgnoreCase))
            args = args["streamlink:".Length..];
        foreach (var token in ProfileValidator.Tokenize(args))
            start.ArgumentList.Add(token);
        start.ArgumentList.Add("--stdout");
        start.ArgumentList.Add("--");
        start.ArgumentList.Add(url);
        start.ArgumentList.Add("best");
        return start;
    }

    public async Task<RunResult<string>> RecordAsync(DownloadItem item, string folder, CancellationToken ct)
    {
        Directory.CreateDirectory(folder);
        var title = DownloadService.SanitizeFolderName(item.Title ?? "Stream");
        var target = Path.Combine(folder, $"{title} [{item.QueueId:N}].ts");
        var partial = Path.Combine(folder, $"streamlink-{Guid.NewGuid():N}.part");
        using var process = Process.Start(StreamlinkCommand(item.Url)) ?? throw new IOException("Streamlink did not start");
        try
        {
            var errors = process.StandardError.BaseStream.CopyToAsync(Stream.Null, ct);
            await using (var file = new FileStream(partial, FileMode.CreateNew, FileAccess.Write, FileShare.Read, 81920, true))
            {
                var buffer = new byte[81920];
                var timer = Stopwatch.StartNew();
                long previous = 0;
                int count;
                while ((count = await process.StandardOutput.BaseStream.ReadAsync(buffer, ct)) > 0)
                {
                    await file.WriteAsync(buffer.AsMemory(0, count), ct);
                    if (timer.ElapsedMilliseconds < 500) continue;
                    item.DownloadedBytes = file.Position;
                    item.DownloadSpeedBytesPerSecond = (file.Position - previous) / timer.Elapsed.TotalSeconds;
                    item.ProgressInfo = $"Streamlink · {file.Position / 1048576d:F1} MB";
                    previous = file.Position;
                    timer.Restart();
                }
            }
            await process.WaitForExitAsync(ct);
            await errors;
            if (process.ExitCode != 0 || new FileInfo(partial).Length == 0)
                return new(false, [$"Streamlink returned no usable stream (exit {process.ExitCode})"], null!);
            File.Move(partial, target);
            return new(true, [], target);
        }
        finally
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            if (File.Exists(partial)) File.Delete(partial);
        }
    }
}
