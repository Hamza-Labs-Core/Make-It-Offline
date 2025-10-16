using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using MakeItOffline.Models.Translation;

namespace MakeItOffline.Services.Translation;

/// <summary>
/// Parser for WebVTT subtitle format
/// </summary>
public class VttSubtitleParser : SubtitleParserBase
{
    private static readonly Regex TimePattern = new(
        @"(\d{1,2}):(\d{2}):(\d{2})\.(\d{3})\s*-->\s*(\d{1,2}):(\d{2}):(\d{2})\.(\d{3})",
        RegexOptions.Compiled);

    private static readonly Regex TimePatternWithHours = new(
        @"(\d{2,}):(\d{2}):(\d{2})\.(\d{3})\s*-->\s*(\d{2,}):(\d{2}):(\d{2})\.(\d{3})",
        RegexOptions.Compiled);

    private static readonly Regex CueIdentifierPattern = new(
        @"^[^\s]+$",
        RegexOptions.Compiled);

    private static readonly Regex NotePattern = new(
        @"^NOTE\s",
        RegexOptions.Compiled);

    private static readonly Regex StylePattern = new(
        @"^STYLE\s*$",
        RegexOptions.Compiled);

    protected override string SupportedFormat => "vtt";

    public VttSubtitleParser(ILogger<VttSubtitleParser>? logger = null) : base(logger)
    {
    }

    /// <summary>
    /// Parse WebVTT subtitle file
    /// </summary>
    public override async Task<SubtitleDocument> ParseAsync(string filePath)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException($"Subtitle file not found: {filePath}");

        _logger?.LogDebug("Parsing VTT file: {FilePath}", filePath);

        var lines = await ReadAllLinesAsync(filePath);
        var document = new SubtitleDocument
        {
            Format = "vtt",
            FilePath = filePath,
            Encoding = (await DetectEncodingAsync(filePath)).WebName
        };

        // Check for WebVTT header
        if (lines.Length == 0 || !lines[0].StartsWith("WEBVTT"))
        {
            throw new InvalidOperationException("Invalid VTT file: missing WEBVTT header");
        }

        // Parse header metadata
        ParseHeader(lines[0], document);

        var entries = new List<SubtitleEntry>();
        var styles = new List<string>();
        var i = 1;
        var entryIndex = 1;

        while (i < lines.Length)
        {
            // Skip empty lines
            while (i < lines.Length && string.IsNullOrWhiteSpace(lines[i]))
                i++;

            if (i >= lines.Length)
                break;

            // Check for NOTE blocks
            if (NotePattern.IsMatch(lines[i]))
            {
                // Skip NOTE block
                i++;
                while (i < lines.Length && !string.IsNullOrWhiteSpace(lines[i]))
                    i++;
                continue;
            }

            // Check for STYLE blocks
            if (StylePattern.IsMatch(lines[i]))
            {
                i++;
                var styleBlock = new List<string>();
                while (i < lines.Length && !string.IsNullOrWhiteSpace(lines[i]))
                {
                    styleBlock.Add(lines[i]);
                    i++;
                }
                if (styleBlock.Count > 0)
                {
                    styles.Add(string.Join(Environment.NewLine, styleBlock));
                }
                continue;
            }

            // Try to parse cue
            var entry = ParseCue(lines, ref i, ref entryIndex);
            if (entry != null)
            {
                entries.Add(entry);
            }
            else
            {
                i++;
            }
        }

        document.Entries = entries;

        // Store styles in metadata
        if (styles.Count > 0)
        {
            document.Metadata["STYLES"] = string.Join("\n\n", styles);
        }

        _logger?.LogInformation("Parsed {Count} entries from VTT file", document.Entries.Count);

        var errors = document.Validate();
        if (errors.Count > 0)
        {
            _logger?.LogWarning("VTT validation warnings: {Errors}", string.Join("; ", errors));
        }

