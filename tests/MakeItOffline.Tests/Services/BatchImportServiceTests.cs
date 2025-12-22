using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Services;
using Moq;
using Xunit;

namespace MakeItOffline.Tests.Services;

/// <summary>
/// Unit tests for BatchImportService
/// </summary>
public class BatchImportServiceTests : IDisposable
{
    private readonly string _testDirectory;
    private readonly Mock<ILoggerService> _mockLogger;
    private readonly BatchImportService _service;

    public BatchImportServiceTests()
    {
        // Create a temporary directory for test files
        _testDirectory = Path.Combine(Path.GetTempPath(), "MakeItOfflineTests", Guid.NewGuid().ToString());
        Directory.CreateDirectory(_testDirectory);

        _mockLogger = new Mock<ILoggerService>();
        _service = new BatchImportService(_mockLogger.Object);
    }

    public void Dispose()
    {
        // Clean up test directory
        if (Directory.Exists(_testDirectory))
        {
            try
            {
                Directory.Delete(_testDirectory, true);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    #region ParseUrlFileAsync - Plain Text Tests

    [Fact]
    public async Task ParseUrlFileAsync_WithValidPlainTextFile_ShouldReturnAllUrls()
    {
        // Arrange
        var testFilePath = Path.Combine(_testDirectory, "urls.txt");
        var urls = new[]
        {
            "https://www.youtube.com/watch?v=dQw4w9WgXcQ",
            "https://www.youtube.com/watch?v=jNQXAC9IVRw",
            "https://vimeo.com/123456789"
        };
        await File.WriteAllLinesAsync(testFilePath, urls);

        // Act
        var result = await _service.ParseUrlFileAsync(testFilePath);

        // Assert
        result.Should().HaveCount(3);
        result.Should().Contain(urls);
    }

    [Fact]
    public async Task ParseUrlFileAsync_WithEmptyLines_ShouldSkipEmptyLines()
    {
        // Arrange
        var testFilePath = Path.Combine(_testDirectory, "urls_with_empty.txt");
        var fileContent = new[]
        {
            "https://www.youtube.com/watch?v=dQw4w9WgXcQ",
            "",
            "https://www.youtube.com/watch?v=jNQXAC9IVRw",
            "   ",
            "https://vimeo.com/123456789"
        };
        await File.WriteAllLinesAsync(testFilePath, fileContent);

        // Act
        var result = await _service.ParseUrlFileAsync(testFilePath);

        // Assert
        result.Should().HaveCount(3);
        result.Should().AllSatisfy(url => url.Should().NotBeNullOrWhiteSpace());
    }

    [Fact]
    public async Task ParseUrlFileAsync_WithCommentLines_ShouldSkipComments()
    {
        // Arrange
        var testFilePath = Path.Combine(_testDirectory, "urls_with_comments.txt");
        var fileContent = new[]
        {
            "# This is a comment",
            "https://www.youtube.com/watch?v=dQw4w9WgXcQ",
            "# Another comment",
            "https://www.youtube.com/watch?v=jNQXAC9IVRw",
            "#https://www.youtube.com/watch?v=ignored"
        };
        await File.WriteAllLinesAsync(testFilePath, fileContent);

        // Act
        var result = await _service.ParseUrlFileAsync(testFilePath);

        // Assert
        result.Should().HaveCount(2);
        result.Should().NotContain(url => url.StartsWith("#"));
    }

    [Fact]
    public async Task ParseUrlFileAsync_WithInvalidUrls_ShouldSkipInvalidUrls()
    {
        // Arrange
        var testFilePath = Path.Combine(_testDirectory, "urls_with_invalid.txt");
        var fileContent = new[]
        {
            "https://www.youtube.com/watch?v=dQw4w9WgXcQ",
            "not-a-valid-url",
            "ftp://invalid-protocol.com/file",
            "https://www.youtube.com/watch?v=jNQXAC9IVRw"
        };
        await File.WriteAllLinesAsync(testFilePath, fileContent);

        // Act
        var result = await _service.ParseUrlFileAsync(testFilePath);

        // Assert
        result.Should().HaveCount(2);
        result.Should().AllSatisfy(url => url.Should().StartWith("http"));
    }

    [Fact]
    public async Task ParseUrlFileAsync_WithDuplicateUrls_ShouldRemoveDuplicates()
    {
        // Arrange
        var testFilePath = Path.Combine(_testDirectory, "urls_with_duplicates.txt");
        var fileContent = new[]
        {
            "https://www.youtube.com/watch?v=dQw4w9WgXcQ",
            "https://www.youtube.com/watch?v=jNQXAC9IVRw",
            "https://www.youtube.com/watch?v=dQw4w9WgXcQ", // Duplicate
            "https://vimeo.com/123456789",
            "https://www.youtube.com/watch?v=jNQXAC9IVRw"  // Duplicate
        };
        await File.WriteAllLinesAsync(testFilePath, fileContent);

        // Act
        var result = await _service.ParseUrlFileAsync(testFilePath);

        // Assert
        result.Should().HaveCount(3);
        result.Should().OnlyHaveUniqueItems();
    }

    #endregion

    #region ParseUrlFileAsync - CSV Tests

    [Fact]
    public async Task ParseUrlFileAsync_WithCsvFile_ShouldExtractUrlsFromFirstColumn()
    {
        // Arrange
        var testFilePath = Path.Combine(_testDirectory, "urls.csv");
        var csvContent = new[]
        {
            "URL,Title,Duration",
            "https://www.youtube.com/watch?v=dQw4w9WgXcQ,Never Gonna Give You Up,3:32",
            "https://www.youtube.com/watch?v=jNQXAC9IVRw,Me at the zoo,0:19",
            "https://vimeo.com/123456789,Test Video,5:00"
        };
        await File.WriteAllLinesAsync(testFilePath, csvContent);

        // Act
        var result = await _service.ParseUrlFileAsync(testFilePath);

        // Assert
        result.Should().HaveCount(3);
        result.Should().Contain("https://www.youtube.com/watch?v=dQw4w9WgXcQ");
        result.Should().Contain("https://www.youtube.com/watch?v=jNQXAC9IVRw");
        result.Should().Contain("https://vimeo.com/123456789");
    }

    [Fact]
    public async Task ParseUrlFileAsync_WithCsvFileWithoutHeader_ShouldExtractAllUrls()
    {
        // Arrange
        var testFilePath = Path.Combine(_testDirectory, "urls_no_header.csv");
        var csvContent = new[]
        {
            "https://www.youtube.com/watch?v=dQw4w9WgXcQ,Never Gonna Give You Up,3:32",
            "https://www.youtube.com/watch?v=jNQXAC9IVRw,Me at the zoo,0:19"
        };
        await File.WriteAllLinesAsync(testFilePath, csvContent);

        // Act
        var result = await _service.ParseUrlFileAsync(testFilePath);

        // Assert
        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task ParseUrlFileAsync_WithCsvFileWithInvalidRows_ShouldSkipInvalidRows()
    {
        // Arrange
        var testFilePath = Path.Combine(_testDirectory, "urls_invalid_rows.csv");
        var csvContent = new[]
        {
            "https://www.youtube.com/watch?v=dQw4w9WgXcQ,Video 1",
            "not-a-url,Invalid Video",
            "https://www.youtube.com/watch?v=jNQXAC9IVRw,Video 2"
        };
        await File.WriteAllLinesAsync(testFilePath, csvContent);

        // Act
        var result = await _service.ParseUrlFileAsync(testFilePath);

        // Assert
        result.Should().HaveCount(2);
    }

    #endregion

    #region ParseUrlFileAsync - Error Handling Tests

    [Fact]
    public async Task ParseUrlFileAsync_WithNonExistentFile_ShouldThrowFileNotFoundException()
    {
        // Arrange
        var nonExistentPath = Path.Combine(_testDirectory, "nonexistent.txt");

        // Act
        Func<Task> act = async () => await _service.ParseUrlFileAsync(nonExistentPath);

        // Assert
        await act.Should().ThrowAsync<FileNotFoundException>();
    }

    [Fact]
    public async Task ParseUrlFileAsync_WithEmptyFile_ShouldReturnEmptyList()
    {
        // Arrange
        var testFilePath = Path.Combine(_testDirectory, "empty.txt");
        await File.WriteAllTextAsync(testFilePath, string.Empty);

        // Act
        var result = await _service.ParseUrlFileAsync(testFilePath);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task ParseUrlFileAsync_WithNullPath_ShouldThrowArgumentNullException()
    {
        // Act
        Func<Task> act = async () => await _service.ParseUrlFileAsync(null!);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    #endregion

    #region ParseUrlTextAsync Tests

    [Fact]
    public async Task ParseUrlTextAsync_WithValidUrls_ShouldReturnAllUrls()
    {
        // Arrange
        var text = @"https://www.youtube.com/watch?v=dQw4w9WgXcQ
https://www.youtube.com/watch?v=jNQXAC9IVRw
https://vimeo.com/123456789";

        // Act
        var result = await _service.ParseUrlTextAsync(text);

        // Assert
        result.Should().HaveCount(3);
    }

    [Fact]
    public async Task ParseUrlTextAsync_WithEmptyLinesAndComments_ShouldSkipThem()
    {
        // Arrange
        var text = @"# Comment line
https://www.youtube.com/watch?v=dQw4w9WgXcQ

https://www.youtube.com/watch?v=jNQXAC9IVRw
# Another comment";

        // Act
        var result = await _service.ParseUrlTextAsync(text);

        // Assert
        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task ParseUrlTextAsync_WithInvalidUrls_ShouldSkipInvalidUrls()
    {
        // Arrange
        var text = @"https://www.youtube.com/watch?v=dQw4w9WgXcQ
not-a-url
https://www.youtube.com/watch?v=jNQXAC9IVRw";

        // Act
        var result = await _service.ParseUrlTextAsync(text);

        // Assert
        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task ParseUrlTextAsync_WithDuplicates_ShouldRemoveDuplicates()
    {
        // Arrange
        var text = @"https://www.youtube.com/watch?v=dQw4w9WgXcQ
https://www.youtube.com/watch?v=jNQXAC9IVRw
https://www.youtube.com/watch?v=dQw4w9WgXcQ";

        // Act
        var result = await _service.ParseUrlTextAsync(text);

        // Assert
        result.Should().HaveCount(2);
        result.Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public async Task ParseUrlTextAsync_WithEmptyString_ShouldReturnEmptyList()
    {
        // Act
        var result = await _service.ParseUrlTextAsync(string.Empty);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task ParseUrlTextAsync_WithNullString_ShouldThrowArgumentNullException()
    {
        // Act
        Func<Task> act = async () => await _service.ParseUrlTextAsync(null!);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    #endregion

    #region IsValidUrl Tests

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ", true)]
    [InlineData("http://www.youtube.com/watch?v=dQw4w9WgXcQ", true)]
    [InlineData("https://vimeo.com/123456789", true)]
    [InlineData("https://www.twitch.tv/videos/123456789", true)]
    [InlineData("not-a-url", false)]
    [InlineData("ftp://example.com/file", false)]
    [InlineData("www.youtube.com/watch?v=dQw4w9WgXcQ", false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    public void IsValidUrl_ShouldValidateUrlCorrectly(string url, bool expected)
    {
        // Act
        var result = _service.IsValidUrl(url);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void IsValidUrl_WithNullUrl_ShouldReturnFalse()
    {
        // Act
        var result = _service.IsValidUrl(null!);

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region Logging Tests

    [Fact]
    public async Task ParseUrlFileAsync_ShouldLogFileProcessing()
    {
        // Arrange
        var testFilePath = Path.Combine(_testDirectory, "urls.txt");
        var urls = new[] { "https://www.youtube.com/watch?v=dQw4w9WgXcQ" };
        await File.WriteAllLinesAsync(testFilePath, urls);

        // Act
        await _service.ParseUrlFileAsync(testFilePath);

        // Assert
        _mockLogger.Verify(
            x => x.LogInformation(It.Is<string>(s => s.Contains("Parsing URL file")), It.IsAny<object[]>()),
            Times.Once);
    }

    [Fact]
    public async Task ParseUrlFileAsync_WithInvalidUrls_ShouldLogWarning()
    {
        // Arrange
        var testFilePath = Path.Combine(_testDirectory, "invalid_urls.txt");
        var fileContent = new[] { "not-a-url", "also-not-a-url" };
        await File.WriteAllLinesAsync(testFilePath, fileContent);

        // Act
        await _service.ParseUrlFileAsync(testFilePath);

        // Assert
        _mockLogger.Verify(
            x => x.LogWarning(It.Is<string>(s => s.Contains("Skipping invalid URL")), It.IsAny<object[]>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public async Task ParseUrlFileAsync_ShouldLogSummary()
    {
        // Arrange
        var testFilePath = Path.Combine(_testDirectory, "urls.txt");
        var urls = new[]
        {
            "https://www.youtube.com/watch?v=dQw4w9WgXcQ",
            "https://www.youtube.com/watch?v=jNQXAC9IVRw"
        };
        await File.WriteAllLinesAsync(testFilePath, urls);

        // Act
        await _service.ParseUrlFileAsync(testFilePath);

        // Assert
        _mockLogger.Verify(
            x => x.LogInformation(
                It.Is<string>(s => s.Contains("Successfully parsed") && s.Contains("URLs from file")),
                It.IsAny<object[]>()),
            Times.Once);
    }

    #endregion

    #region Edge Cases

    [Fact]
    public async Task ParseUrlFileAsync_WithWhitespaceAroundUrls_ShouldTrimUrls()
    {
        // Arrange
        var testFilePath = Path.Combine(_testDirectory, "urls_with_whitespace.txt");
        var fileContent = new[]
        {
            "  https://www.youtube.com/watch?v=dQw4w9WgXcQ  ",
            "\thttps://www.youtube.com/watch?v=jNQXAC9IVRw\t"
        };
        await File.WriteAllLinesAsync(testFilePath, fileContent);

        // Act
        var result = await _service.ParseUrlFileAsync(testFilePath);

        // Assert
        result.Should().HaveCount(2);
        result.Should().AllSatisfy(url => url.Should().NotContain(" ").And.NotContain("\t"));
    }

    [Fact]
    public async Task ParseUrlFileAsync_WithMixedLineEndings_ShouldHandleCorrectly()
    {
        // Arrange
        var testFilePath = Path.Combine(_testDirectory, "urls_mixed_endings.txt");
        var content = "https://www.youtube.com/watch?v=dQw4w9WgXcQ\nhttps://www.youtube.com/watch?v=jNQXAC9IVRw\r\nhttps://vimeo.com/123456789";
        await File.WriteAllTextAsync(testFilePath, content);

        // Act
        var result = await _service.ParseUrlFileAsync(testFilePath);

        // Assert
        result.Should().HaveCount(3);
    }

    [Fact]
    public async Task ParseUrlFileAsync_WithVeryLongFile_ShouldProcessAllLines()
    {
        // Arrange
        var testFilePath = Path.Combine(_testDirectory, "large_file.txt");
        var urls = Enumerable.Range(1, 1000)
            .Select(i => $"https://www.youtube.com/watch?v=video{i:D4}")
            .ToArray();
        await File.WriteAllLinesAsync(testFilePath, urls);

        // Act
        var result = await _service.ParseUrlFileAsync(testFilePath);

        // Assert
        result.Should().HaveCount(1000);
    }

    #endregion
}
