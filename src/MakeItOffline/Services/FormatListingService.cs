using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models;
using Serilog;

namespace MakeItOffline.Avalonia.Services;

public sealed record VideoFormatEntry(
    string FormatId,
    string Extension,
    string Resolution,
    string Details)
{
    public string Summary => $"{FormatId,-6} {Extension,-5} {Resolution,-12} {Details}".TrimEnd();
}

/// <summary>
/// Queries available formats for a video URL via <c>yt-dlp --list-formats</c> before downloading (D29).
/// </summary>
public static partial class FormatListingService
{
    [GeneratedRegex(@"^(?<id>\S+)\s+(?<ext>[a-zA-Z0-9]+)\s+(?<res>audio only|\d+x\d+|\S+)\s*(?<rest>.*)$")]
    private static partial Regex FormatLineRegex();

    public static IReadOnlyList<VideoFormatEntry> ParseFormatTable(string output)
    {
        if (string.IsNullOrWhiteSpace(output))
            return [];

        var results = new List<VideoFormatEntry>();
        var inTable = false;

        foreach (var rawLine in output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim();
            if (line.StartsWith("ID ", StringComparison.OrdinalIgnoreCase) &&
                line.Contains("EXT", StringComparison.OrdinalIgnoreCase))
            {
                inTable = true;
                continue;
            }

            if (inTable && (line.StartsWith("─", StringComparison.Ordinal) || line.StartsWith("-", StringComparison.Ordinal)))
                continue;

            if (!inTable)
                continue;

            if (line.StartsWith('[') || line.StartsWith("WARNING:", StringComparison.OrdinalIgnoreCase) || line.StartsWith("ERROR:", StringComparison.OrdinalIgnoreCase))
                continue;

            if (line.Contains("storyboard", StringComparison.OrdinalIgnoreCase))
                continue;

            var match = FormatLineRegex().Match(line);
            if (!match.Success)
                continue;

            var id = match.Groups["id"].Value;
            var ext = match.Groups["ext"].Value;
            var res = match.Groups["res"].Value;
            var rest = match.Groups["rest"].Value.Replace('│', '|').Trim();
            results.Add(new VideoFormatEntry(id, ext, res, rest));
        }

        return results;
    }

    public static async Task<(IReadOnlyList<VideoFormatEntry> Formats, string? Error)> ListFormatsAsync(
        string url,
        AppSettings settings,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(url))
            return ([], "Enter a video URL first.");

        var ytDlpPath = string.IsNullOrWhiteSpace(settings.YtDlpPath) ? "yt-dlp" : settings.YtDlpPath;
        Log.Information("Listing available formats via yt-dlp: Url={Url}, Binary={Binary}", url, ytDlpPath);

        var psi = new ProcessStartInfo
        {
            FileName = ytDlpPath,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        psi.ArgumentList.Add("--list-formats");
        psi.ArgumentList.Add("--no-playlist");
        psi.ArgumentList.Add("--no-warnings");
        psi.ArgumentList.Add(url.Trim());

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(TimeSpan.FromSeconds(30));

        try
        {
            using var process = Process.Start(psi);
            if (process == null)
                return ([], "Could not start yt-dlp.");

            var stdoutTask = process.StandardOutput.ReadToEndAsync(cts.Token);
            var stderrTask = process.StandardError.ReadToEndAsync(cts.Token);
            await process.WaitForExitAsync(cts.Token);

            var stdout = await stdoutTask;
            var stderr = await stderrTask;
            var formats = ParseFormatTable(stdout);

            Log.Information("Format listing completed: ExitCode={ExitCode}, FormatCount={Count}", process.ExitCode, formats.Count);

            if (formats.Count == 0)
            {
                var err = stderr.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).LastOrDefault();
                return ([], string.IsNullOrWhiteSpace(err) ? "No formats found for this URL." : err);
            }

            return (formats, null);
        }
        catch (OperationCanceledException)
        {
            Log.Warning("Format listing timed out or cancelled for {Url}", url);
            return ([], "Timed out while fetching formats.");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to list formats for {Url}", url);
            return ([], $"Could not fetch formats: {ex.Message}");
        }
    }
}
