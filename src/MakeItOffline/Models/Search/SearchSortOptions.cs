namespace MakeItOffline.Avalonia.Models.Search;

/// <summary>
/// Options for sorting search results
/// </summary>
public class SearchSortOptions
{
    /// <summary>
    /// Field to sort by
    /// </summary>
    public SearchSortField SortBy { get; set; } = SearchSortField.Relevance;

    /// <summary>
    /// Sort in descending order (true) or ascending order (false)
    /// </summary>
    public bool Descending { get; set; } = true;
}

/// <summary>
/// Fields available for sorting search results
/// </summary>
public enum SearchSortField
{
    /// <summary>
    /// Sort by relevance score (BM25 ranking)
    /// </summary>
    Relevance,

    /// <summary>
    /// Sort by upload date or creation date
    /// </summary>
    Date,

    /// <summary>
    /// Sort by video title alphabetically
    /// </summary>
    Title,

    /// <summary>
    /// Sort by video duration
    /// </summary>
    Duration,

    /// <summary>
    /// Sort by file size
    /// </summary>
    FileSize,

    /// <summary>
    /// Sort by view count
    /// </summary>
    ViewCount,

    /// <summary>
    /// Sort by download status
    /// </summary>
    Status,

    /// <summary>
    /// Sort by channel/uploader name
    /// </summary>
    Channel
}