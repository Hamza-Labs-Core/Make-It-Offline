using System;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Models.Search;

/// <summary>
/// Represents a search result with relevance score and optional highlighting
/// </summary>
public class SearchResult
{
    /// <summary>
    /// The matched video
    /// </summary>
    public required Video Video { get; set; }

    /// <summary>
    /// Relevance score (BM25 ranking)
    /// Higher scores indicate better matches
    /// </summary>
    public double Score { get; set; }

    /// <summary>
    /// Title with search terms highlighted (HTML markup)
    /// Only populated when highlighting is enabled
    /// </summary>
    public string? HighlightedTitle { get; set; }

    /// <summary>
    /// Description snippet with search terms highlighted (HTML markup)
    /// Only populated when highlighting is enabled
    /// </summary>
    public string? HighlightedDescription { get; set; }

    /// <summary>
    /// Indicates which fields matched the query
    /// </summary>
    public SearchMatchedFields MatchedFields { get; set; }
}

/// <summary>
/// Flags indicating which fields matched the search query
/// </summary>
[Flags]
public enum SearchMatchedFields
{
    None = 0,
    Title = 1,
    Description = 2,
    Uploader = 4,
    Tags = 8,
    All = Title | Description | Uploader | Tags
}