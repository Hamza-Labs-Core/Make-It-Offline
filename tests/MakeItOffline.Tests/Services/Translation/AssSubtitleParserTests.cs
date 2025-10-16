using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using MakeItOffline.Models.Translation;
using MakeItOffline.Services.Translation;
using Xunit;

namespace MakeItOffline.Tests.Services.Translation;

public class AssSubtitleParserTests : IDisposable
{
    private readonly AssSubtitleParser _parser;
    private readonly string _tempDirectory;

    public AssSubtitleParserTests()
    {
        _parser = new AssSubtitleParser();
        _tempDirectory = Path.Combine(Path.GetTempPath(), $"ass_tests_{Guid.NewGuid()}");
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
    public void SupportsFormat_ShouldReturnTrueForAss()
    {
        Assert.True(_parser.SupportsFormat("ass"));
        Assert.True(_parser.SupportsFormat("ASS"));
        Assert.True(_parser.SupportsFormat(".ass"));
        Assert.True(_parser.SupportsFormat("ssa"));
        Assert.True(_parser.SupportsFormat("SSA"));
        Assert.True(_parser.SupportsFormat(".ssa"));
        Assert.False(_parser.SupportsFormat("srt"));
        Assert.False(_parser.SupportsFormat("vtt"));
    }

    [Fact]
    public async Task ParseAsync_ShouldParseBasicAssFile()
    {
        // Arrange
        var assContent = @"[Script Info]
Title: Test Subtitle
ScriptType: v4.00+

[V4+ Styles]
Format: Name, Fontname, Fontsize, PrimaryColour, SecondaryColour, OutlineColour, BackColour, Bold, Italic, Underline, StrikeOut, ScaleX, ScaleY, Spacing, Angle, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV, Encoding
Style: Default,Arial,20,&H00FFFFFF,&H000000FF,&H00000000,&H00000000,0,0,0,0,100,100,0,0,1,0,0,2,10,10,10,1

[Events]
Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text
Dialogue: 0,0:00:01.00,0:00:04.00,Default,,0,0,0,,First dialogue line
Dialogue: 0,0:00:05.50,0:00:08.50,Default,,0,0,0,,Second dialogue line";

        var filePath = Path.Combine(_tempDirectory, "basic.ass");
        await File.WriteAllTextAsync(filePath, assContent);

        // Act
        var document = await _parser.ParseAsync(filePath);

        // Assert
        Assert.NotNull(document);
        Assert.Equal("ass", document.Format);
        Assert.Equal(2, document.Entries.Count);

        var first = document.Entries[0];
        Assert.Equal(TimeSpan.FromSeconds(1), first.StartTime);
        Assert.Equal(TimeSpan.FromSeconds(4), first.EndTime);
        Assert.Equal("First dialogue line", first.Text);
        Assert.Equal("Default", first.Style);
    }

    [Fact]
    public async Task ParseAsync_ShouldParseMetadata()
    {
        // Arrange
        var assContent = @"[Script Info]
Title: My Awesome Video
Original Script: John Doe
Script Updated By: Jane Smith
ScriptType: v4.00+
PlayResX: 1920
PlayResY: 1080

[Events]
Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text
Dialogue: 0,0:00:01.00,0:00:02.00,Default,,0,0,0,,Test";

        var filePath = Path.Combine(_tempDirectory, "metadata.ass");
        await File.WriteAllTextAsync(filePath, assContent);

        // Act
        var document = await _parser.ParseAsync(filePath);

        // Assert
        Assert.Equal("My Awesome Video", document.Metadata["Title"]);
        Assert.Equal("John Doe", document.Metadata["Original Script"]);
        Assert.Equal("Jane Smith", document.Metadata["Script Updated By"]);
        Assert.Equal("1920", document.Metadata["PlayResX"]);
        Assert.Equal("1080", document.Metadata["PlayResY"]);
    }

    [Fact]
    public async Task ParseAsync_ShouldParseMultipleStyles()
    {
        // Arrange
        var assContent = @"[Script Info]
ScriptType: v4.00+

[V4+ Styles]
Format: Name, Fontname, Fontsize, PrimaryColour, SecondaryColour, OutlineColour, BackColour, Bold, Italic, Underline, StrikeOut, ScaleX, ScaleY, Spacing, Angle, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV, Encoding
Style: Default,Arial,20,&H00FFFFFF,&H000000FF,&H00000000,&H00000000,0,0,0,0,100,100,0,0,1,0,0,2,10,10,10,1
Style: Title,Times New Roman,28,&H00FFFF00,&H000000FF,&H00000000,&H00000000,1,0,0,0,100,100,0,0,1,0,0,5,10,10,10,1

[Events]
Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text
Dialogue: 0,0:00:01.00,0:00:02.00,Default,,0,0,0,,Regular text
Dialogue: 0,0:00:03.00,0:00:04.00,Title,,0,0,0,,Title text";

        var filePath = Path.Combine(_tempDirectory, "styles.ass");
        await File.WriteAllTextAsync(filePath, assContent);

        // Act
        var document = await _parser.ParseAsync(filePath);

        // Assert
        Assert.Equal(2, document.Entries.Count);
        Assert.Equal("Default", document.Entries[0].Style);
        Assert.Equal("Title", document.Entries[1].Style);
        Assert.Contains("Default,Arial,20", document.Metadata["Styles"]);
        Assert.Contains("Title,Times New Roman,28", document.Metadata["Styles"]);
    }

    [Fact]
    public async Task ParseAsync_ShouldHandleLineBreaksAndFormatting()
    {
        // Arrange
        var assContent = @"[Script Info]
ScriptType: v4.00+

[Events]
Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text
Dialogue: 0,0:00:01.00,0:00:02.00,Default,,0,0,0,,Line 1\NLine 2\nLine 3
Dialogue: 0,0:00:03.00,0:00:04.00,Default,,0,0,0,,{\i1}Italic text{\i0} normal text
Dialogue: 0,0:00:05.00,0:00:06.00,Default,,0,0,0,,{\b1}Bold{\b0} and {\u1}underline{\u0}";

        var filePath = Path.Combine(_tempDirectory, "formatting.ass");
        await File.WriteAllTextAsync(filePath, assContent);

        // Act
        var document = await _parser.ParseAsync(filePath);

        // Assert
        Assert.Equal(3, document.Entries.Count);

        // Check line breaks are converted
        var first = document.Entries[0].Text;
        Assert.Contains("Line 1", first);
        Assert.Contains("Line 2", first);
        Assert.Contains("Line 3", first);

        // Check formatting tags are stripped
        var second = document.Entries[1].Text;
        Assert.Equal("Italic text normal text", second);

        var third = document.Entries[2].Text;
        Assert.Equal("Bold and underline", third);
    }

    [Fact]
    public async Task ParseAsync_ShouldHandleCommentLines()
    {
        // Arrange
        var assContent = @"[Script Info]
ScriptType: v4.00+

[Events]
Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text
Dialogue: 0,0:00:01.00,0:00:02.00,Default,,0,0,0,,Normal dialogue
Comment: 0,0:00:03.00,0:00:04.00,Default,,0,0,0,,This should be skipped
Dialogue: 0,0:00:05.00,0:00:06.00,Default,,0,0,0,,Another dialogue";

        var filePath = Path.Combine(_tempDirectory, "comments.ass");
        await File.WriteAllTextAsync(filePath, assContent);

        // Act
        var document = await _parser.ParseAsync(filePath);

        // Assert
        Assert.Equal(2, document.Entries.Count);
        Assert.Equal("Normal dialogue", document.Entries[0].Text);
        Assert.Equal("Another dialogue", document.Entries[1].Text);
    }

    [Fact]
    public async Task ParseAsync_ShouldHandleTextWithCommas()
    {
        // Arrange
        var assContent = @"[Script Info]
ScriptType: v4.00+

[Events]
Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text
Dialogue: 0,0:00:01.00,0:00:02.00,Default,,0,0,0,,Hello, world! This is a test, with commas.";

        var filePath = Path.Combine(_tempDirectory, "commas.ass");
        await File.WriteAllTextAsync(filePath, assContent);

        // Act
        var document = await _parser.ParseAsync(filePath);

        // Assert
        Assert.Single(document.Entries);
        Assert.Equal("Hello, world! This is a test, with commas.", document.Entries[0].Text);
    }

    [Fact]
    public async Task ParseAsync_ShouldHandleEffectsAndMargins()
    {
        // Arrange
        var assContent = @"[Script Info]
ScriptType: v4.00+

[Events]
Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text
Dialogue: 0,0:00:01.00,0:00:02.00,Default,Speaker1,50,50,30,Scroll up,Text with effects";

        var filePath = Path.Combine(_tempDirectory, "effects.ass");
        await File.WriteAllTextAsync(filePath, assContent);

        // Act
        var document = await _parser.ParseAsync(filePath);

        // Assert
        Assert.Single(document.Entries);
        var entry = document.Entries[0];
        Assert.Equal("Text with effects", entry.Text);
        Assert.Equal("Speaker1", entry.Properties["Name"]);
        Assert.Equal("Scroll up", entry.Properties["Effect"]);
        Assert.Equal("50", entry.Properties["MarginL"]);
        Assert.Equal("50", entry.Properties["MarginR"]);
        Assert.Equal("30", entry.Properties["MarginV"]);
    }

    [Fact]
    public async Task ParseAsync_ShouldHandleLayerOrdering()
    {
        // Arrange
        var assContent = @"[Script Info]
ScriptType: v4.00+

[Events]
Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text
Dialogue: 2,0:00:01.00,0:00:02.00,Default,,0,0,0,,Layer 2
Dialogue: 0,0:00:01.00,0:00:02.00,Default,,0,0,0,,Layer 0
Dialogue: 1,0:00:01.00,0:00:02.00,Default,,0,0,0,,Layer 1";

        var filePath = Path.Combine(_tempDirectory, "layers.ass");
        await File.WriteAllTextAsync(filePath, assContent);

        // Act
        var document = await _parser.ParseAsync(filePath);

        // Assert
        Assert.Equal(3, document.Entries.Count);
        // Entries should be sorted by time, then by their original order
        Assert.Equal("Layer 2", document.Entries[0].Text);
        Assert.Equal("2", document.Entries[0].Properties["Layer"]);
    }

    [Fact]
    public async Task ParseAsync_ShouldHandleSsaFormat()
    {
        // Arrange
        var ssaContent = @"[Script Info]
Title: SSA Test
ScriptType: v4.00

[V4 Styles]
Format: Name, Fontname, Fontsize, PrimaryColour, SecondaryColour, TertiaryColour, BackColour, Bold, Italic, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV, AlphaLevel, Encoding
Style: Default,Arial,20,16777215,255,0,0,0,0,1,0,0,2,10,10,10,0,1

[Events]
Format: Marked, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text
Dialogue: Marked=0,0:00:01.00,0:00:02.00,Default,,0,0,0,,SSA format text";

        var filePath = Path.Combine(_tempDirectory, "test.ssa");
        await File.WriteAllTextAsync(filePath, ssaContent);

        // Act
        var document = await _parser.ParseAsync(filePath);

        // Assert
        Assert.Single(document.Entries);
        Assert.Equal("SSA format text", document.Entries[0].Text);
    }

    [Fact]
    public async Task WriteAsync_ShouldWriteValidAssFile()
    {
        // Arrange
        var document = new SubtitleDocument
        {
            Format = "ass",
            Metadata = { ["Title"] = "Test Output" },
            Entries = new()
            {
                new SubtitleEntry
                {
                    Index = 1,
                    StartTime = TimeSpan.FromSeconds(1),
                    EndTime = TimeSpan.FromSeconds(2),
                    Text = "First subtitle",
                    Style = "Default"
                },
                new SubtitleEntry
                {
                    Index = 2,
                    StartTime = TimeSpan.FromSeconds(3),
                    EndTime = TimeSpan.FromSeconds(4),
                    Text = $"Second subtitle{Environment.NewLine}with multiple lines",
                    Style = "Default"
                }
            }
        };

        var outputPath = Path.Combine(_tempDirectory, "output.ass");

        // Act
        await _parser.WriteAsync(document, outputPath);

        // Assert
        Assert.True(File.Exists(outputPath));
        var content = await File.ReadAllTextAsync(outputPath);
        Assert.Contains("[Script Info]", content);
        Assert.Contains("[Events]", content);
        Assert.Contains("Dialogue:", content);
        Assert.Contains("First subtitle", content);
        Assert.Contains("Second subtitle", content);
    }

    [Fact]
    public async Task WriteAsync_ShouldPreserveProperties()
    {
        // Arrange
        var document = new SubtitleDocument
        {
            Format = "ass",
            Entries = new()
            {
                new SubtitleEntry
                {
                    Index = 1,
                    StartTime = TimeSpan.FromSeconds(1),
                    EndTime = TimeSpan.FromSeconds(2),
                    Text = "Text with properties",
                    Style = "Custom",
                    Properties =
                    {
                        ["Layer"] = "2",
                        ["Name"] = "Speaker",
                        ["Effect"] = "Fade",
                        ["MarginL"] = "20",
                        ["MarginR"] = "20",
                        ["MarginV"] = "15"
                    }
                }
            }
        };

        var outputPath = Path.Combine(_tempDirectory, "properties.ass");

        // Act
        await _parser.WriteAsync(document, outputPath);
        var reloaded = await _parser.ParseAsync(outputPath);

        // Assert
        var entry = reloaded.Entries[0];
        Assert.Equal("2", entry.Properties["Layer"]);
        Assert.Equal("Speaker", entry.Properties["Name"]);
        Assert.Equal("Fade", entry.Properties["Effect"]);
        Assert.Equal("20", entry.Properties["MarginL"]);
        Assert.Equal("20", entry.Properties["MarginR"]);
        Assert.Equal("15", entry.Properties["MarginV"]);
    }

    [Fact]
    public async Task WriteAsync_ShouldPreserveStyles()
    {
        // Arrange
        var styleData = @"Style: Default,Arial,20,&H00FFFFFF,&H000000FF,&H00000000,&H00000000,0,0,0,0,100,100,0,0,1,0,0,2,10,10,10,1
Style: Title,Times New Roman,28,&H00FFFF00,&H000000FF,&H00000000,&H00000000,1,0,0,0,100,100,0,0,1,0,0,5,10,10,10,1";

        var document = new SubtitleDocument
        {
            Format = "ass",
            Metadata = { ["Styles"] = styleData },
            Entries = new()
            {
                new SubtitleEntry
                {
                    Index = 1,
                    StartTime = TimeSpan.FromSeconds(1),
                    EndTime = TimeSpan.FromSeconds(2),
                    Text = "Default style text",
                    Style = "Default"
                },
                new SubtitleEntry
                {
                    Index = 2,
                    StartTime = TimeSpan.FromSeconds(3),
                    EndTime = TimeSpan.FromSeconds(4),
                    Text = "Title style text",
                    Style = "Title"
                }
            }
        };

        var outputPath = Path.Combine(_tempDirectory, "styles_output.ass");

        // Act
        await _parser.WriteAsync(document, outputPath);

        // Assert
        var content = await File.ReadAllTextAsync(outputPath);
        Assert.Contains("[V4+ Styles]", content);
        Assert.Contains("Style: Default,Arial,20", content);
        Assert.Contains("Style: Title,Times New Roman,28", content);
    }

    [Fact]
    public async Task ParseAsync_ShouldHandleMissingFormatLine()
    {
        // Arrange
        var assContent = @"[Script Info]
ScriptType: v4.00+

[Events]
Dialogue: 0,0:00:01.00,0:00:02.00,Default,,0,0,0,,Text without format line";

        var filePath = Path.Combine(_tempDirectory, "no_format.ass");
        await File.WriteAllTextAsync(filePath, assContent);

        // Act
        var document = await _parser.ParseAsync(filePath);

        // Assert
        // Without format line, parser won't know how to parse dialogue entries
        Assert.Empty(document.Entries);
    }

    [Fact]
    public async Task ParseAsync_ShouldThrowForNonExistentFile()
    {
        // Arrange
        var filePath = Path.Combine(_tempDirectory, "nonexistent.ass");

        // Act & Assert
        await Assert.ThrowsAsync<FileNotFoundException>(() => _parser.ParseAsync(filePath));
    }

    [Fact]
    public async Task ParseAndWrite_ShouldPreserveContent()
    {
        // Arrange
        var originalPath = Path.Combine(_tempDirectory, "original.ass");
        var outputPath = Path.Combine(_tempDirectory, "roundtrip.ass");

        var originalContent = @"[Script Info]
Title: Round Trip Test
ScriptType: v4.00+

[V4+ Styles]
Format: Name, Fontname, Fontsize, PrimaryColour, SecondaryColour, OutlineColour, BackColour, Bold, Italic, Underline, StrikeOut, ScaleX, ScaleY, Spacing, Angle, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV, Encoding
Style: Default,Arial,20,&H00FFFFFF,&H000000FF,&H00000000,&H00000000,0,0,0,0,100,100,0,0,1,0,0,2,10,10,10,1

[Events]
Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text
Dialogue: 0,0:00:01.50,0:00:04.75,Default,Speaker,0,0,0,Fade,Original text\Nwith line breaks
Dialogue: 1,0:00:05.00,0:00:08.25,Default,,0,0,0,,Second entry";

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
            Assert.Equal(original.Style, reloaded.Style);
        }
    }
}