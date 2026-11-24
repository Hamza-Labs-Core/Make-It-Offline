using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Search;
using MakeItOffline.Avalonia.Services;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace MakeItOffline.Tests.Services;

public class SavedSearchServiceTests : IDisposable
{
    private readonly MakeItOfflineDbContext _dbContext;
    private readonly SavedSearchService _service;
    private readonly Mock<ILoggerService> _mockLogger;

    public SavedSearchServiceTests()
    {
        _mockLogger = new Mock<ILoggerService>();

        var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>()
            .UseInMemoryDatabase(databaseName: $"SavedSearchServiceTestDb_{Guid.NewGuid()}")
            .Options;

        _dbContext = new MakeItOfflineDbContext(options);
        _service = new SavedSearchService(_dbContext, _mockLogger.Object);
    }

    [Fact]
    public async Task LoadAsync_WithNoData_ShouldReturnEmptyList()
    {
        // Act
        var searches = await _service.LoadAsync();

        // Assert
        searches.Should().BeEmpty();
    }

    [Fact]
    public async Task AddAsync_ShouldAddSearchAndPersist()
    {
        // Arrange
        var search = new SavedSearch
        {
            Name = "Test Search",
            Query = "test query",
            FiltersJson = JsonSerializer.Serialize(new SearchFilter { Query = "test" })
        };

        // Act
        var added = await _service.AddAsync(search);
        var loaded = await _service.LoadAsync();

        // Assert
        added.Should().NotBeNull();
        added.Id.Should().BeGreaterThan(0);
        loaded.Should().ContainSingle();
        loaded.First().Name.Should().Be("Test Search");
    }

    [Fact]
    public async Task AddAsync_WithEmptyName_ShouldThrowException()
    {
        // Arrange
        var search = new SavedSearch
        {
            Name = "",
            Query = "test"
        };

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            async () => await _service.AddAsync(search));
    }

    [Fact]
    public async Task DeleteAsync_ShouldRemoveSearch()
    {
        // Arrange
        var search = new SavedSearch
        {
            Name = "To Delete",
            Query = "test"
        };
        await _service.AddAsync(search);

        // Act
        await _service.DeleteAsync(search.Id);
        var loaded = await _service.LoadAsync();

        // Assert
        loaded.Should().BeEmpty();
    }

    [Fact]
    public async Task MarkAsUsedAsync_ShouldUpdateLastUsedAndUseCount()
    {
        // Arrange
        var search = new SavedSearch
        {
            Name = "Test Search",
            Query = "test",
            UseCount = 0
        };
        await _service.AddAsync(search);

        // Act
        await _service.MarkAsUsedAsync(search.Id);
        var updated = await _service.GetByIdAsync(search.Id);

        // Assert
        updated.Should().NotBeNull();
        updated!.UseCount.Should().Be(1);
        updated.LastUsedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task ToggleFavoriteAsync_ShouldToggleFavoriteStatus()
    {
        // Arrange
        var search = new SavedSearch
        {
            Name = "Test Search",
            Query = "test",
            IsFavorite = false
        };
        await _service.AddAsync(search);

        // Act
        await _service.ToggleFavoriteAsync(search.Id);
        var updated = await _service.GetByIdAsync(search.Id);

        // Assert
        updated.Should().NotBeNull();
        updated!.IsFavorite.Should().BeTrue();

        // Toggle again
        await _service.ToggleFavoriteAsync(search.Id);
        updated = await _service.GetByIdAsync(search.Id);
        updated!.IsFavorite.Should().BeFalse();
    }

    [Fact]
    public async Task Exists_ShouldReturnTrueForExistingName()
    {
        // Arrange
        var search = new SavedSearch
        {
            Name = "Unique Search",
            Query = "test"
        };
        await _service.AddAsync(search);

        // Act
        var exists = _service.Exists("Unique Search");
        var notExists = _service.Exists("Non-existent");

        // Assert
        exists.Should().BeTrue();
        notExists.Should().BeFalse();
    }

    [Fact]
    public async Task Exists_ShouldBeCaseInsensitive()
    {
        // Arrange
        var search = new SavedSearch
        {
            Name = "Test Search",
            Query = "test"
        };
        await _service.AddAsync(search);

        // Act
        var exists = _service.Exists("test search");

        // Assert
        exists.Should().BeTrue();
    }

    public void Dispose()
    {
        _dbContext?.Dispose();
    }
}
