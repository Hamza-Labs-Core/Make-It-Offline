using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// A named yt-dlp file-name template preset for download profiles.
/// </summary>
public sealed record OutputTemplatePreset(string Label, string Template, string Description);

/// <summary>
/// Built-in yt-dlp file-name template presets and live sample filename preview renderer.
/// </summary>
public static partial class OutputTemplatePresets
{
    public const string DefaultTemplate = "%(title)s.%(ext)s";

    public static IReadOnlyList<OutputTemplatePreset> All { get; } =
    [
        new("Title (default)", "%(title)s.%(ext)s", "Just the video title"),
        new("Title [ID]", "%(title)s [%(id)s].%(ext)s", "Title with unique video ID"),
        new("Date - Title", "%(upload_date)s - %(title)s.%(ext)s", "Upload date (YYYYMMDD) then title"),
        new("Date - Title [ID]", "%(upload_date)s - %(title)s [%(id)s].%(ext)s", "Upload date, title, and unique video ID"),
        new("Playlist # - Title", "%(playlist_index)03d - %(title)s.%(ext)s", "Zero-padded playlist order number then title"),
        new("Title (Resolution)", "%(title)s (%(resolution)s).%(ext)s", "Title with video resolution (e.g. 1920x1080)")
    ];

    private static readonly Dictionary<string, string> SampleValues = new(StringComparer.OrdinalIgnoreCase)
    {
        ["title"] = "How To Build Offline Archives",
        ["id"] = "dQw4w9WgXcQ",
        ["uploader"] = "Tech Archive",
        ["channel"] = "Tech Archive",
        ["uploader_id"] = "@techarchive",
        ["upload_date"] = "20261210",
        ["release_date"] = "20261210",
        ["playlist_index"] = "1",
        ["playlist_title"] = "Tutorials",
        ["playlist"] = "Tutorials",
        ["autonumber"] = "1",
        ["resolution"] = "1920x1080",
        ["height"] = "1080",
        ["width"] = "1920",
        ["fps"] = "60",
        ["vcodec"] = "vp9",
        ["acodec"] = "opus",
        ["duration"] = "754",
        ["view_count"] = "42500",
        ["extractor"] = "youtube"
    };

    [GeneratedRegex(@"%\((?<key>[a-zA-Z0-9_]+)\)(?<fmt>[-+ #0-9.*]*[sdif])", RegexOptions.Compiled)]
    private static partial Regex YtDlpTokenRegex();

    /// <summary>
    /// Renders a sample filename preview for a yt-dlp output template.
    /// </summary>
    public static string RenderPreview(string? template, string? extension = "mp4")
    {
        var effectiveTemplate = string.IsNullOrWhiteSpace(template) ? DefaultTemplate : template.Trim();
        var effectiveExt = string.IsNullOrWhiteSpace(extension) || string.Equals(extension, "best", StringComparison.OrdinalIgnoreCase)
            ? "mp4"
            : extension.Trim().TrimStart('.');

        return YtDlpTokenRegex().Replace(effectiveTemplate, match =>
        {
            var key = match.Groups["key"].Value;
            var fmt = match.Groups["fmt"].Value;

            if (string.Equals(key, "ext", StringComparison.OrdinalIgnoreCase))
                return effectiveExt;

            if (!SampleValues.TryGetValue(key, out var raw))
                return match.Value;

            // Support integer zero-padding like %(playlist_index)03d or %(autonumber)04d
            if (fmt.EndsWith('d') && int.TryParse(raw, out var number))
            {
                var widthSpec = fmt[..^1].TrimStart('0');
                if (fmt.StartsWith('0') && int.TryParse(widthSpec, out var padWidth) && padWidth is > 0 and <= 12)
                    return number.ToString().PadLeft(padWidth, '0');
                return number.ToString();
            }

            return raw;
        });
    }
}
