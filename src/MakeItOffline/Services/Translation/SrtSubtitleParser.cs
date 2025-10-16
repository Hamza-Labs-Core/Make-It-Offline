using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using MakeItOffline.Models.Translation;

namespace MakeItOffline.Services.Translation;

/// <summary>
/// Parser for SubRip (SRT) subtitle format
/// </summary>
public class SrtSubtitleParser : SubtitleParserBase
{
    private static readonly Regex TimePattern = new(
        @"(\d{1,2}):(\d{2}):(\d{2})[,.](\d{3})\s*-->\s*(\d{1,2}):(\d{2}):(\d{2})[,.](\d{3})",
        RegexOptions.Compiled);

    protected override string SupportedFormat => "srt";

    public SrtSubtitleParser(ILogger<SrtSubtitleParser>? logger = null) : base(logger)
    {
    }

    /// <summary>
    /// Parse SRT subtitle file
    /// </summary>
    public override async Task<SubtitleDocument> ParseAsync(string filePath)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException($"Subtitle file not found: {filePath}");

        _logger?.LogDebug("Parsing SRT file: {FilePath}", filePath);

        var lines = await ReadAllLinesAsync(filePath);
        var document = new SubtitleDocument
        {
            Format = "srt",
            FilePath = filePath,
            Encoding = (await DetectEncodingAsync(filePath)).WebName
        };

        var entries = new List<SubtitleEntry>();
        var i = 0;

        while (i < lines.Length)
        {
            // Skip empty lines
            while (i < lines.Length && string.IsNullOrWhiteSpace(lines[i]))
                i++;

            if (i >= lines.Length)
                break;

            // Try to parse entry
            var entry = ParseEntry(lines, ref i);
            if (entry != null)
            {
                entries.Add(entry);
            }
            else
            {
                // Skip to next potential entry
                i++;
            }
        }

        document.Entries = entries;

        // Reindex entries to ensure sequential numbering
        for (int j = 0; j < document.Entries.Count; j++)
        {
            document.Entries[j].Index = j + 1;
        }

        _logger?.LogInformation("Parsed {Count} entries from SRT file", document.Entries.Count);

        var errors = document.Validate();
        if (errors.Count > 0)
        {
            _logger?.LogWarning("SRT validation warnings: {Errors}", string.Join("; ", errors));
        }

        return document;
    }

    /// <summary>
    /// Parse a single SRT entry
    /// </summary>
    private SubtitleEntry? ParseEntry(string[] lines, ref int currentIndex)
    {
        // Parse index (some SRT files might have non-sequential numbering)
        if (!int.TryParse(lines[currentIndex].Trim(), out var index))
        {
            // Try to recover by looking for timing line
            var timingIndex = FindNextTimingLine(lines, currentIndex);
            if (timingIndex == -1)
                return null;

            currentIndex = timingIndex;
            index = 1; // Default index
        }
        else
        {
            currentIndex++;
        }

        // Parse timing line
        if (currentIndex >= lines.Length)
            return null;

        var timeMatch = TimePattern.Match(lines[currentIndex]);
        if (!timeMatch.Success)
        {
            _logger?.LogWarning("Invalid timing line at index {Index}: {Line}",
                currentIndex, lines[currentIndex]);
            return null;
        }

        var startTime = ParseTime(timeMatch, 1);
        var endTime = ParseTime(timeMatch, 5);

        currentIndex++;

        // Parse text lines (can be multiple)
        var textLines = new List<string>();
        while (currentIndex < lines.Length && !string.IsNullOrWhiteSpace(lines[currentIndex]))
        {
            // Check if this line is the start of a new entry (number)
            if (int.TryParse(lines[currentIndex].Trim(), out _))
            {
                // This is the next entry, back up
                break;
            }

            // Check if this line is a timing line
            if (TimePattern.IsMatch(lines[currentIndex]))
            {
                // This is the next entry's timing, back up
                break;
            }

            textLines.Add(lines[currentIndex]);
            currentIndex++;
        }

        if (textLines.Count == 0)
        {
            _logger?.LogWarning("Empty text for entry at index {Index}", index);
            return null;
        }

        return new SubtitleEntry
        {
            Index = index,
            StartTime = startTime,
            EndTime = endTime,
            Text = string.Join(Environment.NewLine, textLines)
        };
    }

    /// <summary>
    /// Find the next timing line in the array
    /// </summary>
    private int FindNextTimingLine(string[] lines, int startIndex)
    {
        for (int i = startIndex; i < lines.Length; i++)
        {
            if (TimePattern.IsMatch(lines[i]))
                return i;
        }
        return -1;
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
    /// Write SRT subtitle document to file
    /// </summary>
    public override async Task WriteAsync(SubtitleDocument document, string filePath)
    {
        _logger?.LogDebug("Writing SRT file: {FilePath}", filePath);

        var lines = new List<string>();

        foreach (var entry in document.Entries)
        {
            // Entry index
            lines.Add(entry.Index.ToString());

            // Timing line
            lines.Add($"{FormatTimeString(entry.StartTime)} --> {FormatTimeString(entry.EndTime)}");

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

        _logger?.LogInformation("Wrote {Count} entries to SRT file", document.Entries.Count);
    }
}