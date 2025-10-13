using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace MakeItOffline.Avalonia.Services.Search;

/// <summary>
/// Parses search queries with advanced syntax into FTS5-compatible queries
/// </summary>
public class SearchQueryParser
{
    private static readonly Regex PhraseRegex = new Regex(@"""([^""]+)""", RegexOptions.Compiled);
    private static readonly Regex FieldSearchRegex = new Regex(@"(\w+):([^\s""]+|""[^""]+"")", RegexOptions.Compiled);
    private static readonly Regex NotOperatorRegex = new Regex(@"\bNOT\s+(\S+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>
    /// Parse a user query into an FTS5-compatible query string
    /// </summary>
    public string ParseQuery(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return "*";
        }

        query = query.Trim();

        var parsedQuery = new StringBuilder();
        var processedIndices = new HashSet<int>();

        var fieldMatches = FieldSearchRegex.Matches(query);
        if (fieldMatches.Count > 0)
        {
            var nonFieldParts = new List<string>();
            var lastIndex = 0;

            foreach (Match match in fieldMatches)
            {
                if (match.Index > lastIndex)
                {
                    nonFieldParts.Add(query.Substring(lastIndex, match.Index - lastIndex).Trim());
                }

                var field = match.Groups[1].Value.ToLower();
                var value = match.Groups[2].Value.Trim('"');

                var ftsField = MapFieldToFtsColumn(field);
                if (ftsField != null)
                {
                    if (parsedQuery.Length > 0) parsedQuery.Append(" AND ");
                    parsedQuery.Append($"{ftsField}:{EscapeFtsQuery(value)}");
                }

                lastIndex = match.Index + match.Length;
            }

            if (lastIndex < query.Length)
            {
                nonFieldParts.Add(query.Substring(lastIndex).Trim());
            }

            var nonFieldQuery = string.Join(" ", nonFieldParts.Where(p => !string.IsNullOrWhiteSpace(p)));
            if (!string.IsNullOrWhiteSpace(nonFieldQuery))
            {
                var processedNonFieldQuery = ProcessGeneralQuery(nonFieldQuery);
                if (parsedQuery.Length > 0) parsedQuery.Append(" AND ");
                parsedQuery.Append(processedNonFieldQuery);
            }
        }
        else
        {
            parsedQuery.Append(ProcessGeneralQuery(query));
        }

        var result = parsedQuery.ToString();
        return string.IsNullOrWhiteSpace(result) ? "*" : result;
    }

    /// <summary>
    /// Process general query (non-field-specific)
    /// </summary>
    private string ProcessGeneralQuery(string query)
    {
        var result = new StringBuilder();

        var phrases = PhraseRegex.Matches(query);
        var phraseTexts = new List<string>();
        foreach (Match phrase in phrases)
        {
            phraseTexts.Add(phrase.Value);
        }

        var nonPhraseQuery = PhraseRegex.Replace(query, "");

        if (!string.IsNullOrWhiteSpace(nonPhraseQuery))
        {
            nonPhraseQuery = nonPhraseQuery.Replace(" AND ", " ", StringComparison.OrdinalIgnoreCase);
            nonPhraseQuery = nonPhraseQuery.Replace(" OR ", " ", StringComparison.OrdinalIgnoreCase);

            var hasExplicitOperators = query.Contains(" AND ", StringComparison.OrdinalIgnoreCase) ||
                                       query.Contains(" OR ", StringComparison.OrdinalIgnoreCase) ||
                                       query.Contains(" NOT ", StringComparison.OrdinalIgnoreCase);

            if (hasExplicitOperators)
            {
                result.Append(ProcessQueryWithOperators(query));
            }
            else
            {
                var terms = nonPhraseQuery.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                    .Where(t => !string.IsNullOrWhiteSpace(t) && t.Length > 1)
                    .Select(EscapeFtsQuery);

                result.Append(string.Join(" OR ", terms));
            }
        }

        foreach (var phrase in phraseTexts)
        {
            if (result.Length > 0) result.Append(" AND ");
            result.Append(phrase);
        }

        return result.ToString();
    }

    /// <summary>
    /// Process query with explicit boolean operators
    /// </summary>
    private string ProcessQueryWithOperators(string query)
    {
        query = Regex.Replace(query, @"\bAND\b", "AND", RegexOptions.IgnoreCase);
        query = Regex.Replace(query, @"\bOR\b", "OR", RegexOptions.IgnoreCase);

        var notMatches = NotOperatorRegex.Matches(query);
        foreach (Match match in notMatches)
        {
            var term = match.Groups[1].Value;
            query = query.Replace(match.Value, $"NOT {EscapeFtsQuery(term)}");
        }

        var terms = query.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var result = new StringBuilder();

        for (int i = 0; i < terms.Length; i++)
        {
            var term = terms[i];

            if (term.Equals("AND", StringComparison.OrdinalIgnoreCase) ||
                term.Equals("OR", StringComparison.OrdinalIgnoreCase) ||
                term.Equals("NOT", StringComparison.OrdinalIgnoreCase))
            {
                result.Append($" {term.ToUpper()} ");
            }
            else if (term.StartsWith("\"") && term.EndsWith("\""))
            {
                result.Append(term);
            }
            else
            {
                result.Append(EscapeFtsQuery(term));
            }
        }

        return result.ToString().Trim();
    }

    /// <summary>
    /// Map user-friendly field names to FTS5 column names
    /// </summary>
    private string? MapFieldToFtsColumn(string field)
    {
        return field.ToLower() switch
        {
            "title" => "title",
            "description" => "description",
            "desc" => "description",
            "channel" => "uploader",
            "uploader" => "uploader",
            "tag" => "tags",
            "tags" => "tags",
            _ => null
        };
    }

    /// <summary>
    /// Escape special FTS5 characters in a query term
    /// </summary>
    private string EscapeFtsQuery(string term)
    {
        if (string.IsNullOrWhiteSpace(term))
        {
            return "";
        }

        if (term.StartsWith("\"") && term.EndsWith("\""))
        {
            return term;
        }

        term = term.Replace("\"", "");

        return term;
    }

    /// <summary>
    /// Extract field-specific filters from query
    /// </summary>
    public Dictionary<string, string> ExtractFieldFilters(string query)
    {
        var filters = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var matches = FieldSearchRegex.Matches(query);

        foreach (Match match in matches)
        {
            var field = match.Groups[1].Value;
            var value = match.Groups[2].Value.Trim('"');
            filters[field] = value;
        }

        return filters;
    }

    /// <summary>
    /// Remove field-specific syntax from query, leaving only general search terms
    /// </summary>
    public string RemoveFieldSyntax(string query)
    {
        return FieldSearchRegex.Replace(query, "").Trim();
    }
}