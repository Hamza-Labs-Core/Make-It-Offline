using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Search;
using MakeItOffline.Avalonia.Services;
using Data = MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.ViewModels;

/// <summary>
/// ViewModel for advanced search functionality with filters, auto-complete, and saved searches
/// </summary>
public partial class SearchViewModel : ViewModelBase
{
    private readonly IVideoRepository _videoRepository;
    private readonly SavedSearchService _savedSearchService;
    private readonly ILoggerService _logger;
    private CancellationTokenSource? _searchCts;
    private CancellationTokenSource? _suggestionsCts;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private SearchFilter _currentFilter = new();

    [ObservableProperty]
    private bool _isAdvancedFiltersExpanded = false;

    [ObservableProperty]
    private ObservableCollection<string> _searchSuggestions = new();

    [ObservableProperty]
    private bool _showSuggestions = false;

    [ObservableProperty]
    private ObservableCollection<SavedSearch> _savedSearches = new();

    [ObservableProperty]
    private SavedSearch? _selectedSavedSearch;

    [ObservableProperty]
    private bool _isSearching = false;

    [ObservableProperty]
    private string _searchResultsText = string.Empty;

    [ObservableProperty]
    private bool _showSearchSyntaxHelp = false;

    /// <summary>
    /// Whether there are no saved searches (for empty state visibility)
    /// </summary>
    public bool HasNoSavedSearches => SavedSearches.Count == 0;

    // Advanced filter properties
    [ObservableProperty]
    private DownloadStatus? _selectedStatus;

    [ObservableProperty]
    private string? _uploaderFilter = string.Empty;

    [ObservableProperty]
    private int? _minDurationMinutes;

    [ObservableProperty]
    private int? _maxDurationMinutes;

    [ObservableProperty]
    private int? _minFileSizeMB;

    [ObservableProperty]
    private int? _maxFileSizeMB;

    [ObservableProperty]
    private DateTime? _downloadedAfter;

    [ObservableProperty]
    private DateTime? _downloadedBefore;

    [ObservableProperty]
    private string? _tagsFilter = string.Empty;

    [ObservableProperty]
    private string? _qualityFilter = string.Empty;

    [ObservableProperty]
    private string? _formatFilter = string.Empty;

    public SearchViewModel() : this(null, null, null)
    {
    }

    public SearchViewModel(
        IVideoRepository? videoRepository = null,
        SavedSearchService? savedSearchService = null,
        ILoggerService? logger = null)
    {
        _logger = logger ?? LoggerService.ForContext<SearchViewModel>();
        _videoRepository = videoRepository ?? new VideoRepository(new MakeItOffline.Avalonia.Data.SimpleDbContextFactory());
        _savedSearchService = savedSearchService ?? new SavedSearchService(null, _logger);

        _logger.LogDebug("SearchViewModel initialized");

        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        await LoadSavedSearchesAsync();
    }

