using System;
using System.Collections.Generic;
using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;
using Moq;
using Xunit;

namespace MakeItOffline.Tests.Services;

/// <summary>
/// Unit tests for NamingService - Custom Naming Schemes (Phase 3.2)
/// Tests template parsing, token replacement, filename sanitization, and nested folder support
/// </summary>
public class NamingServiceTests
{
    private readonly Mock<ILoggerService> _mockLogger;
    private readonly INamingService _namingService;

    public NamingServiceTests()
    {
        _mockLogger = new Mock<ILoggerService>();
        _namingService = new NamingService(_mockLogger.Object);
    }

    #region Simple Token Replacement Tests

    [Fact]
    public void ApplyNamingScheme_WithTitleToken_ReplacesTitle()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{title}" };
        var metadata = new Dictionary<string, object>
        {
            { "title", "My Awesome Video" }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("My Awesome Video");
    }

    [Fact]
    public void ApplyNamingScheme_WithUploaderToken_ReplacesUploader()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{uploader}" };
        var metadata = new Dictionary<string, object>
        {
            { "uploader", "TestChannel" }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("TestChannel");
    }

    [Fact]
    public void ApplyNamingScheme_WithUploadDateToken_FormatsDate()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{upload_date}" };
        var metadata = new Dictionary<string, object>
        {
            { "upload_date", new DateTime(2025, 12, 22) }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("20251222");
    }

    [Fact]
    public void ApplyNamingScheme_WithIdToken_ReplacesId()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{id}" };
        var metadata = new Dictionary<string, object>
        {
            { "id", "dQw4w9WgXcQ" }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("dQw4w9WgXcQ");
    }

    [Fact]
    public void ApplyNamingScheme_WithResolutionToken_ReplacesResolution()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{resolution}" };
        var metadata = new Dictionary<string, object>
        {
            { "resolution", "1080p" }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("1080p");
    }

    [Fact]
    public void ApplyNamingScheme_WithExtToken_ReplacesExtension()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{ext}" };
        var metadata = new Dictionary<string, object>
        {
            { "ext", "mp4" }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("mp4");
    }

    [Fact]
    public void ApplyNamingScheme_WithPlaylistTitleToken_ReplacesPlaylistTitle()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{playlist_title}" };
        var metadata = new Dictionary<string, object>
        {
            { "playlist_title", "My Playlist" }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("My Playlist");
    }

    [Fact]
    public void ApplyNamingScheme_WithPlaylistIndexToken_ReplacesPlaylistIndex()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{playlist_index}" };
        var metadata = new Dictionary<string, object>
        {
            { "playlist_index", 5 }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("5");
    }

    [Fact]
    public void ApplyNamingScheme_WithPlaylistIndexToken_PadsWithZeros()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{playlist_index}" };
        var metadata = new Dictionary<string, object>
        {
            { "playlist_index", 5 },
            { "playlist_count", 100 }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("005");
    }

    #endregion

    #region Multiple Token Tests

    [Fact]
    public void ApplyNamingScheme_WithMultipleTokens_ReplacesAll()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{uploader} - {title}.{ext}" };
        var metadata = new Dictionary<string, object>
        {
            { "uploader", "TestChannel" },
            { "title", "Test Video" },
            { "ext", "mp4" }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("TestChannel - Test Video.mp4");
    }

