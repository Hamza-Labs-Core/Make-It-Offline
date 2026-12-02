using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Shows what yt-dlp prints in a terminal, and remembers the files it writes before they become the finished video.
/// </summary>
internal sealed partial class DownloadOutput(TerminalInstance terminal) : IProgress<string>
{
    private readonly object _lock = new();
    private readonly List<string> _destinations = [];

    /// <summary>A site password in use for this download; yt-dlp echoing it is shown as ***.</summary>
    public string? Secret { get; set; }

    public void Report(string value)
    {
        value = LoginConfigFiles.Redact(value, Secret);
        var match = DestinationPattern().Match(value);
        if (match.Success)
        {
            lock (_lock)
            {
                _destinations.Add(match.Groups["path"].Value.Trim());
            }
        }

        terminal.AppendLine(value);
    }

    /// <summary>
    /// The file that a later attempt continues. A video and its sound are separate files until they are merged.
    /// </summary>
    public string? FindPartialFile() => FindUnfinishedFiles().LastOrDefault();

    public IReadOnlyList<string> FindUnfinishedFiles()
    {
        lock (_lock)
        {
            return _destinations
                .Distinct()
                .SelectMany(d => SingleFormatPattern().IsMatch(d) ? new[] { d, d + ".part" } : [d + ".part"])
                .Where(File.Exists)
                .ToList();
        }
    }

    [GeneratedRegex(@"^\[download\] Destination: (?<path>.+)$")]
    private static partial Regex DestinationPattern();

    [GeneratedRegex(@"\.f[\w-]+\.\w+$")]
    private static partial Regex SingleFormatPattern();
}