    /// <summary>
    /// Load saved searches from storage
    /// </summary>
    private async Task LoadSavedSearchesAsync()
    {
        try
        {
            var searches = await _savedSearchService.LoadAsync();
            SavedSearches = new ObservableCollection<SavedSearch>(searches);
            OnPropertyChanged(nameof(HasNoSavedSearches));
            _logger.LogInformation("Loaded {Count} saved searches", SavedSearches.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load saved searches");
        }
    }

    /// <summary>
    /// Get search suggestions based on current query
    /// </summary>
    [RelayCommand]
    private async Task UpdateSuggestionsAsync()
    {
        if (string.IsNullOrWhiteSpace(SearchQuery) || SearchQuery.Length < 2)
        {
            ShowSuggestions = false;
            SearchSuggestions.Clear();
            return;
        }

        _suggestionsCts?.Cancel();
        _suggestionsCts = new CancellationTokenSource();
        var token = _suggestionsCts.Token;

        try
        {
            await Task.Delay(300, token);

            if (token.IsCancellationRequested)
                return;

            var suggestions = new HashSet<string>();

            var videos = await _videoRepository.SearchPagedAsync(
                SearchQuery,
                skip: 0,
                take: 10);

            foreach (var video in videos)
            {
                if (!string.IsNullOrWhiteSpace(video.Title))
                    suggestions.Add(video.Title);

                if (!string.IsNullOrWhiteSpace(video.Uploader))
                    suggestions.Add(video.Uploader);
            }

            SearchSuggestions = new ObservableCollection<string>(suggestions.Take(8));
            ShowSuggestions = SearchSuggestions.Count > 0;

            _logger.LogDebug("Generated {Count} search suggestions for query: {Query}", SearchSuggestions.Count, SearchQuery);
        }
        catch (OperationCanceledException)
        {
            _logger.LogDebug("Suggestions update cancelled");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate search suggestions");
        }
    }

    /// <summary>
    /// Apply a suggestion to the search query
    /// </summary>
    [RelayCommand]
    private void ApplySuggestion(string suggestion)
    {
        SearchQuery = suggestion;
        ShowSuggestions = false;
        _logger.LogDebug("Applied suggestion: {Suggestion}", suggestion);
    }

    /// <summary>
    /// Toggle advanced filters panel
    /// </summary>
    [RelayCommand]
    private void ToggleAdvancedFilters()
    {
        IsAdvancedFiltersExpanded = !IsAdvancedFiltersExpanded;
        _logger.LogDebug("Advanced filters {State}", IsAdvancedFiltersExpanded ? "expanded" : "collapsed");
    }

    /// <summary>
    /// Apply current search filters
    /// </summary>
    [RelayCommand]
    private async Task ApplyFiltersAsync()
    {
        UpdateCurrentFilter();
        await SearchAsync();
    }

    /// <summary>
    /// Reset all filters to default
    /// </summary>
    [RelayCommand]
    private async Task ResetFiltersAsync()
    {
        SearchQuery = string.Empty;
        SelectedStatus = null;
        UploaderFilter = string.Empty;
        MinDurationMinutes = null;
        MaxDurationMinutes = null;
        MinFileSizeMB = null;
        MaxFileSizeMB = null;
        DownloadedAfter = null;
        DownloadedBefore = null;
        TagsFilter = string.Empty;
        QualityFilter = string.Empty;
        FormatFilter = string.Empty;

        CurrentFilter.Reset();
        await SearchAsync();

        _logger.LogInformation("Search filters reset");
    }

    /// <summary>
    /// Perform search with current filters
    /// </summary>
    private async Task SearchAsync()
    {
        _searchCts?.Cancel();
        _searchCts = new CancellationTokenSource();
        var token = _searchCts.Token;

        IsSearching = true;

        try
        {
            await Task.Delay(100, token);

            if (token.IsCancellationRequested)
                return;

            UpdateCurrentFilter();

            _logger.LogInformation("Executing search. Query: {Query}, HasFilters: {HasFilters}",
                CurrentFilter.Query, CurrentFilter.HasActiveFilters);

            SearchResultsText = CurrentFilter.HasActiveFilters
                ? $"Searching with {CountActiveFilters()} active filters..."
                : "Search ready";
        }
        catch (OperationCanceledException)
        {
            _logger.LogDebug("Search cancelled");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Search failed");
            SearchResultsText = "Search error occurred";
        }
        finally
        {
            IsSearching = false;
        }
    }

    /// <summary>
    /// Update CurrentFilter from individual filter properties
    /// </summary>
    private void UpdateCurrentFilter()
    {
        CurrentFilter = new SearchFilter
        {
            Query = SearchQuery,
            Status = SelectedStatus,
            Uploader = string.IsNullOrWhiteSpace(UploaderFilter) ? null : UploaderFilter,
            MinDuration = MinDurationMinutes.HasValue ? MinDurationMinutes.Value * 60 : null,
            MaxDuration = MaxDurationMinutes.HasValue ? MaxDurationMinutes.Value * 60 : null,
            MinFileSize = MinFileSizeMB.HasValue ? MinFileSizeMB.Value * 1024L * 1024L : null,
            MaxFileSize = MaxFileSizeMB.HasValue ? MaxFileSizeMB.Value * 1024L * 1024L : null,
            DownloadedAfter = DownloadedAfter,
            DownloadedBefore = DownloadedBefore,
            Tags = string.IsNullOrWhiteSpace(TagsFilter) ? null : TagsFilter,
            Quality = string.IsNullOrWhiteSpace(QualityFilter) ? null : QualityFilter,
            Format = string.IsNullOrWhiteSpace(FormatFilter) ? null : FormatFilter
        };
    }

    /// <summary>
    /// Count active filters
    /// </summary>
    private int CountActiveFilters()
    {
        int count = 0;
        if (!string.IsNullOrWhiteSpace(CurrentFilter.Query)) count++;
        if (CurrentFilter.Status.HasValue) count++;
        if (!string.IsNullOrWhiteSpace(CurrentFilter.Uploader)) count++;
        if (CurrentFilter.MinDuration.HasValue || CurrentFilter.MaxDuration.HasValue) count++;
        if (CurrentFilter.MinFileSize.HasValue || CurrentFilter.MaxFileSize.HasValue) count++;
        if (CurrentFilter.DownloadedAfter.HasValue || CurrentFilter.DownloadedBefore.HasValue) count++;
        if (!string.IsNullOrWhiteSpace(CurrentFilter.Tags)) count++;
        if (!string.IsNullOrWhiteSpace(CurrentFilter.Quality)) count++;
        if (!string.IsNullOrWhiteSpace(CurrentFilter.Format)) count++;
        return count;
    }

    /// <summary>
    /// Save current search
    /// </summary>
    [RelayCommand]
    private async Task SaveSearchAsync(string? searchName)
    {
        if (string.IsNullOrWhiteSpace(searchName))
        {
            _logger.LogWarning("Cannot save search without a name");
            return;
        }

        if (_savedSearchService.Exists(searchName))
        {
            _logger.LogWarning("A saved search with name '{Name}' already exists", searchName);
            return;
        }

        UpdateCurrentFilter();

        try
        {
            var filtersJson = JsonSerializer.Serialize(CurrentFilter);

            var savedSearch = new SavedSearch
            {
                Name = searchName,
                Query = CurrentFilter.Query,
                FiltersJson = filtersJson
            };

            await _savedSearchService.AddAsync(savedSearch);
            SavedSearches.Add(savedSearch);
            OnPropertyChanged(nameof(HasNoSavedSearches));

            _logger.LogInformation("Saved search: {Name}", searchName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save search: {Name}", searchName);
        }
    }

    /// <summary>
    /// Load a saved search
    /// </summary>
    [RelayCommand]
    private async Task LoadSavedSearchAsync(SavedSearch? savedSearch)
    {
        if (savedSearch == null)
            return;

        try
        {
            SelectedSavedSearch = savedSearch;

            if (!string.IsNullOrEmpty(savedSearch.FiltersJson))
            {
                var filter = JsonSerializer.Deserialize<SearchFilter>(savedSearch.FiltersJson);
                if (filter != null)
                {
                    SearchQuery = filter.Query;
                    SelectedStatus = filter.Status;
                    UploaderFilter = filter.Uploader ?? string.Empty;
                    MinDurationMinutes = filter.MinDuration.HasValue ? filter.MinDuration.Value / 60 : null;
                    MaxDurationMinutes = filter.MaxDuration.HasValue ? filter.MaxDuration.Value / 60 : null;
                    MinFileSizeMB = filter.MinFileSize.HasValue ? (int)(filter.MinFileSize.Value / 1024 / 1024) : null;
                    MaxFileSizeMB = filter.MaxFileSize.HasValue ? (int)(filter.MaxFileSize.Value / 1024 / 1024) : null;
                    DownloadedAfter = filter.DownloadedAfter;
                    DownloadedBefore = filter.DownloadedBefore;
                    TagsFilter = filter.Tags ?? string.Empty;
                    QualityFilter = filter.Quality ?? string.Empty;
                    FormatFilter = filter.Format ?? string.Empty;
                }
            }
            else
            {
                SearchQuery = savedSearch.Query;
            }

            await _savedSearchService.MarkAsUsedAsync(savedSearch.Id);
            await ApplyFiltersAsync();

            _logger.LogInformation("Loaded saved search: {Name}", savedSearch.Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load saved search: {Name}", savedSearch.Name);
        }
    }

    /// <summary>
    /// Delete a saved search
    /// </summary>
    [RelayCommand]
    private async Task DeleteSavedSearchAsync(SavedSearch? savedSearch)
    {
        if (savedSearch == null)
            return;

        try
        {
            await _savedSearchService.DeleteAsync(savedSearch.Id);
            SavedSearches.Remove(savedSearch);
            OnPropertyChanged(nameof(HasNoSavedSearches));

            _logger.LogInformation("Deleted saved search: {Name}", savedSearch.Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete saved search: {Name}", savedSearch.Name);
        }
    }

    /// <summary>
    /// Toggle favorite status of saved search
    /// </summary>
    [RelayCommand]
    private async Task ToggleFavoriteAsync(SavedSearch? savedSearch)
    {
        if (savedSearch == null)
            return;

        try
        {
            await _savedSearchService.ToggleFavoriteAsync(savedSearch.Id);
            await LoadSavedSearchesAsync();

            _logger.LogDebug("Toggled favorite for: {Name}", savedSearch.Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to toggle favorite: {Name}", savedSearch.Name);
        }
    }

    /// <summary>
    /// Toggle search syntax help
    /// </summary>
    [RelayCommand]
    private void ToggleSearchSyntaxHelp()
    {
        ShowSearchSyntaxHelp = !ShowSearchSyntaxHelp;
    }

    /// <summary>
    /// Triggered when search query changes
    /// </summary>
    partial void OnSearchQueryChanged(string value)
    {
        _ = UpdateSuggestionsAsync();
    }
}
