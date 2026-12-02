using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Decides which settings match what was typed in the Settings search box.
/// Every word must appear somewhere in the setting's label, description or keywords; case, accents and
/// punctuation do not matter, so "ytdlp", "yt dlp" and "YT-DLP" all find yt-dlp.
/// </summary>
public static class SettingsSearch
{
    public static IReadOnlyList<string> Words(string? query) =>
        (query ?? string.Empty)
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(Simplify)
            .Where(word => word.Length > 0)
            .ToList();

    /// <summary>True when the query is empty or every word of it is in one of the texts.</summary>
    public static bool Matches(string? query, IEnumerable<string?> texts)
    {
        var words = Words(query);
        if (words.Count == 0)
        {
            return true;
        }

        var haystack = string.Join(" ", texts.Where(t => !string.IsNullOrEmpty(t)).Select(t => Simplify(t!)));
        return words.All(word => haystack.Contains(word, StringComparison.Ordinal));
    }

    /// <summary>Lower case letters and digits only, without accents.</summary>
    private static string Simplify(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var character in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(character))
            {
                builder.Append(char.ToLowerInvariant(character));
            }
        }

        return builder.ToString();
    }
}
