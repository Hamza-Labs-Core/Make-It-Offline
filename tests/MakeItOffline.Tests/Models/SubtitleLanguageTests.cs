using System.Linq;
using MakeItOffline.Avalonia.Models;
using Xunit;

namespace MakeItOffline.Tests.Models;

/// <summary>
/// Unit tests for SubtitleLanguage model
/// </summary>
public class SubtitleLanguageTests
{
    [Fact]
    public void GetAllLanguages_ShouldReturnAllSupportedLanguages()
    {
        // Arrange & Act
        var languages = SubtitleLanguage.GetAllLanguages();

        // Assert
        Assert.NotNull(languages);
        Assert.NotEmpty(languages);
        Assert.True(languages.Count >= 60, "Should have at least 60 languages");

        // Verify common languages are present
        Assert.Contains(languages, l => l.Code == "en");
        Assert.Contains(languages, l => l.Code == "es");
        Assert.Contains(languages, l => l.Code == "fr");
        Assert.Contains(languages, l => l.Code == "de");
        Assert.Contains(languages, l => l.Code == "ja");
        Assert.Contains(languages, l => l.Code == "zh");
    }

    [Theory]
    [InlineData("en", "English")]
    [InlineData("es", "Spanish")]
    [InlineData("fr", "French")]
    [InlineData("de", "German")]
    [InlineData("ja", "Japanese")]
    [InlineData("zh", "Chinese (Simplified)")]
    public void GetByCode_ShouldReturnCorrectLanguage(string code, string expectedName)
    {
        // Arrange & Act
        var language = SubtitleLanguage.GetByCode(code);

        // Assert
        Assert.NotNull(language);
        Assert.Equal(code, language.Code);
        Assert.Equal(expectedName, language.Name);
    }

    [Fact]
    public void GetByCode_WithInvalidCode_ShouldReturnNull()
    {
        // Arrange & Act
        var language = SubtitleLanguage.GetByCode("invalid");

        // Assert
        Assert.Null(language);
    }

    [Fact]
    public void GetByCode_ShouldBeCaseInsensitive()
    {
        // Arrange & Act
        var lowerCase = SubtitleLanguage.GetByCode("en");
        var upperCase = SubtitleLanguage.GetByCode("EN");
        var mixedCase = SubtitleLanguage.GetByCode("En");

        // Assert
        Assert.NotNull(lowerCase);
        Assert.NotNull(upperCase);
        Assert.NotNull(mixedCase);
        Assert.Equal(lowerCase.Name, upperCase.Name);
        Assert.Equal(lowerCase.Name, mixedCase.Name);
    }

    [Theory]
    [InlineData("en", "English", "English", "English")]
    [InlineData("es", "Spanish", "Español", "Spanish (Español)")]
    [InlineData("fr", "French", "Français", "French (Français)")]
    public void GetDisplayName_ShouldFormatCorrectly(
        string code,
        string name,
        string nativeName,
        string expectedDisplay)
    {
        // Arrange
        var language = new SubtitleLanguage
        {
            Code = code,
            Name = name,
            NativeName = nativeName
        };

        // Act
        var displayName = language.GetDisplayName();

        // Assert
        Assert.Equal(expectedDisplay, displayName);
    }

    [Fact]
    public void GetDisplayName_WithNullNativeName_ShouldReturnName()
    {
        // Arrange
        var language = new SubtitleLanguage
        {
            Code = "en",
            Name = "English",
            NativeName = null
        };

        // Act
        var displayName = language.GetDisplayName();

        // Assert
        Assert.Equal("English", displayName);
    }

    [Fact]
    public void ToString_ShouldReturnDisplayName()
    {
        // Arrange
        var language = new SubtitleLanguage
        {
            Code = "es",
            Name = "Spanish",
            NativeName = "Español"
        };

        // Act
        var result = language.ToString();

        // Assert
        Assert.Equal("Spanish (Español)", result);
    }

    [Fact]
    public void Equals_WithSameCode_ShouldReturnTrue()
    {
        // Arrange
        var lang1 = new SubtitleLanguage { Code = "en", Name = "English" };
        var lang2 = new SubtitleLanguage { Code = "en", Name = "English" };

        // Act & Assert
        Assert.True(lang1.Equals(lang2));
        Assert.Equal(lang1.GetHashCode(), lang2.GetHashCode());
    }

    [Fact]
    public void Equals_WithDifferentCode_ShouldReturnFalse()
    {
        // Arrange
        var lang1 = new SubtitleLanguage { Code = "en", Name = "English" };
        var lang2 = new SubtitleLanguage { Code = "es", Name = "Spanish" };

        // Act & Assert
        Assert.False(lang1.Equals(lang2));
    }

    [Fact]
    public void Equals_ShouldBeCaseInsensitive()
    {
        // Arrange
        var lang1 = new SubtitleLanguage { Code = "en", Name = "English" };
        var lang2 = new SubtitleLanguage { Code = "EN", Name = "English" };

        // Act & Assert
        Assert.True(lang1.Equals(lang2));
    }

    [Theory]
    [InlineData(SubtitleFormat.SRT, "SRT")]
    [InlineData(SubtitleFormat.VTT, "VTT")]
    [InlineData(SubtitleFormat.ASS, "ASS")]
    [InlineData(SubtitleFormat.SSA, "SSA")]
    [InlineData(SubtitleFormat.SUB, "SUB")]
    [InlineData(SubtitleFormat.TTML, "TTML")]
    [InlineData(SubtitleFormat.Best, "Best")]
    public void SubtitleFormat_ShouldHaveCorrectValues(SubtitleFormat format, string expectedName)
    {
        // Act
        var name = format.ToString();

        // Assert
        Assert.Equal(expectedName, name);
    }

    [Fact]
    public void AllLanguages_ShouldHaveUniqueCode()
    {
        // Arrange & Act
        var languages = SubtitleLanguage.GetAllLanguages();
        var codes = languages.Select(l => l.Code.ToLowerInvariant()).ToList();

        // Assert
        Assert.Equal(codes.Count, codes.Distinct().Count());
    }

    [Fact]
    public void AllLanguages_ShouldHaveValidCodeFormat()
    {
        // Arrange & Act
        var languages = SubtitleLanguage.GetAllLanguages();

        // Assert
        foreach (var language in languages)
        {
            Assert.NotNull(language.Code);
            Assert.NotEmpty(language.Code);
            Assert.Matches(@"^[a-z]{2,3}(-[A-Z]{2})?$", language.Code);
        }
    }

    [Fact]
    public void AllLanguages_ShouldHaveNameAndCode()
    {
        // Arrange & Act
        var languages = SubtitleLanguage.GetAllLanguages();

        // Assert
        foreach (var language in languages)
        {
            Assert.NotNull(language.Code);
            Assert.NotEmpty(language.Code);
            Assert.NotNull(language.Name);
            Assert.NotEmpty(language.Name);
        }
    }
}
