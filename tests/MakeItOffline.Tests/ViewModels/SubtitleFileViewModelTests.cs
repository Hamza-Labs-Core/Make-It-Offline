using FluentAssertions;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.ViewModels;
using Xunit;

namespace MakeItOffline.Tests.ViewModels;

public class SubtitleFileViewModelTests
{
    [Fact]
    public void Constructor_ShouldInitializeFromSubtitleFile()
    {
        // Arrange
        var subtitleFile = new SubtitleFile
        {
            Id = 1,
            LanguageCode = "en",
            LanguageName = "English",
            FilePath = "/path/to/test.srt",
            Format = "srt",
            FileSizeBytes = 2048,
            EntryCount = 100
        };

        // Act
        var viewModel = new SubtitleFileViewModel(subtitleFile);

        // Assert
        viewModel.Id.Should().Be(1);
        viewModel.FileName.Should().Be("test.srt");
        viewModel.Language.Should().Be("en");
        viewModel.LanguageName.Should().Be("English");
        viewModel.FileSize.Should().Be(2048);
        viewModel.Format.Should().Be("SRT");
        viewModel.EntryCount.Should().Be(100);
        viewModel.Status.Should().Be(TranslationStatus.Pending);
        viewModel.Progress.Should().Be(0);
    }

    [Fact]
    public void Constructor_WithLanguageNameNull_ShouldUseUpperCaseCode()
    {
        // Arrange
        var subtitleFile = new SubtitleFile
        {
            Id = 1,
            LanguageCode = "fr",
            LanguageName = null,
            FilePath = "/path/to/test.srt",
            Format = "srt",
            FileSizeBytes = 1024
        };

        // Act
        var viewModel = new SubtitleFileViewModel(subtitleFile);

        // Assert
        viewModel.LanguageName.Should().Be("FR");
    }

    [Fact]
    public void Status_ShouldBeObservable()
    {
        // Arrange
        var subtitleFile = new SubtitleFile
        {
            Id = 1,
            LanguageCode = "en",
            FilePath = "test.srt",
            Format = "srt",
            FileSizeBytes = 1024
        };
        var viewModel = new SubtitleFileViewModel(subtitleFile);

        // Act
        viewModel.Status = TranslationStatus.InProgress;

        // Assert
        viewModel.Status.Should().Be(TranslationStatus.InProgress);
    }

    [Fact]
    public void Progress_ShouldBeObservable()
    {
        // Arrange
        var subtitleFile = new SubtitleFile
        {
            Id = 1,
            LanguageCode = "en",
            FilePath = "test.srt",
            Format = "srt",
            FileSizeBytes = 1024
        };
        var viewModel = new SubtitleFileViewModel(subtitleFile);

        // Act
        viewModel.Progress = 50.5;

        // Assert
        viewModel.Progress.Should().Be(50.5);
    }

    [Fact]
    public void ErrorMessage_ShouldBeObservable()
    {
        // Arrange
        var subtitleFile = new SubtitleFile
        {
            Id = 1,
            LanguageCode = "en",
            FilePath = "test.srt",
            Format = "srt",
            FileSizeBytes = 1024
        };
        var viewModel = new SubtitleFileViewModel(subtitleFile);

        // Act
        viewModel.ErrorMessage = "Translation failed";

        // Assert
        viewModel.ErrorMessage.Should().Be("Translation failed");
    }

    [Fact]
    public void GetSubtitleFile_ShouldReturnOriginalFile()
    {
        // Arrange
        var subtitleFile = new SubtitleFile
        {
            Id = 1,
            LanguageCode = "en",
            FilePath = "test.srt",
            Format = "srt",
            FileSizeBytes = 1024
        };
        var viewModel = new SubtitleFileViewModel(subtitleFile);

        // Act
        var result = viewModel.GetSubtitleFile();

        // Assert
        result.Should().BeSameAs(subtitleFile);
    }

    [Fact]
    public void GetFormattedFileSize_ShouldReturnFormattedString()
    {
        // Arrange
        var subtitleFile = new SubtitleFile
        {
            Id = 1,
            LanguageCode = "en",
            FilePath = "test.srt",
            Format = "srt",
            FileSizeBytes = 2048 // 2 KB
        };
        var viewModel = new SubtitleFileViewModel(subtitleFile);

        // Act
        var result = viewModel.GetFormattedFileSize();

        // Assert
        result.Should().Be("2 KB");
    }

    [Fact]
    public void Format_ShouldBeUpperCase()
    {
        // Arrange
        var subtitleFile = new SubtitleFile
        {
            Id = 1,
            LanguageCode = "en",
            FilePath = "test.vtt",
            Format = "vtt",
            FileSizeBytes = 1024
        };

        // Act
        var viewModel = new SubtitleFileViewModel(subtitleFile);

        // Assert
        viewModel.Format.Should().Be("VTT");
    }
}
