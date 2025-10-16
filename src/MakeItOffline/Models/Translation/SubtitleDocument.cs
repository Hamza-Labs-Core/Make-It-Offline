using System;
using System.Collections.Generic;
using System.Linq;

namespace MakeItOffline.Models.Translation;

/// <summary>
/// Represents a parsed subtitle document with entries and metadata
/// </summary>
public class SubtitleDocument
{
    /// <summary>
    /// Subtitle format (srt, vtt, ass, etc.)
    /// </summary>
    public string Format { get; set; } = string.Empty;

    /// <summary>
    /// File encoding (UTF-8, UTF-16, etc.)
    /// </summary>
    public string? Encoding { get; set; }

    /// <summary>
    /// List of subtitle entries
    /// </summary>
    public List<SubtitleEntry> Entries { get; set; } = new();

    /// <summary>
    /// Additional metadata (for VTT headers, ASS styles, etc.)
    /// </summary>
    public Dictionary<string, string> Metadata { get; set; } = new();

    /// <summary>
    /// Original file path (if loaded from file)
    /// </summary>
    public string? FilePath { get; set; }

    /// <summary>
    /// Detected or specified source language
    /// </summary>
    public string? SourceLanguage { get; set; }

    /// <summary>
    /// Get total character count of all entries
    /// </summary>
    public int GetTotalCharacterCount()
    {
        return Entries.Sum(e => e.Text.Length);
    }

    /// <summary>
    /// Get unique text entries for deduplication
    /// </summary>
    public IEnumerable<string> GetUniqueTexts()
    {
        return Entries.Select(e => e.Text).Distinct();
    }

    /// <summary>
    /// Get entries that contain dialogue (exclude non-dialogue like [MUSIC])
    /// </summary>
    public IEnumerable<SubtitleEntry> GetDialogueEntries()
    {
        return Entries.Where(e => e.IsDialogue());
    }

    /// <summary>
    /// Get total duration of the subtitle file
    /// </summary>
    public TimeSpan GetTotalDuration()
    {
        if (Entries.Count == 0)
            return TimeSpan.Zero;

        return Entries.Max(e => e.EndTime);
    }

    /// <summary>
    /// Get statistics about the document
    /// </summary>
    public SubtitleStatistics GetStatistics()
    {
        return new SubtitleStatistics
        {
            TotalEntries = Entries.Count,
            DialogueEntries = Entries.Count(e => e.IsDialogue()),
            NonDialogueEntries = Entries.Count(e => !e.IsDialogue()),
            TotalCharacters = GetTotalCharacterCount(),
            UniqueTexts = GetUniqueTexts().Count(),
            TotalDuration = GetTotalDuration(),
            AverageEntryDuration = Entries.Any()
                ? TimeSpan.FromMilliseconds(Entries.Average(e => e.Duration.TotalMilliseconds))
                : TimeSpan.Zero
        };
    }

    /// <summary>
    /// Clone this document
    /// </summary>
    public SubtitleDocument Clone()
    {
        return new SubtitleDocument
        {
            Format = Format,
            Encoding = Encoding,
            Entries = Entries.Select(e => e.Clone()).ToList(),
            Metadata = new Dictionary<string, string>(Metadata),
            FilePath = FilePath,
            SourceLanguage = SourceLanguage
        };
    }

    /// <summary>
    /// Validate document structure
    /// </summary>
    public List<string> Validate()
    {
        var errors = new List<string>();

        if (string.IsNullOrEmpty(Format))
            errors.Add("Format is not specified");

        if (Entries.Count == 0)
            errors.Add("No subtitle entries found");

        // Check for overlapping entries
        for (int i = 1; i < Entries.Count; i++)
        {
            if (Entries[i].StartTime < Entries[i - 1].EndTime)
            {
                errors.Add($"Entry {Entries[i].Index} overlaps with entry {Entries[i - 1].Index}");
            }
        }

        // Check for invalid timings
        foreach (var entry in Entries)
        {
            if (entry.StartTime >= entry.EndTime)
            {
                errors.Add($"Entry {entry.Index} has invalid timing (start >= end)");
            }

            if (entry.StartTime < TimeSpan.Zero)
            {
                errors.Add($"Entry {entry.Index} has negative start time");
            }
        }

        return errors;
    }
}

/// <summary>
/// Statistics about a subtitle document
/// </summary>
public class SubtitleStatistics
{
    public int TotalEntries { get; set; }
    public int DialogueEntries { get; set; }
    public int NonDialogueEntries { get; set; }
    public int TotalCharacters { get; set; }
    public int UniqueTexts { get; set; }
    public TimeSpan TotalDuration { get; set; }
    public TimeSpan AverageEntryDuration { get; set; }
}