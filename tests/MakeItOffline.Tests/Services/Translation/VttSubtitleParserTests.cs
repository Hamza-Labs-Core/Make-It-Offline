using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using MakeItOffline.Models.Translation;
using MakeItOffline.Services.Translation;
using Xunit;

namespace MakeItOffline.Tests.Services.Translation;

public class VttSubtitleParserTests : IDisposable
{
    private readonly VttSubtitleParser _parser;
    private readonly string _tempDirectory;

    public VttSubtitleParserTests()
    {
        _parser = new VttSubtitleParser();
        _tempDirectory = Path.Combine(Path.GetTempPath(), $"vtt_tests_{Guid.NewGuid()}");
        Directory.CreateDirectory(_tempDirectory);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, true);
        }
    }

    [Fact]
    public void SupportsFormat_ShouldReturnTrueForVtt()
    {
        Assert.True(_parser.SupportsFormat("vtt"));
        Assert.True(_parser.SupportsFormat("VTT"));
        Assert.True(_parser.SupportsFormat(".vtt"));
        Assert.False(_parser.SupportsFormat("srt"));
        Assert.False(_parser.SupportsFormat("ass"));
    }

    [Fact]
    public async Task ParseAsync_ShouldParseBasicVttFile()
    {
        // Arrange
        var vttContent = @"WEBVTT

00:00:01.000 --> 00:00:04.000
First cue text

00:00:05.500 --> 00:00:08.500
Second cue text";

        var filePath = Path.Combine(_tempDirectory, "basic.vtt");
        await File.WriteAllTextAsync(filePath, vttContent);

        // Act
        var document = await _parser.ParseAsync(filePath);

        // Assert
        Assert.NotNull(document);
        Assert.Equal("vtt", document.Format);
        Assert.Equal(2, document.Entries.Count);

        var first = document.Entries[0];
        Assert.Equal(TimeSpan.FromSeconds(1), first.StartTime);
        Assert.Equal(TimeSpan.FromSeconds(4), first.EndTime);
        Assert.Equal("First cue text", first.Text);
    }

    [Fact]
    public async Task ParseAsync_ShouldParseVttWithDescription()
    {
        // Arrange
        var vttContent = @"WEBVTT - This is a description

00:00:01.000 --> 00:00:02.000
Text";

        var filePath = Path.Combine(_tempDirectory, "with_description.vtt");
        await File.WriteAllTextAsync(filePath, vttContent);

        // Act
        var document = await _parser.ParseAsync(filePath);

        // Assert
        Assert.Equal("This is a description", document.Metadata["Description"]);
        Assert.Single(document.Entries);
    }

    [Fact]
    public async Task ParseAsync_ShouldParseCueIdentifiers()
    {
        // Arrange
        var vttContent = @"WEBVTT

cue-001
00:00:01.000 --> 00:00:02.000
Text with identifier";

        var filePath = Path.Combine(_tempDirectory, "with_id.vtt");
        await File.WriteAllTextAsync(filePath, vttContent);

        // Act
        var document = await _parser.ParseAsync(filePath);

        // Assert
        Assert.Single(document.Entries);
        Assert.Equal("cue-001", document.Entries[0].Properties["CueId"]);
    }

    [Fact]
    public async Task ParseAsync_ShouldParseCueSettings()
    {
        // Arrange
        var vttContent = @"WEBVTT

00:00:01.000 --> 00:00:02.000 position:50% align:center size:75%
Text with settings";

        var filePath = Path.Combine(_tempDirectory, "with_settings.vtt");
        await File.WriteAllTextAsync(filePath, vttContent);

        // Act
        var document = await _parser.ParseAsync(filePath);

        // Assert
        var entry = document.Entries[0];
        Assert.Equal("50%", entry.Properties["position"]);
        Assert.Equal("center", entry.Properties["align"]);
        Assert.Equal("75%", entry.Properties["size"]);
    }

    [Fact]
    public async Task ParseAsync_ShouldSkipNoteBlocks()
    {
        // Arrange
        var vttContent = @"WEBVTT

NOTE
This is a comment that should be ignored

00:00:01.000 --> 00:00:02.000
Actual content

NOTE Another comment

00:00:03.000 --> 00:00:04.000
More content";

        var filePath = Path.Combine(_tempDirectory, "with_notes.vtt");
        await File.WriteAllTextAsync(filePath, vttContent);

        // Act
        var document = await _parser.ParseAsync(filePath);

        // Assert
        Assert.Equal(2, document.Entries.Count);
        Assert.Equal("Actual content", document.Entries[0].Text);
        Assert.Equal("More content", document.Entries[1].Text);
    }

    [Fact]
    public async Task ParseAsync_ShouldParseStyleBlock()
    {
        // Arrange
        var vttContent = @"WEBVTT

STYLE
::cue {
  background-color: black;
  color: white;
}

00:00:01.000 --> 00:00:02.000
Text after style";

        var filePath = Path.Combine(_tempDirectory, "with_style.vtt");
        await File.WriteAllTextAsync(filePath, vttContent);

        // Act
        var document = await _parser.ParseAsync(filePath);

        // Assert
        Assert.Single(document.Entries);
        Assert.Contains("background-color: black", document.Metadata["STYLES"]);
    }

    [Fact]
    public async Task ParseAsync_ShouldHandleMultilineText()
    {
        // Arrange
        var vttContent = @"WEBVTT

00:00:01.000 --> 00:00:02.000
Line 1
Line 2
Line 3";

        var filePath = Path.Combine(_tempDirectory, "multiline.vtt");
        await File.WriteAllTextAsync(filePath, vttContent);

        // Act
        var document = await _parser.ParseAsync(filePath);

        // Assert
        var text = document.Entries[0].Text;
        Assert.Contains("Line 1", text);
        Assert.Contains("Line 2", text);
        Assert.Contains("Line 3", text);
    }

    [Fact]
    public async Task ParseAsync_ShouldHandleHoursInTime()
    {
        // Arrange
        var vttContent = @"WEBVTT

01:23:45.678 --> 02:34:56.789
Long video text";

        var filePath = Path.Combine(_tempDirectory, "with_hours.vtt");
        await File.WriteAllTextAsync(filePath, vttContent);

        // Act
        var document = await _parser.ParseAsync(filePath);

        // Assert
        var entry = document.Entries[0];
        Assert.Equal(new TimeSpan(0, 1, 23, 45, 678), entry.StartTime);
        Assert.Equal(new TimeSpan(0, 2, 34, 56, 789), entry.EndTime);
    }

    [Fact]
    public async Task ParseAsync_ShouldThrowForMissingWebVttHeader()
    {
        // Arrange
        var vttContent = @"00:00:01.000 --> 00:00:02.000
No WEBVTT header";

        var filePath = Path.Combine(_tempDirectory, "no_header.vtt");
        await File.WriteAllTextAsync(filePath, vttContent);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => _parser.ParseAsync(filePath));
    }

    [Fact]
    public async Task WriteAsync_ShouldWriteValidVttFile()
    {
        // Arrange
        var document = new SubtitleDocument
        {
            Format = "vtt",
            Entries = new()
            {
                new SubtitleEntry
                {
                    Index = 1,
                    StartTime = TimeSpan.FromSeconds(1),
                    EndTime = TimeSpan.FromSeconds(2),
                    Text = "First cue"
                },
                new SubtitleEntry
                {
                    Index = 2,
                    StartTime = TimeSpan.FromSeconds(3),
                    EndTime = TimeSpan.FromSeconds(4),
                    Text = "Second cue",
                    Properties = { ["position"] = "50%", ["align"] = "center" }
                }
            }
        };

        var outputPath = Path.Combine(_tempDirectory, "output.vtt");

        // Act
        await _parser.WriteAsync(document, outputPath);

        // Assert
        var content = await File.ReadAllTextAsync(outputPath);
        Assert.StartsWith("WEBVTT", content);
        Assert.Contains("00:00:01.000 --> 00:00:02.000", content);
        Assert.Contains("First cue", content);
        Assert.Contains("position:50% align:center", content);
    }

    [Fact]
    public async Task WriteAsync_ShouldPreserveCueIdentifiers()
    {
        // Arrange
        var document = new SubtitleDocument
        {
            Format = "vtt",
            Entries = new()
            {
                new SubtitleEntry
                {
                    Index = 1,
                    StartTime = TimeSpan.FromSeconds(1),
                    EndTime = TimeSpan.FromSeconds(2),
                    Text = "Text",
                    Properties = { ["CueId"] = "my-cue-001" }
                }
            }
        };

        var outputPath = Path.Combine(_tempDirectory, "output_with_id.vtt");

        // Act
        await _parser.WriteAsync(document, outputPath);
        var reloaded = await _parser.ParseAsync(outputPath);

        // Assert
        Assert.Equal("my-cue-001", reloaded.Entries[0].Properties["CueId"]);
    }

    [Fact]
    public async Task WriteAsync_ShouldPreserveStyles()
    {
        // Arrange
        var document = new SubtitleDocument
        {
            Format = "vtt",
            Metadata = { ["STYLES"] = "::cue { color: red; }" },
            Entries = new()
            {
                new SubtitleEntry
                {
                    Index = 1,
                    StartTime = TimeSpan.FromSeconds(1),
                    EndTime = TimeSpan.FromSeconds(2),
                    Text = "Text"
                }
            }
        };

        var outputPath = Path.Combine(_tempDirectory, "output_with_style.vtt");

        // Act
        await _parser.WriteAsync(document, outputPath);

        // Assert
        var content = await File.ReadAllTextAsync(outputPath);
        Assert.Contains("STYLE", content);
        Assert.Contains("color: red", content);
    }

    [Fact]
    public async Task ParseAndWrite_ShouldPreserveContent()
    {
        // Arrange
        var originalPath = Path.Combine(_tempDirectory, "original.vtt");
        var outputPath = Path.Combine(_tempDirectory, "roundtrip.vtt");

        var originalContent = @"WEBVTT - Test File

cue-1
00:00:01.500 --> 00:00:04.750 position:50%
Original text
with multiple lines

cue-2
00:00:05.000 --> 00:00:08.250 align:center size:80%
Second cue";

        await File.WriteAllTextAsync(originalPath, originalContent);

        // Act
        var document = await _parser.ParseAsync(originalPath);
        await _parser.WriteAsync(document, outputPath);
        var reloadedDoc = await _parser.ParseAsync(outputPath);

        // Assert
        Assert.Equal(document.Entries.Count, reloadedDoc.Entries.Count);
        for (int i = 0; i < document.Entries.Count; i++)
        {
            var original = document.Entries[i];
            var reloaded = reloadedDoc.Entries[i];

            Assert.Equal(original.StartTime, reloaded.StartTime);
            Assert.Equal(original.EndTime, reloaded.EndTime);
            Assert.Equal(original.Text, reloaded.Text);

            // Check if CueId is preserved
            if (original.Properties.TryGetValue("CueId", out var originalId))
            {
                Assert.Equal(originalId, reloaded.Properties["CueId"]);
            }
        }
    }
}