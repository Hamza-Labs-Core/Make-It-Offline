using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace MakeItOffline.Avalonia.Services.Search;

/// <summary>Which part of a video a search word must be found in.</summary>
public enum SearchField
{
    /// <summary>Title, description or uploader.</summary>
    Any,
    Title,
    Description,
    Uploader
}

/// <summary>One word or phrase of a search.</summary>
/// <param name="Text">What was typed, without quotes or field name.</param>
/// <param name="Field">Where it must be found.</param>
/// <param name="IsPhrase">Typed in quotes: the words must be found together, as typed; otherwise it is a word start.</param>
public sealed record SearchTerm(string Text, SearchField Field, bool IsPhrase);

/// <summary>
/// What was typed in the Library search box, read into words that can be searched for with the full-text index or with
/// LIKE. Every word must be found; <c>"exact phrase"</c> keeps words together; <c>-word</c> or <c>NOT word</c> leaves
/// videos out; <c>a OR b</c> needs either; <c>title:</c>, <c>description:</c>, <c>uploader:</c> (or <c>channel:</c>)
/// search one field; <c>tag:</c> needs a tag. Any text is safe: each word is quoted for the index, so no character can
/// make the full-text query fail.
/// </summary>
public sealed class LibrarySearchQuery
{
    private static readonly Dictionary<string, SearchField?> Fields = new(StringComparer.OrdinalIgnoreCase)
    {
        ["title"] = SearchField.Title,
        ["description"] = SearchField.Description,
        ["desc"] = SearchField.Description,
        ["uploader"] = SearchField.Uploader,
        ["channel"] = SearchField.Uploader,
        ["tag"] = null,
        ["tags"] = null
    };

    private readonly List<List<SearchTerm>> _groups = [];
    private readonly List<SearchTerm> _excluded = [];
    private readonly List<string> _tags = [];
    private readonly List<string> _excludedTags = [];

    private LibrarySearchQuery()
    {
    }

    /// <summary>Words that must be found: each group needs one of its words, and all groups are needed.</summary>
    public IReadOnlyList<IReadOnlyList<SearchTerm>> Groups => _groups;

    /// <summary>Words that leave a video out.</summary>
    public IReadOnlyList<SearchTerm> Excluded => _excluded;

    /// <summary>Tags a video must have.</summary>
    public IReadOnlyList<string> Tags => _tags;

    /// <summary>Tags that leave a video out.</summary>
    public IReadOnlyList<string> ExcludedTags => _excludedTags;

    /// <summary>Nothing to search for: every video matches.</summary>
    public bool IsEmpty => _groups.Count == 0 && _excluded.Count == 0 && _tags.Count == 0 && _excludedTags.Count == 0;

    /// <summary>
    /// Chinese and Japanese are written without spaces, so the index cannot find a word inside a sentence; such searches
    /// use LIKE.
    /// </summary>
    public bool NeedsLikeSearch => _groups.SelectMany(g => g).Concat(_excluded).Any(t => t.Text.Any(IsCjk));

    /// <summary>The full-text query that the found videos match, or none when no word must be found.</summary>
    public string? MatchExpression => _groups.Count == 0
        ? null
        : string.Join(" AND ", _groups.Select(g => g.Count == 1 ? Render(g[0]) : "(" + string.Join(" OR ", g.Select(Render)) + ")"));

    /// <summary>The full-text query of the words that leave a video out, or none.</summary>
    public string? ExcludeExpression => _excluded.Count == 0 ? null : string.Join(" OR ", _excluded.Select(Render));

    /// <summary>Reads what was typed. Never fails.</summary>
    public static LibrarySearchQuery Parse(string? text)
    {
        var query = new LibrarySearchQuery();
        if (string.IsNullOrWhiteSpace(text))
        {
            return query;
        }

        // Control characters cannot be part of a word
        var input = new string(text.Select(c => char.IsControl(c) ? ' ' : c).ToArray());
        var position = 0;
        var joinWithOr = false;
        var excludeNext = false;

        while (position < input.Length)
        {
            while (position < input.Length && char.IsWhiteSpace(input[position]))
                position++;
            if (position >= input.Length)
                break;

            var excluded = false;
            if (input[position] == '-' && position + 1 < input.Length && !char.IsWhiteSpace(input[position + 1]))
            {
                excluded = true;
                position++;
            }

            var (hasField, field) = ReadField(input, ref position);
            var (value, isPhrase) = ReadValue(input, ref position);

            if (!excluded && !hasField && !isPhrase)
            {
                switch (value)
                {
                    case "AND":
                        continue;
                    case "OR":
                        joinWithOr = true;
                        continue;
                    case "NOT":
                        excludeNext = true;
                        continue;
                }
            }

            excluded |= excludeNext;
            excludeNext = false;
            var orWithPrevious = joinWithOr;
            joinWithOr = false;

            if (hasField && field == null)
            {
                var tag = value.Trim();
                if (tag.Length > 0)
                    (excluded ? query._excludedTags : query._tags).Add(tag);
                continue;
            }

            if (!value.Any(char.IsLetterOrDigit))
            {
                // Nothing the index could find, such as "-" or "*"
                continue;
            }

            var term = new SearchTerm(value, field ?? SearchField.Any, isPhrase);
            if (excluded)
                query._excluded.Add(term);
            else if (orWithPrevious && query._groups.Count > 0)
                query._groups[^1].Add(term);
            else
                query._groups.Add([term]);
        }

        return query;
    }

    /// <summary>A known field name followed by a colon; unknown names stay part of the word.</summary>
    private static (bool HasField, SearchField? Field) ReadField(string input, ref int position)
    {
        var end = position;
        while (end < input.Length && char.IsAsciiLetter(input[end]))
            end++;

        if (end == position || end >= input.Length || input[end] != ':'
            || !Fields.TryGetValue(input[position..end], out var field))
        {
            return (false, null);
        }

        position = end + 1;
        return (true, field);
    }

    private static (string Value, bool IsPhrase) ReadValue(string input, ref int position)
    {
        if (position < input.Length && input[position] == '"')
        {
            var close = input.IndexOf('"', position + 1);
            var end = close < 0 ? input.Length : close;
            var phrase = input[(position + 1)..end];
            position = close < 0 ? input.Length : close + 1;
            return (phrase.Trim(), true);
        }

        var start = position;
        while (position < input.Length && !char.IsWhiteSpace(input[position]))
            position++;
        return (input[start..position], false);
    }

    private static string Render(SearchTerm term)
    {
        var text = new StringBuilder("\"").Append(term.Text.Replace("\"", "\"\"")).Append('"');
        if (!term.IsPhrase)
            text.Append('*');

        return term.Field switch
        {
            SearchField.Title => "Title : " + text,
            SearchField.Description => "Description : " + text,
            SearchField.Uploader => "Uploader : " + text,
            _ => text.ToString()
        };
    }

    private static bool IsCjk(char c) =>
        c is >= '぀' and <= 'ヿ'   // Hiragana and Katakana
            or >= '㐀' and <= '䶿' // CJK Extension A
            or >= '一' and <= '鿿' // CJK Unified Ideographs
            or >= '豈' and <= '﫿' // CJK Compatibility Ideographs
            or >= 'ｦ' and <= 'ﾟ'; // Halfwidth Katakana
}
