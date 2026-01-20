using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Models.Search;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.ViewModels;
using MakeItOffline.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;
using Data = MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Tests.ViewModels;

public class SearchViewModelTests : IDisposable
{
    private readonly MakeItOfflineDbContext _dbContext;
    private readonly TestDbContextFactory _contextFactory;
    private readonly IVideoRepository _videoRepository;
    private readonly Mock<ILoggerService> _mockLogger;
    private readonly SearchViewModel _viewModel;
    private readonly SavedSearchService _savedSearchService;

    public SearchViewModelTests()
    {
        var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>()
            .UseInMemoryDatabase(databaseName: $"SearchViewModelTestDb_{Guid.NewGuid()}")
            .Options;

        _dbContext = new MakeItOfflineDbContext(options);
        _contextFactory = new TestDbContextFactory(options);
        _videoRepository = new VideoRepository(_contextFactory);
        _mockLogger = new Mock<ILoggerService>();
        _savedSearchService = new SavedSearchService(_dbContext, _mockLogger.Object);

        _viewModel = new SearchViewModel(_videoRepository, _savedSearchService, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ShouldInitializeProperties()
    {
        // Assert
        _viewModel.SearchQuery.Should().BeEmpty();
        _viewModel.CurrentFilter.Should().NotBeNull();
        _viewModel.IsAdvancedFiltersExpanded.Should().BeFalse();
        _viewModel.ShowSuggestions.Should().BeFalse();
        _viewModel.SearchSuggestions.Should().BeEmpty();
        _viewModel.SavedSearches.Should().NotBeNull();
    }

    [Fact]
    public async Task UpdateSuggestionsAsync_WithShortQuery_ShouldNotShowSuggestions()
    {
        // Arrange
        _viewModel.SearchQuery = "a";

        // Act
        await _viewModel.UpdateSuggestionsCommand.ExecuteAsync(null);
        await Task.Delay(400);

        // Assert
        _viewModel.ShowSuggestions.Should().BeFalse();
        _viewModel.SearchSuggestions.Should().BeEmpty();
    }

    [Fact]
    public async Task UpdateSuggestionsAsync_WithValidQuery_ShouldGenerateSuggestions()
    {
        // Arrange
        await SeedTestVideosAsync();
        _viewModel.SearchQuery = "test";

        // Act
        await _viewModel.UpdateSuggestionsCommand.ExecuteAsync(null);
        await Task.Delay(400);

        // Assert
        _viewModel.SearchSuggestions.Should().NotBeEmpty();
        _viewModel.SearchSuggestions.Should().Contain(s => s.Contains("test", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ApplySuggestion_ShouldUpdateSearchQuery()
    {
        // Arrange
        var suggestion = "Test Video Title";

        // Act
        _viewModel.ApplySuggestionCommand.Execute(suggestion);

        // Assert
        _viewModel.SearchQuery.Should().Be(suggestion);
        _viewModel.ShowSuggestions.Should().BeFalse();
    }

    [Fact]
    public void ToggleAdvancedFilters_ShouldToggleExpansion()
    {
        // Arrange
        var initialState = _viewModel.IsAdvancedFiltersExpanded;

        // Act
        _viewModel.ToggleAdvancedFiltersCommand.Execute(null);

        // Assert
        _viewModel.IsAdvancedFiltersExpanded.Should().Be(!initialState);
    }

    [Fact]
    public async Task ApplyFiltersAsync_ShouldUpdateCurrentFilter()
    {
        // Arrange
        _viewModel.SearchQuery = "test query";
        _viewModel.SelectedStatus = MakeItOffline.Avalonia.Models.DownloadStatus.Complete;
        _viewModel.UploaderFilter = "Test Uploader";
        _viewModel.MinDurationMinutes = 5;
        _viewModel.MaxDurationMinutes = 30;

        // Act
        await _viewModel.ApplyFiltersCommand.ExecuteAsync(null);
        await Task.Delay(200);

        // Assert
        _viewModel.CurrentFilter.Query.Should().Be("test query");
        _viewModel.CurrentFilter.Status.Should().Be(MakeItOffline.Avalonia.Models.DownloadStatus.Complete);
        _viewModel.CurrentFilter.Uploader.Should().Be("Test Uploader");
        _viewModel.CurrentFilter.MinDuration.Should().Be(300);
        _viewModel.CurrentFilter.MaxDuration.Should().Be(1800);
    }

    [Fact]
    public async Task ResetFiltersAsync_ShouldClearAllFilters()
    {
        // Arrange
        _viewModel.SearchQuery = "test";
        _viewModel.SelectedStatus = MakeItOffline.Avalonia.Models.DownloadStatus.Complete;
        _viewModel.UploaderFilter = "uploader";
        _viewModel.MinDurationMinutes = 10;

        // Act
        await _viewModel.ResetFiltersCommand.ExecuteAsync(null);
        await Task.Delay(200);

        // Assert
        _viewModel.SearchQuery.Should().BeEmpty();
        _viewModel.SelectedStatus.Should().BeNull();
        _viewModel.UploaderFilter.Should().BeEmpty();
        _viewModel.MinDurationMinutes.Should().BeNull();
        _viewModel.CurrentFilter.HasActiveFilters.Should().BeFalse();
    }

    [Fact]
    public async Task SaveSearchAsync_WithValidName_ShouldSaveSearch()
    {
        // Arrange
        var searchName = "My Test Search";
        _viewModel.SearchQuery = "test query";
        _viewModel.SelectedStatus = MakeItOffline.Avalonia.Models.DownloadStatus.Complete;

        // Act
        await _viewModel.SaveSearchCommand.ExecuteAsync(searchName);

        // Assert
        _viewModel.SavedSearches.Should().ContainSingle();
        _viewModel.SavedSearches.First().Name.Should().Be(searchName);
        _viewModel.SavedSearches.First().Query.Should().Be("test query");
    }

    [Fact]
    public async Task SaveSearchAsync_WithEmptyName_ShouldNotSaveSearch()
    {
        // Arrange
        var initialCount = _viewModel.SavedSearches.Count;

        // Act
        await _viewModel.SaveSearchCommand.ExecuteAsync(string.Empty);

        // Assert
        _viewModel.SavedSearches.Count.Should().Be(initialCount);
    }

    [Fact]
    public async Task LoadSavedSearchAsync_ShouldApplySearchFilters()
    {
        // Arrange
        var filterJson = System.Text.Json.JsonSerializer.Serialize(new SearchFilter
        {
            Query = "loaded query",
            Status = MakeItOffline.Avalonia.Models.DownloadStatus.Failed,
            Uploader = "Test Uploader",
            MinDuration = 300
        });

        var savedSearch = new SavedSearch
        {
            Name = "Test Search",
            Query = "loaded query",
            FiltersJson = filterJson
        };
        _viewModel.SavedSearches.Add(savedSearch);

        // Act
        await _viewModel.LoadSavedSearchCommand.ExecuteAsync(savedSearch);
        await Task.Delay(200);

        // Assert
        _viewModel.SearchQuery.Should().Be("loaded query");
        _viewModel.SelectedStatus.Should().Be(MakeItOffline.Avalonia.Models.DownloadStatus.Failed);
        _viewModel.UploaderFilter.Should().Be("Test Uploader");
        _viewModel.MinDurationMinutes.Should().Be(5);
    }

    [Fact]
    public async Task DeleteSavedSearchAsync_ShouldRemoveSearch()
    {
        // Arrange
        var savedSearch = new SavedSearch
        {
            Name = "Search to Delete",
            Query = "test"
        };
        await _savedSearchService.AddAsync(savedSearch);
        _viewModel.SavedSearches.Add(savedSearch);

        // Act
        await _viewModel.DeleteSavedSearchCommand.ExecuteAsync(savedSearch);

        // Assert
        _viewModel.SavedSearches.Should().NotContain(savedSearch);
    }

    [Fact]
    public async Task ToggleFavoriteAsync_ShouldToggleFavoriteStatus()
    {
        // Arrange
        var savedSearch = new SavedSearch
        {
            Name = "Search to Favorite",
            Query = "test",
            IsFavorite = false
        };
        await _savedSearchService.AddAsync(savedSearch);
        _viewModel.SavedSearches.Add(savedSearch);

        // Act
        await _viewModel.ToggleFavoriteCommand.ExecuteAsync(savedSearch);
        await Task.Delay(100);

        // Assert
        var loadedSearches = await _savedSearchService.LoadAsync();
        var updatedSearch = loadedSearches.FirstOrDefault(s => s.Id == savedSearch.Id);
        updatedSearch.Should().NotBeNull();
        updatedSearch!.IsFavorite.Should().BeTrue();
    }

    [Fact]
    public void ToggleSearchSyntaxHelp_ShouldToggleHelpVisibility()
    {
        // Arrange
        var initialState = _viewModel.ShowSearchSyntaxHelp;

        // Act
        _viewModel.ToggleSearchSyntaxHelpCommand.Execute(null);

        // Assert
        _viewModel.ShowSearchSyntaxHelp.Should().Be(!initialState);
    }

    [Fact]
    public void SearchFilter_Clone_ShouldCreateDeepCopy()
    {
        // Arrange
        var original = new SearchFilter
        {
            Query = "test",
            Status = MakeItOffline.Avalonia.Models.DownloadStatus.Complete,
            MinDuration = 300
        };

        // Act
        var clone = original.Clone();

        // Assert
        clone.Should().NotBeSameAs(original);
        clone.Query.Should().Be(original.Query);
        clone.Status.Should().Be(original.Status);
        clone.MinDuration.Should().Be(original.MinDuration);
    }

    [Fact]
    public void SearchFilter_HasActiveFilters_ShouldDetectActiveFilters()
    {
        // Arrange
        var emptyFilter = new SearchFilter();
        var filterWithQuery = new SearchFilter { Query = "test" };
        var filterWithStatus = new SearchFilter { Status = MakeItOffline.Avalonia.Models.DownloadStatus.Complete };

        // Assert
        emptyFilter.HasActiveFilters.Should().BeFalse();
        filterWithQuery.HasActiveFilters.Should().BeTrue();
        filterWithStatus.HasActiveFilters.Should().BeTrue();
    }

    [Fact]
    public void SearchFilter_Reset_ShouldClearAllProperties()
    {
        // Arrange
        var filter = new SearchFilter
        {
            Query = "test",
            Status = MakeItOffline.Avalonia.Models.DownloadStatus.Complete,
            Uploader = "uploader",
            MinDuration = 100,
            MaxDuration = 500
        };

        // Act
        filter.Reset();

        // Assert
        filter.Query.Should().BeEmpty();
        filter.Status.Should().BeNull();
        filter.Uploader.Should().BeNull();
        filter.MinDuration.Should().BeNull();
        filter.MaxDuration.Should().BeNull();
        filter.HasActiveFilters.Should().BeFalse();
    }

    private async Task SeedTestVideosAsync()
    {
        var videos = new[]
        {
            new Video
            {
                Url = "https://example.com/1",
                Title = "Test Video 1",
                Uploader = "Test Uploader",
                Status = MakeItOffline.Avalonia.Models.Data.DownloadStatus.Complete,
                CreatedAt = DateTime.Now
            },
            new Video
            {
                Url = "https://example.com/2",
                Title = "Another Test Video",
                Uploader = "Another Uploader",
                Status = MakeItOffline.Avalonia.Models.Data.DownloadStatus.Complete,
                CreatedAt = DateTime.Now
            }
        };

        await _dbContext.Videos.AddRangeAsync(videos);
        await _dbContext.SaveChangesAsync();
    }

    public void Dispose()
    {
        _dbContext?.Dispose();
    }
}
