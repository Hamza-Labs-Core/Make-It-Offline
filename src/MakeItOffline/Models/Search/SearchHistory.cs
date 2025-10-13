using System;

namespace MakeItOffline.Avalonia.Models.Search;

/// <summary>
/// Represents a search query in the user's search history
/// </summary>
public class SearchHistory
{
    /// <summary>
    /// Unique identifier
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// The search query string
    /// </summary>
    public required string Query { get; set; }

    /// <summary>
    /// Number of results returned for this query
    /// </summary>
    public int ResultCount { get; set; }

    /// <summary>
    /// When the search was performed
    /// </summary>
    public DateTime SearchedAt { get; set; }

    /// <summary>
    /// Time taken to execute the search in milliseconds
    /// </summary>
    public int? ExecutionTimeMs { get; set; }

    /// <summary>
    /// Whether the user clicked on any results
    /// </summary>
    public bool HasInteraction { get; set; }
}