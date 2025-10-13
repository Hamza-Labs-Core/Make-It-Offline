using System.Collections.Generic;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models.Search;

namespace MakeItOffline.Avalonia.Services.Search;

/// <summary>
/// Service interface for full-text search functionality
/// </summary>
public interface ISearchService
{
    /// <summary>
    /// Search videos using full-text search with optional filters and sorting
    /// </summary>
    Task<IEnumerable<SearchResult>> SearchAsync(
        string query,
        SearchFilters? filters = null,
        SearchSortOptions? sortOptions = null,
        bool highlightResults = false);

    /// <summary>
    /// Get search suggestions based on partial query
    /// </summary>
    Task<IEnumerable<string>> GetSuggestionsAsync(string partialQuery, int maxSuggestions = 10);

    /// <summary>
    /// Save a search query for quick access
    /// </summary>
    Task SaveSearchAsync(string query, SearchFilters? filters = null, string? name = null);

    /// <summary>
    /// Get all saved searches
    /// </summary>
    Task<IEnumerable<SavedSearch>> GetSavedSearchesAsync();

    /// <summary>
    /// Delete a saved search
    /// </summary>
    Task DeleteSavedSearchAsync(int savedSearchId);

    /// <summary>
    /// Record a search in history
    /// </summary>
    Task RecordSearchHistoryAsync(string query, int resultCount = 0, int? executionTimeMs = null);

    /// <summary>
    /// Get recent search history
    /// </summary>
    Task<IEnumerable<SearchHistory>> GetSearchHistoryAsync(int count = 20);

    /// <summary>
    /// Clear search history
    /// </summary>
    Task ClearSearchHistoryAsync();

    /// <summary>
    /// Rebuild the FTS5 search index
    /// </summary>
    Task RebuildSearchIndexAsync();
}