    [Fact]
    public void ApplyNamingScheme_WithComplexTemplate_ReplacesAllTokens()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "[{upload_date}] {uploader} - {title} [{resolution}].{ext}" };
        var metadata = new Dictionary<string, object>
        {
            { "upload_date", new DateTime(2025, 12, 22) },
            { "uploader", "TestChannel" },
            { "title", "Amazing Video" },
            { "resolution", "1080p" },
            { "ext", "mp4" }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("[20251222] TestChannel - Amazing Video [1080p].mp4");
    }

    #endregion

    #region Filename Sanitization Tests

    [Fact]
    public void ApplyNamingScheme_WithInvalidCharacters_SanitizesFilename()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{title}" };
        var metadata = new Dictionary<string, object>
        {
            { "title", "Video<>:\"|?*Title" }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("Video_________Title");
        result.Should().NotContain("<");
        result.Should().NotContain(">");
        result.Should().NotContain(":");
        result.Should().NotContain("\"");
        result.Should().NotContain("|");
        result.Should().NotContain("?");
        result.Should().NotContain("*");
    }

    [Fact]
    public void ApplyNamingScheme_WithForwardSlashInTitle_PreservesForNestedFolders()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{uploader}/{title}" };
        var metadata = new Dictionary<string, object>
        {
            { "uploader", "TestChannel" },
            { "title", "Part 1/3 - Introduction" }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        // Forward slash in title should be sanitized, but template slashes preserved
        result.Should().Be("TestChannel/Part 1_3 - Introduction");
    }

    [Fact]
    public void ApplyNamingScheme_WithBackslashInTitle_SanitizesBackslash()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{title}" };
        var metadata = new Dictionary<string, object>
        {
            { "title", "Test\\Video" }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("Test_Video");
    }

    [Fact]
    public void ApplyNamingScheme_WithLeadingTrailingSpaces_TrimsSpaces()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{title}" };
        var metadata = new Dictionary<string, object>
        {
            { "title", "  Test Video  " }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("Test Video");
    }

    [Fact]
    public void ApplyNamingScheme_WithMultipleDots_PreservesDots()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{title}.{ext}" };
        var metadata = new Dictionary<string, object>
        {
            { "title", "Video.Part.1" },
            { "ext", "mp4" }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("Video.Part.1.mp4");
    }

    #endregion

    #region Missing Value Handling Tests

    [Fact]
    public void ApplyNamingScheme_WithMissingToken_UsesDefault()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{title} - {uploader}" };
        var metadata = new Dictionary<string, object>
        {
            { "title", "Test Video" }
            // uploader is missing
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("Test Video - Unknown");
    }

    [Fact]
    public void ApplyNamingScheme_WithMissingResolution_UsesDefault()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{title} [{resolution}]" };
        var metadata = new Dictionary<string, object>
        {
            { "title", "Test Video" }
            // resolution is missing
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("Test Video [Unknown]");
    }

    [Fact]
    public void ApplyNamingScheme_WithNullValue_UsesDefault()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{title}" };
        var metadata = new Dictionary<string, object>
        {
            { "title", null! }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("Unknown");
    }

    [Fact]
    public void ApplyNamingScheme_WithEmptyString_UsesDefault()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{title}" };
        var metadata = new Dictionary<string, object>
        {
            { "title", "" }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("Unknown");
    }

    [Fact]
    public void ApplyNamingScheme_WithWhitespaceOnly_UsesDefault()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{title}" };
        var metadata = new Dictionary<string, object>
        {
            { "title", "   " }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("Unknown");
    }

    #endregion

    #region Nested Folder Tests

    [Fact]
    public void ApplyNamingScheme_WithNestedFolders_PreservesStructure()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{uploader}/{upload_date}/{title}.{ext}" };
        var metadata = new Dictionary<string, object>
        {
            { "uploader", "TestChannel" },
            { "upload_date", new DateTime(2025, 12, 22) },
            { "title", "Test Video" },
            { "ext", "mp4" }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("TestChannel/20251222/Test Video.mp4");
    }

    [Fact]
    public void ApplyNamingScheme_WithPlaylistFolder_CreatesNestedStructure()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{uploader}/{playlist_title}/{playlist_index} - {title}.{ext}" };
        var metadata = new Dictionary<string, object>
        {
            { "uploader", "TestChannel" },
            { "playlist_title", "Tutorial Series" },
            { "playlist_index", 3 },
            { "playlist_count", 10 },
            { "title", "Advanced Techniques" },
            { "ext", "mp4" }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("TestChannel/Tutorial Series/03 - Advanced Techniques.mp4");
    }

    [Fact]
    public void ApplyNamingScheme_WithDeepNesting_SupportsMultipleLevels()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{uploader}/{playlist_title}/Season {upload_date}/{playlist_index} - {title}.{ext}" };
        var metadata = new Dictionary<string, object>
        {
            { "uploader", "TestChannel" },
            { "playlist_title", "My Series" },
            { "upload_date", new DateTime(2025, 12, 22) },
            { "playlist_index", 1 },
            { "title", "Episode One" },
            { "ext", "mp4" }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("TestChannel/My Series/Season 20251222/1 - Episode One.mp4");
    }

    [Fact]
    public void ApplyNamingScheme_WithInvalidCharsInFolderNames_SanitizesFolders()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{uploader}/{title}.{ext}" };
        var metadata = new Dictionary<string, object>
        {
            { "uploader", "Test<>Channel" },
            { "title", "Video:Title" },
            { "ext", "mp4" }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("Test__Channel/Video_Title.mp4");
    }

    #endregion

    #region Edge Cases Tests

    [Fact]
    public void ApplyNamingScheme_WithEmptyTemplate_ReturnsDefault()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "" };
        var metadata = new Dictionary<string, object>
        {
            { "title", "Test Video" }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("Unknown");
    }

    [Fact]
    public void ApplyNamingScheme_WithNoTokens_ReturnsTemplate()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "fixed_name.mp4" };
        var metadata = new Dictionary<string, object>
        {
            { "title", "Test Video" }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("fixed_name.mp4");
    }

    [Fact]
    public void ApplyNamingScheme_WithUnknownToken_LeavesTokenIntact()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{unknown_token}" };
        var metadata = new Dictionary<string, object>
        {
            { "title", "Test Video" }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("{unknown_token}");
    }

    [Fact]
    public void ApplyNamingScheme_WithMalformedToken_LeavesIntact()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{title" };
        var metadata = new Dictionary<string, object>
        {
            { "title", "Test Video" }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("{title");
    }

    [Fact]
    public void ApplyNamingScheme_WithEscapedBraces_PreservesBraces()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{{literal}} {title}" };
        var metadata = new Dictionary<string, object>
        {
            { "title", "Test Video" }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("{literal} Test Video");
    }

    [Fact]
    public void ApplyNamingScheme_WithEmptyMetadata_UsesDefaults()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{title}.{ext}" };
        var metadata = new Dictionary<string, object>();

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("Unknown.Unknown");
    }

    [Fact]
    public void ApplyNamingScheme_WithNullMetadata_ThrowsArgumentNullException()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{title}" };

        // Act
        Action act = () => _namingService.ApplyNamingScheme(scheme, null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void ApplyNamingScheme_WithNullScheme_ThrowsArgumentNullException()
    {
        // Arrange
        var metadata = new Dictionary<string, object> { { "title", "Test" } };

        // Act
        Action act = () => _namingService.ApplyNamingScheme(null!, metadata);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    #endregion

    #region Date Formatting Tests

    [Fact]
    public void ApplyNamingScheme_WithDateString_ParsesAndFormats()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{upload_date}" };
        var metadata = new Dictionary<string, object>
        {
            { "upload_date", "20251222" }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("20251222");
    }

    [Fact]
    public void ApplyNamingScheme_WithInvalidDateString_UsesOriginal()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{upload_date}" };
        var metadata = new Dictionary<string, object>
        {
            { "upload_date", "invalid-date" }
        };

        // Act
        var result = _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        result.Should().Be("invalid-date");
    }

    #endregion

    #region Logging Tests

    [Fact]
    public void ApplyNamingScheme_LogsDebugInformation()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{title}" };
        var metadata = new Dictionary<string, object>
        {
            { "title", "Test Video" }
        };

        // Act
        _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        _mockLogger.Verify(
            x => x.LogDebug(It.IsAny<string>(), It.IsAny<object[]>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public void ApplyNamingScheme_WithInvalidInput_LogsWarning()
    {
        // Arrange
        var scheme = new NamingScheme { Template = "{title}" };
        var metadata = new Dictionary<string, object>
        {
            { "title", "" }
        };

        // Act
        _namingService.ApplyNamingScheme(scheme, metadata);

        // Assert
        _mockLogger.Verify(
            x => x.LogWarning(It.IsAny<string>(), It.IsAny<object[]>()),
            Times.AtLeastOnce);
    }

    #endregion

    #region GetAvailableTokens Tests

    [Fact]
    public void GetAvailableTokens_ReturnsAllSupportedTokens()
    {
        // Act
        var tokens = _namingService.GetAvailableTokens();

        // Assert
        tokens.Should().NotBeNull();
        tokens.Should().Contain(t => t.Name == "title");
        tokens.Should().Contain(t => t.Name == "uploader");
        tokens.Should().Contain(t => t.Name == "upload_date");
        tokens.Should().Contain(t => t.Name == "id");
        tokens.Should().Contain(t => t.Name == "resolution");
        tokens.Should().Contain(t => t.Name == "ext");
        tokens.Should().Contain(t => t.Name == "playlist_title");
        tokens.Should().Contain(t => t.Name == "playlist_index");
    }

    [Fact]
    public void GetAvailableTokens_TokensHaveDescriptions()
    {
        // Act
        var tokens = _namingService.GetAvailableTokens();

        // Assert
        tokens.Should().NotBeNull();
        tokens.Should().AllSatisfy(t =>
        {
            t.Name.Should().NotBeNullOrEmpty();
            t.Description.Should().NotBeNullOrEmpty();
        });
    }

    #endregion

    #region ValidateTemplate Tests

    [Fact]
    public void ValidateTemplate_WithValidTemplate_ReturnsTrue()
    {
        // Arrange
        var template = "{uploader}/{title}.{ext}";

        // Act
        var result = _namingService.ValidateTemplate(template);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void ValidateTemplate_WithEmptyTemplate_ReturnsFalse()
    {
        // Arrange
        var template = "";

        // Act
        var result = _namingService.ValidateTemplate(template);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain("Template cannot be empty");
    }

    [Fact]
    public void ValidateTemplate_WithMalformedToken_ReturnsFalse()
    {
        // Arrange
        var template = "{title";

        // Act
        var result = _namingService.ValidateTemplate(template);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("malformed"));
    }

    [Fact]
    public void ValidateTemplate_WithUnknownToken_ReturnsWarning()
    {
        // Arrange
        var template = "{unknown_token}";

        // Act
        var result = _namingService.ValidateTemplate(template);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Warnings.Should().Contain(w => w.Contains("unknown"));
    }

    #endregion
}
