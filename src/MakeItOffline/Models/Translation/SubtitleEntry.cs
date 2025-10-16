using System;
using System.Collections.Generic;

namespace MakeItOffline.Models.Translation;

/// <summary>
/// Represents a single subtitle entry with timing and text
/// </summary>
public class SubtitleEntry
{
    /// <summary>
    /// Entry index/number (1-based for most formats)
    /// </summary>
    public int Index { get; set; }

    /// <summary>
    /// Start time of the subtitle
    /// </summary>
    public TimeSpan StartTime { get; set; }

    /// <summary>
    /// End time of the subtitle
    /// </summary>
    public TimeSpan EndTime { get; set; }

    /// <summary>
    /// Subtitle text (may contain multiple lines)
    /// </summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>
    /// Optional style name (for ASS/SSA formats)
    /// </summary>
    public string? Style { get; set; }

    /// <summary>
    /// Additional properties specific to certain formats
    /// </summary>
    public Dictionary<string, string> Properties { get; set; } = new();

    /// <summary>
    /// Duration of this subtitle entry
    /// </summary>
    public TimeSpan Duration => EndTime - StartTime;

    /// <summary>
    /// Check if entry contains actual dialogue (not metadata like [MUSIC])
    /// </summary>
    public bool IsDialogue()
    {
        if (string.IsNullOrWhiteSpace(Text))
            return false;

        var trimmed = Text.Trim();

        // Check for common non-dialogue markers
        if (trimmed.StartsWith('[') && trimmed.EndsWith(']'))
            return false;

        if (trimmed.StartsWith('(') && trimmed.EndsWith(')'))
        {
            // Could still be dialogue like "(whispers) Hello"
            // Only exclude if it's just a single word in parentheses
            var content = trimmed.Substring(1, trimmed.Length - 2);
            if (!content.Contains(' '))
                return false;
        }

        return true;
    }

    /// <summary>
    /// Get text hash for caching purposes
    /// </summary>
    public string GetTextHash()
    {
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var bytes = System.Text.Encoding.UTF8.GetBytes(Text);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToBase64String(hash);
    }

    /// <summary>
    /// Clone this entry
    /// </summary>
    public SubtitleEntry Clone()
    {
        return new SubtitleEntry
        {
            Index = Index,
            StartTime = StartTime,
            EndTime = EndTime,
            Text = Text,
            Style = Style,
            Properties = new Dictionary<string, string>(Properties)
        };
    }

    /// <summary>
    /// String representation for debugging
    /// </summary>
    public override string ToString()
    {
        return $"[{Index}] {StartTime:hh\\:mm\\:ss\\,fff} --> {EndTime:hh\\:mm\\:ss\\,fff}: {Text}";
    }
}