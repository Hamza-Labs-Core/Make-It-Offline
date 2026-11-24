using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Models.Search;
using DownloadStatus = MakeItOffline.Avalonia.Models.Data.DownloadStatus;

namespace MakeItOffline.Avalonia.Services.Search;

/// <summary>
/// Service for full-text search functionality using SQLite FTS5
/// </summary>
public class SearchService : ISearchService
{
    private readonly MakeItOfflineDbContext _context;
    private readonly ILogger<SearchService> _logger;
    private readonly SearchQueryParser _queryParser;

    public SearchService(MakeItOfflineDbContext context, ILogger<SearchService> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _queryParser = new SearchQueryParser();
    }

    /// <summary>
    /// Search videos using full-text search with optional filters and sorting
    /// </summary>
    public async Task<IEnumerable<SearchResult>> SearchAsync(
        string query,
        SearchFilters? filters = null,
        SearchSortOptions? sortOptions = null,
        bool highlightResults = false)
    {
        _logger.LogDebug("Starting search with query: {Query}", query);
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            var isEmptyQuery = string.IsNullOrWhiteSpace(query);
            IQueryable<Video> videosQuery;

            if (isEmptyQuery)
            {
                _logger.LogDebug("Empty query - returning all videos with filters");
                videosQuery = _context.Videos.Include(v => v.Tags);
            }
            else
            {
                var ftsQuery = _queryParser.ParseQuery(query);
                _logger.LogDebug("Parsed FTS query: {FtsQuery}", ftsQuery);

                var videoIds = await ExecuteFtsSearchAsync(ftsQuery);
                _logger.LogDebug("FTS search returned {Count} video IDs", videoIds.Count);

                if (!videoIds.Any())
                {
                    return Enumerable.Empty<SearchResult>();
                }

                videosQuery = _context.Videos
                    .Include(v => v.Tags)
                    .Where(v => videoIds.Contains(v.Id));
            }

            videosQuery = ApplyFilters(videosQuery, filters);

            var videos = await videosQuery.ToListAsync();

            // Apply TimeSpan duration filters in memory (EF Core SQLite cannot translate TimeSpan comparisons)
            if (filters?.MinDuration.HasValue == true)
            {
                videos = videos.Where(v => v.Duration.HasValue && v.Duration.Value >= filters.MinDuration.Value).ToList();
            }
            if (filters?.MaxDuration.HasValue == true)
            {
                videos = videos.Where(v => v.Duration.HasValue && v.Duration.Value <= filters.MaxDuration.Value).ToList();
            }

            _logger.LogDebug("Retrieved {Count} videos after filtering", videos.Count);

            var results = videos.Select(v => new SearchResult
            {
                Video = v,
                Score = isEmptyQuery ? 0 : CalculateRelevanceScore(v, query),
                MatchedFields = DetermineMatchedFields(v, query)
            }).ToList();

            if (highlightResults && !isEmptyQuery)
            {
                foreach (var result in results)
                {
                    ApplyHighlighting(result, query);
                }
            }

            results = ApplySorting(results, sortOptions ?? new SearchSortOptions()).ToList();

            stopwatch.Stop();
            _logger.LogInformation("Search completed in {ElapsedMs}ms, returned {ResultCount} results",
                stopwatch.ElapsedMilliseconds, results.Count);

            return results;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error performing search with query: {Query}", query);
            throw;
        }
    }

    /// <summary>
    /// Execute FTS5 search and return matching video IDs
    /// </summary>
    private async Task<List<int>> ExecuteFtsSearchAsync(string ftsQuery)
    {
        try
        {
            var sql = @"
                SELECT video_id, bm25(videos_fts) as score
                FROM videos_fts
                WHERE videos_fts MATCH {0}
                ORDER BY score
                LIMIT 1000";

            var results = await _context.Database
                .SqlQueryRaw<FtsSearchResult>(sql, ftsQuery)
                .ToListAsync();

            return results.Select(r => r.VideoId).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "FTS search failed, falling back to LIKE search");
            return await FallbackLikeSearchAsync(ftsQuery);
        }
    }

    /// <summary>
    /// Fallback search using LIKE if FTS fails
    /// </summary>
    private async Task<List<int>> FallbackLikeSearchAsync(string query)
    {
        var trimmed = query.Trim();

        // Handle field-specific syntax (e.g., "uploader:TechGuru", "channel:TechGuru", "title:Python")
        var colonIndex = trimmed.IndexOf(':');
        if (colonIndex > 0 && !trimmed.StartsWith("\""))
        {
            var field = trimmed[..colonIndex].Trim().ToLowerInvariant();
            var value = trimmed[(colonIndex + 1)..].Trim().Trim('"');
            var fieldPattern = $"%{value}%";

            if (field is "channel" or "uploader")
            {
                return await _context.Videos
                    .Where(v => EF.Functions.Like(v.Uploader ?? "", fieldPattern))
                    .Select(v => v.Id)
                    .Take(1000)
                    .ToListAsync();
            }
            if (field == "title")
            {
                return await _context.Videos
                    .Where(v => EF.Functions.Like(v.Title, fieldPattern))
                    .Select(v => v.Id)
                    .Take(1000)
                    .ToListAsync();
            }
            if (field == "description")
            {
                return await _context.Videos
                    .Where(v => EF.Functions.Like(v.Description ?? "", fieldPattern))
                    .Select(v => v.Id)
                    .Take(1000)
                    .ToListAsync();
            }
            if (field is "tag" or "tags")
            {
                return await _context.Videos
                    .Where(v => v.Tags.Any(t => EF.Functions.Like(t.Name, fieldPattern)))
                    .Select(v => v.Id)
                    .Take(1000)
                    .ToListAsync();
            }
        }

        // Strip outer quotes for phrase searches (e.g., "\"C# programming\"")
        if (trimmed.Length >= 2 && trimmed.StartsWith("\"") && trimmed.EndsWith("\""))
        {
            trimmed = trimmed[1..^1];
        }

        var searchTerm = $"%{trimmed}%";
        return await _context.Videos
            .Where(v => EF.Functions.Like(v.Title, searchTerm) ||
                       EF.Functions.Like(v.Description ?? "", searchTerm) ||
                       EF.Functions.Like(v.Uploader ?? "", searchTerm))
            .Select(v => v.Id)
            .Take(1000)
            .ToListAsync();
    }

    /// <summary>
    /// Calculate relevance score using BM25-like algorithm
    /// </summary>
    private double CalculateRelevanceScore(Video video, string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return 0;
        }

        var searchTerms = query.ToLower()
            .Split(new[] { ' ', ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t.Length > 2)
            .ToList();

        if (!searchTerms.Any())
        {
            return 0;
        }

        double score = 0;

        var title = video.Title.ToLower();
        var description = (video.Description ?? "").ToLower();
        var uploader = (video.Uploader ?? "").ToLower();

        foreach (var term in searchTerms)
        {
            if (title.Contains(term))
            {
                score += title == term ? 100 : 10;
                var exactWordMatch = System.Text.RegularExpressions.Regex.IsMatch(
                    title, $@"\b{System.Text.RegularExpressions.Regex.Escape(term)}\b");
                if (exactWordMatch) score += 5;
            }

            if (description.Contains(term))
            {
                score += 2;
            }

            if (uploader.Contains(term))
            {
                score += 5;
            }

            foreach (var tag in video.Tags)
            {
                if (tag.Name.ToLower().Contains(term))
                {
                    score += 8;
                }
            }
        }

        return score;
    }

    /// <summary>
    /// Determine which fields matched the query
    /// </summary>
    private SearchMatchedFields DetermineMatchedFields(Video video, string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return SearchMatchedFields.None;
        }

        var fields = SearchMatchedFields.None;
        var queryLower = query.ToLower();
        var terms = queryLower.Split(new[] { ' ', ',', ';' }, StringSplitOptions.RemoveEmptyEntries);

        foreach (var term in terms)
        {
            if (video.Title.Contains(term, StringComparison.OrdinalIgnoreCase))
            {
                fields |= SearchMatchedFields.Title;
            }

            if (video.Description?.Contains(term, StringComparison.OrdinalIgnoreCase) == true)
            {
                fields |= SearchMatchedFields.Description;
            }

            if (video.Uploader?.Contains(term, StringComparison.OrdinalIgnoreCase) == true)
            {
                fields |= SearchMatchedFields.Uploader;
            }

            if (video.Tags.Any(t => t.Name.Contains(term, StringComparison.OrdinalIgnoreCase)))
            {
                fields |= SearchMatchedFields.Tags;
            }
        }

        return fields;
    }

    /// <summary>
    /// Apply highlighting to search results
    /// </summary>
    private void ApplyHighlighting(SearchResult result, string query)
    {
        var terms = query.ToLower()
            .Split(new[] { ' ', ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t.Length > 1)
            .ToList();

        result.HighlightedTitle = HighlightText(result.Video.Title, terms);

        if (!string.IsNullOrEmpty(result.Video.Description))
        {
            result.HighlightedDescription = HighlightText(
                TruncateDescription(result.Video.Description, 200),
                terms);
        }
    }

    /// <summary>
    /// Highlight search terms in text
    /// </summary>
    private string HighlightText(string text, List<string> terms)
    {
        foreach (var term in terms)
        {
            var regex = new System.Text.RegularExpressions.Regex(
                $@"\b({System.Text.RegularExpressions.Regex.Escape(term)})\b",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            text = regex.Replace(text, "<mark>$1</mark>");
        }

        return text;
    }

    /// <summary>
    /// Truncate description to specified length
    /// </summary>
    private string TruncateDescription(string description, int maxLength)
    {
        if (description.Length <= maxLength)
        {
            return description;
        }

        var truncated = description.Substring(0, maxLength);
        var lastSpace = truncated.LastIndexOf(' ');
        if (lastSpace > 0)
        {
            truncated = truncated.Substring(0, lastSpace);
        }

        return truncated + "...";
    }

    /// <summary>
    /// Apply filters to video query
    /// </summary>
    private IQueryable<Video> ApplyFilters(IQueryable<Video> query, SearchFilters? filters)
    {
        if (filters == null)
        {
            return query;
        }

        if (filters.StartDate.HasValue)
        {
            query = query.Where(v => v.UploadDate >= filters.StartDate.Value ||
                                     v.CreatedAt >= filters.StartDate.Value);
        }

        if (filters.EndDate.HasValue)
        {
            query = query.Where(v => v.UploadDate <= filters.EndDate.Value ||
                                     v.CreatedAt <= filters.EndDate.Value);
        }

        // Note: MinDuration and MaxDuration are applied in memory after ToListAsync()
        // because EF Core SQLite cannot translate TimeSpan >= / <= comparisons to SQL.

        if (filters.MinFileSize.HasValue)
        {
            query = query.Where(v => v.FileSizeBytes >= filters.MinFileSize.Value);
        }

        if (filters.MaxFileSize.HasValue)
        {
            query = query.Where(v => v.FileSizeBytes <= filters.MaxFileSize.Value);
        }

        if (filters.Statuses != null && filters.Statuses.Any())
        {
            // Create a list to hold converted status values for SQL translation
            var statusList = filters.Statuses.Select(s => (int)s).ToList();
            query = query.Where(v => statusList.Contains((int)v.Status));
        }

        if (filters.ChannelIds != null && filters.ChannelIds.Any())
        {
            var channelList = filters.ChannelIds.ToList();
            query = query.Where(v => v.ChannelId.HasValue && channelList.Contains(v.ChannelId.Value));
        }

        if (filters.Tags != null && filters.Tags.Any())
        {
            var tagList = filters.Tags.ToList();
            foreach (var tag in tagList)
            {
                var tagName = tag;
                query = query.Where(v => v.Tags.Any(t => t.Name == tagName));
            }
        }

        if (!string.IsNullOrWhiteSpace(filters.Quality))
        {
            query = query.Where(v => v.Quality == filters.Quality);
        }

        if (!string.IsNullOrWhiteSpace(filters.Format))
        {
            query = query.Where(v => v.Format == filters.Format);
        }

        if (filters.HasFile.HasValue)
        {
            if (filters.HasFile.Value)
            {
                query = query.Where(v => v.FilePath != null);
            }
            else
            {
                query = query.Where(v => v.FilePath == null);
            }
        }

        return query;
    }

    /// <summary>
    /// Apply sorting to search results
    /// </summary>
    private IEnumerable<SearchResult> ApplySorting(List<SearchResult> results, SearchSortOptions sortOptions)
    {
        IOrderedEnumerable<SearchResult> sorted = sortOptions.SortBy switch
        {
            SearchSortField.Relevance => sortOptions.Descending
                ? results.OrderByDescending(r => r.Score)
                : results.OrderBy(r => r.Score),

            SearchSortField.Date => sortOptions.Descending
                ? results.OrderByDescending(r => r.Video.UploadDate ?? r.Video.CreatedAt)
                : results.OrderBy(r => r.Video.UploadDate ?? r.Video.CreatedAt),

            SearchSortField.Title => sortOptions.Descending
                ? results.OrderByDescending(r => r.Video.Title)
                : results.OrderBy(r => r.Video.Title),

            SearchSortField.Duration => sortOptions.Descending
                ? results.OrderByDescending(r => r.Video.Duration ?? TimeSpan.Zero)
                : results.OrderBy(r => r.Video.Duration ?? TimeSpan.Zero),

            SearchSortField.FileSize => sortOptions.Descending
                ? results.OrderByDescending(r => r.Video.FileSizeBytes ?? 0)
                : results.OrderBy(r => r.Video.FileSizeBytes ?? 0),

            SearchSortField.ViewCount => sortOptions.Descending
                ? results.OrderByDescending(r => r.Video.ViewCount ?? 0)
                : results.OrderBy(r => r.Video.ViewCount ?? 0),

            SearchSortField.Status => sortOptions.Descending
                ? results.OrderByDescending(r => r.Video.Status)
                : results.OrderBy(r => r.Video.Status),

            SearchSortField.Channel => sortOptions.Descending
                ? results.OrderByDescending(r => r.Video.Uploader ?? "")
                : results.OrderBy(r => r.Video.Uploader ?? ""),

            _ => results.OrderByDescending(r => r.Score)
        };

        return sorted;
    }

    /// <summary>
    /// Get search suggestions based on partial query
    /// </summary>
    public async Task<IEnumerable<string>> GetSuggestionsAsync(string partialQuery, int maxSuggestions = 10)
    {
        if (string.IsNullOrWhiteSpace(partialQuery) || partialQuery.Length < 2)
        {
            return Enumerable.Empty<string>();
        }

        _logger.LogDebug("Getting suggestions for: {PartialQuery}", partialQuery);

        try
        {
            var searchTerm = $"{partialQuery}%";

            var titleSuggestions = await _context.Videos
                .Where(v => EF.Functions.Like(v.Title, searchTerm))
                .Select(v => v.Title)
                .Distinct()
                .Take(maxSuggestions)
                .ToListAsync();

            var tagSuggestions = await _context.Tags
                .Where(t => EF.Functions.Like(t.Name, searchTerm))
                .Select(t => t.Name)
                .Distinct()
                .Take(maxSuggestions)
                .ToListAsync();

            var historySuggestions = await _context.SearchHistories
                .Where(h => EF.Functions.Like(h.Query, searchTerm))
                .OrderByDescending(h => h.SearchedAt)
                .Select(h => h.Query)
                .Distinct()
                .Take(maxSuggestions / 2)
                .ToListAsync();

            var combined = historySuggestions
                .Concat(tagSuggestions)
                .Concat(titleSuggestions)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(maxSuggestions)
                .ToList();

            _logger.LogDebug("Returned {Count} suggestions", combined.Count);
            return combined;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting suggestions for: {PartialQuery}", partialQuery);
            return Enumerable.Empty<string>();
        }
    }

    /// <summary>
    /// Save a search query for quick access
    /// </summary>
    public async Task SaveSearchAsync(string query, SearchFilters? filters = null, string? name = null)
    {
        _logger.LogDebug("Saving search: {Query}", query);

        try
        {
            var savedSearch = new SavedSearch
            {
                Query = query,
                Name = name,
                FiltersJson = filters != null ? JsonSerializer.Serialize(filters) : null,
                CreatedAt = DateTime.UtcNow,
                UseCount = 0
            };

            _context.SavedSearches.Add(savedSearch);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Saved search: {Name}", name ?? query);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving search: {Query}", query);
            throw;
        }
    }

    /// <summary>
    /// Get all saved searches
    /// </summary>
    public async Task<IEnumerable<SavedSearch>> GetSavedSearchesAsync()
    {
        return await _context.SavedSearches
            .OrderByDescending(s => s.IsFavorite)
            .ThenByDescending(s => s.LastUsedAt ?? s.CreatedAt)
            .ToListAsync();
    }

    /// <summary>
    /// Delete a saved search
    /// </summary>
    public async Task DeleteSavedSearchAsync(int savedSearchId)
    {
        var savedSearch = await _context.SavedSearches.FindAsync(savedSearchId);
        if (savedSearch != null)
        {
            _context.SavedSearches.Remove(savedSearch);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Deleted saved search: {Id}", savedSearchId);
        }
    }

    /// <summary>
    /// Record a search in history
    /// </summary>
    public async Task RecordSearchHistoryAsync(string query, int resultCount = 0, int? executionTimeMs = null)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return;
        }

        try
        {
            var history = new SearchHistory
            {
                Query = query,
                ResultCount = resultCount,
                ExecutionTimeMs = executionTimeMs,
                SearchedAt = DateTime.UtcNow
            };

            _context.SearchHistories.Add(history);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error recording search history");
        }
    }

    /// <summary>
    /// Get recent search history
    /// </summary>
    public async Task<IEnumerable<SearchHistory>> GetSearchHistoryAsync(int count = 20)
    {
        return await _context.SearchHistories
            .OrderByDescending(h => h.SearchedAt)
            .Take(count)
            .ToListAsync();
    }

    /// <summary>
    /// Clear search history
    /// </summary>
    public async Task ClearSearchHistoryAsync()
    {
        await _context.Database.ExecuteSqlRawAsync("DELETE FROM SearchHistories");
        _logger.LogInformation("Cleared search history");
    }

    /// <summary>
    /// Rebuild the FTS5 search index
    /// </summary>
    public async Task RebuildSearchIndexAsync()
    {
        _logger.LogInformation("Rebuilding FTS5 search index");

        try
        {
            await _context.Database.ExecuteSqlRawAsync("INSERT INTO videos_fts(videos_fts) VALUES('rebuild')");
            _logger.LogInformation("FTS5 index rebuilt successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error rebuilding FTS5 index");
            throw;
        }
    }

    /// <summary>
    /// Helper class for FTS search results
    /// </summary>
    private class FtsSearchResult
    {
        public int VideoId { get; set; }
        public double Score { get; set; }
    }
}