        return document;
    }

    /// <summary>
    /// Parse WebVTT header for metadata
    /// </summary>
    private void ParseHeader(string headerLine, SubtitleDocument document)
    {
        // Header format: WEBVTT [- Description]
        if (headerLine.Contains('-'))
        {
            var parts = headerLine.Split('-', 2);
            if (parts.Length > 1)
            {
                document.Metadata["Description"] = parts[1].Trim();
            }
        }
    }

    /// <summary>
    /// Parse a single WebVTT cue
    /// </summary>
    private SubtitleEntry? ParseCue(string[] lines, ref int currentIndex, ref int entryIndex)
    {
        string? cueId = null;
        Dictionary<string, string> cueSettings = new();

        // Check for optional cue identifier
        if (currentIndex < lines.Length && !TimePattern.IsMatch(lines[currentIndex]) &&
            !TimePatternWithHours.IsMatch(lines[currentIndex]) &&
            CueIdentifierPattern.IsMatch(lines[currentIndex]))
        {
            cueId = lines[currentIndex];
            currentIndex++;
        }

        // Parse timing line
        if (currentIndex >= lines.Length)
            return null;

        var timeLine = lines[currentIndex];
        var timeMatch = TimePatternWithHours.Match(timeLine) ?? TimePattern.Match(timeLine);

        if (!timeMatch.Success)
        {
            _logger?.LogWarning("Invalid timing line at index {Index}: {Line}",
                currentIndex, lines[currentIndex]);
            return null;
        }

        var startTime = ParseTime(timeMatch, 1);
        var endTime = ParseTime(timeMatch, 5);

        // Parse cue settings (position, align, size, etc.)
        var settingsStart = timeLine.IndexOf(' ', timeMatch.Index + timeMatch.Length);
        if (settingsStart > 0)
        {
            var settingsText = timeLine.Substring(settingsStart).Trim();
            ParseCueSettings(settingsText, cueSettings);
        }

        currentIndex++;

        // Parse text lines
        var textLines = new List<string>();
        while (currentIndex < lines.Length && !string.IsNullOrWhiteSpace(lines[currentIndex]))
        {
            // Check if this is a timing line (start of next cue)
            if (TimePattern.IsMatch(lines[currentIndex]) || TimePatternWithHours.IsMatch(lines[currentIndex]))
            {
                break;
            }

            textLines.Add(lines[currentIndex]);
            currentIndex++;
        }

        if (textLines.Count == 0)
        {
            _logger?.LogWarning("Empty text for cue at index {Index}", entryIndex);
            return null;
        }

        var entry = new SubtitleEntry
        {
            Index = entryIndex++,
            StartTime = startTime,
            EndTime = endTime,
            Text = string.Join(Environment.NewLine, textLines)
        };

        // Store cue ID if present
        if (!string.IsNullOrEmpty(cueId))
        {
            entry.Properties["CueId"] = cueId;
        }

        // Store cue settings
        foreach (var setting in cueSettings)
        {
            entry.Properties[setting.Key] = setting.Value;
        }

        return entry;
    }

    /// <summary>
    /// Parse cue settings like position, align, size
    /// </summary>
    private void ParseCueSettings(string settingsText, Dictionary<string, string> settings)
    {
        var parts = settingsText.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in parts)
        {
            var colonIndex = part.IndexOf(':');
            if (colonIndex > 0)
            {
                var key = part.Substring(0, colonIndex);
                var value = part.Substring(colonIndex + 1);
                settings[key] = value;
            }
        }
    }

    /// <summary>
    /// Parse time components from regex match
    /// </summary>
    private TimeSpan ParseTime(Match match, int startGroup)
    {
        var hours = int.Parse(match.Groups[startGroup].Value);
        var minutes = int.Parse(match.Groups[startGroup + 1].Value);
        var seconds = int.Parse(match.Groups[startGroup + 2].Value);
        var milliseconds = int.Parse(match.Groups[startGroup + 3].Value);

        return new TimeSpan(0, hours, minutes, seconds, milliseconds);
    }

    /// <summary>
    /// Write WebVTT subtitle document to file
    /// </summary>
    public override async Task WriteAsync(SubtitleDocument document, string filePath)
    {
        _logger?.LogDebug("Writing VTT file: {FilePath}", filePath);

        var lines = new List<string>();

        // Write header
        var header = "WEBVTT";
        if (document.Metadata.TryGetValue("Description", out var description))
        {
            header += $" - {description}";
        }
        lines.Add(header);
        lines.Add(string.Empty);

        // Write styles if present
        if (document.Metadata.TryGetValue("STYLES", out var styles))
        {
            lines.Add("STYLE");
            lines.Add(styles);
            lines.Add(string.Empty);
        }

        // Write cues
        foreach (var entry in document.Entries)
        {
            // Optional cue identifier
            if (entry.Properties.TryGetValue("CueId", out var cueId))
            {
                lines.Add(cueId);
            }

            // Timing line with settings
            var timingLine = $"{FormatVttTime(entry.StartTime)} --> {FormatVttTime(entry.EndTime)}";

            // Add cue settings
            var settings = entry.Properties
                .Where(p => p.Key != "CueId")
                .Select(p => $"{p.Key}:{p.Value}");

            if (settings.Any())
            {
                timingLine += " " + string.Join(" ", settings);
            }

            lines.Add(timingLine);

            // Text lines
            lines.Add(entry.Text);

            // Empty line separator
            lines.Add(string.Empty);
        }

        // Remove trailing empty line
        if (lines.Count > 0 && string.IsNullOrEmpty(lines[lines.Count - 1]))
        {
            lines.RemoveAt(lines.Count - 1);
        }

        await WriteAllLinesAsync(filePath, lines, document.Encoding);

        _logger?.LogInformation("Wrote {Count} cues to VTT file", document.Entries.Count);
    }

    /// <summary>
    /// Format TimeSpan as VTT time string (HH:MM:SS.mmm)
    /// </summary>
    private string FormatVttTime(TimeSpan time)
    {
        return $"{time.Hours:D2}:{time.Minutes:D2}:{time.Seconds:D2}.{time.Milliseconds:D3}";
    }
}