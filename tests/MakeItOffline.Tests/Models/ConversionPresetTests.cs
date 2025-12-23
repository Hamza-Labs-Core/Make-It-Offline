using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using Xunit;

namespace MakeItOffline.Tests.Models;

public class ConversionPresetTests
{
    [Fact]
    public void ConversionPreset_WithValidData_ShouldBeValid()
    {
        // Arrange
        var preset = new ConversionPreset
        {
            Name = "Test Preset",
            OutputFormat = "mp4",
            VideoCodec = "libx264",
            AudioCodec = "aac"
        };

        // Act
        var isValid = preset.IsValid();

        // Assert
        isValid.Should().BeTrue();
    }

    [Fact]
    public void ConversionPreset_WithEmptyName_ShouldBeInvalid()
    {
        // Arrange
        var preset = new ConversionPreset
        {
            Name = "",
            OutputFormat = "mp4",
            VideoCodec = "libx264"
        };

        // Act
        var isValid = preset.IsValid();

        // Assert
        isValid.Should().BeFalse();
    }

    [Fact]
    public void ConversionPreset_WithWhitespaceName_ShouldBeInvalid()
    {
        // Arrange
        var preset = new ConversionPreset
        {
            Name = "   ",
            OutputFormat = "mp4",
            VideoCodec = "libx264"
        };

        // Act
        var isValid = preset.IsValid();

        // Assert
        isValid.Should().BeFalse();
    }

    [Fact]
    public void ConversionPreset_WithEmptyOutputFormat_ShouldBeInvalid()
    {
        // Arrange
        var preset = new ConversionPreset
        {
            Name = "Test",
            OutputFormat = "",
            VideoCodec = "libx264"
        };

        // Act
        var isValid = preset.IsValid();

        // Assert
        isValid.Should().BeFalse();
    }

    [Fact]
    public void ConversionPreset_AudioOnlyFormat_WithVideoCodec_ShouldBeInvalid()
    {
        // Arrange
        var preset = new ConversionPreset
        {
            Name = "Invalid Audio",
            OutputFormat = "mp3",
            VideoCodec = "libx264",
            AudioCodec = "libmp3lame"
        };

        // Act
        var isValid = preset.IsValid();

        // Assert
        isValid.Should().BeFalse();
    }

    [Fact]
    public void ConversionPreset_AudioOnlyFormat_WithoutVideoCodec_ShouldBeValid()
    {
        // Arrange
        var preset = new ConversionPreset
        {
            Name = "Valid Audio",
            OutputFormat = "mp3",
            VideoCodec = null,
            AudioCodec = "libmp3lame"
        };

        // Act
        var isValid = preset.IsValid();

        // Assert
        isValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(52)]
    [InlineData(100)]
    public void ConversionPreset_WithInvalidCRF_ShouldBeInvalid(int crf)
    {
        // Arrange
        var preset = new ConversionPreset
        {
            Name = "Test",
            OutputFormat = "mp4",
            VideoCodec = "libx264",
            CRF = crf
        };

        // Act
        var isValid = preset.IsValid();

        // Assert
        isValid.Should().BeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(23)]
    [InlineData(51)]
    public void ConversionPreset_WithValidCRF_ShouldBeValid(int crf)
    {
        // Arrange
        var preset = new ConversionPreset
        {
            Name = "Test",
            OutputFormat = "mp4",
            VideoCodec = "libx264",
            CRF = crf
        };

        // Act
        var isValid = preset.IsValid();

        // Assert
        isValid.Should().BeTrue();
    }

    [Fact]
    public void MP4_H264_Preset_ShouldHaveCorrectProperties()
    {
        // Arrange & Act
        var preset = ConversionPreset.MP4_H264;

        // Assert
        preset.Name.Should().Be("MP4 (H.264)");
        preset.OutputFormat.Should().Be("mp4");
        preset.VideoCodec.Should().Be("libx264");
        preset.AudioCodec.Should().Be("aac");
        preset.AudioBitrate.Should().Be("192k");
        preset.CRF.Should().Be(23);
        preset.AdditionalArgs.Should().NotBeNullOrEmpty();
        preset.IsValid().Should().BeTrue();
    }

    [Fact]
    public void MP4_H265_Preset_ShouldHaveCorrectProperties()
    {
        // Arrange & Act
        var preset = ConversionPreset.MP4_H265;

        // Assert
        preset.Name.Should().Be("MP4 (H.265)");
        preset.OutputFormat.Should().Be("mp4");
        preset.VideoCodec.Should().Be("libx265");
        preset.AudioCodec.Should().Be("aac");
        preset.AudioBitrate.Should().Be("192k");
        preset.CRF.Should().Be(28);
        preset.AdditionalArgs.Should().NotBeNullOrEmpty();
        preset.IsValid().Should().BeTrue();
    }

    [Fact]
    public void WebM_VP9_Preset_ShouldHaveCorrectProperties()
    {
        // Arrange & Act
        var preset = ConversionPreset.WebM_VP9;

        // Assert
        preset.Name.Should().Be("WebM (VP9)");
        preset.OutputFormat.Should().Be("webm");
        preset.VideoCodec.Should().Be("libvpx-vp9");
        preset.AudioCodec.Should().Be("libopus");
        preset.AudioBitrate.Should().Be("128k");
        preset.CRF.Should().Be(31);
        preset.AdditionalArgs.Should().NotBeNullOrEmpty();
        preset.IsValid().Should().BeTrue();
    }

    [Fact]
    public void AudioOnly_MP3_Preset_ShouldHaveCorrectProperties()
    {
        // Arrange & Act
        var preset = ConversionPreset.AudioOnly_MP3;

        // Assert
        preset.Name.Should().Be("Audio Only (MP3)");
        preset.OutputFormat.Should().Be("mp3");
        preset.VideoCodec.Should().BeNull();
        preset.AudioCodec.Should().Be("libmp3lame");
        preset.AudioBitrate.Should().Be("320k");
        preset.AdditionalArgs.Should().NotBeNullOrEmpty();
        preset.IsValid().Should().BeTrue();
    }

    [Fact]
    public void AudioOnly_AAC_Preset_ShouldHaveCorrectProperties()
    {
        // Arrange & Act
        var preset = ConversionPreset.AudioOnly_AAC;

        // Assert
        preset.Name.Should().Be("Audio Only (AAC)");
        preset.OutputFormat.Should().Be("m4a");
        preset.VideoCodec.Should().BeNull();
        preset.AudioCodec.Should().Be("aac");
        preset.AudioBitrate.Should().Be("256k");
        preset.AdditionalArgs.Should().NotBeNullOrEmpty();
        preset.IsValid().Should().BeTrue();
    }

    [Fact]
    public void MP4_720p_Preset_ShouldHaveCorrectProperties()
    {
        // Arrange & Act
        var preset = ConversionPreset.MP4_720p;

        // Assert
        preset.Name.Should().Be("MP4 720p");
        preset.OutputFormat.Should().Be("mp4");
        preset.VideoCodec.Should().Be("libx264");
        preset.AudioCodec.Should().Be("aac");
        preset.Resolution.Should().Be("1280x720");
        preset.CRF.Should().Be(23);
        preset.IsValid().Should().BeTrue();
    }

    [Fact]
    public void MP4_1080p_Preset_ShouldHaveCorrectProperties()
    {
        // Arrange & Act
        var preset = ConversionPreset.MP4_1080p;

        // Assert
        preset.Name.Should().Be("MP4 1080p");
        preset.OutputFormat.Should().Be("mp4");
        preset.VideoCodec.Should().Be("libx264");
        preset.AudioCodec.Should().Be("aac");
        preset.Resolution.Should().Be("1920x1080");
        preset.CRF.Should().Be(21);
        preset.IsValid().Should().BeTrue();
    }

    [Fact]
    public void GetBuiltInPresets_ShouldReturnAllPresets()
    {
        // Act
        var presets = ConversionPreset.GetBuiltInPresets();

        // Assert
        presets.Should().HaveCount(7);
        presets.Should().Contain(p => p.Name == "MP4 (H.264)");
        presets.Should().Contain(p => p.Name == "MP4 (H.265)");
        presets.Should().Contain(p => p.Name == "WebM (VP9)");
        presets.Should().Contain(p => p.Name == "Audio Only (MP3)");
        presets.Should().Contain(p => p.Name == "Audio Only (AAC)");
        presets.Should().Contain(p => p.Name == "MP4 720p");
        presets.Should().Contain(p => p.Name == "MP4 1080p");
    }

    [Fact]
    public void GetBuiltInPresets_AllPresets_ShouldBeValid()
    {
        // Act
        var presets = ConversionPreset.GetBuiltInPresets();

        // Assert
        presets.Should().AllSatisfy(preset => preset.IsValid().Should().BeTrue());
    }

    [Theory]
    [InlineData("mp3")]
    [InlineData("m4a")]
    [InlineData("aac")]
    [InlineData("opus")]
    [InlineData("flac")]
    [InlineData("wav")]
    [InlineData("ogg")]
    public void ConversionPreset_AudioOnlyFormats_ShouldRejectVideoCodec(string format)
    {
        // Arrange
        var preset = new ConversionPreset
        {
            Name = "Test",
            OutputFormat = format,
            VideoCodec = "libx264",
            AudioCodec = "aac"
        };

        // Act
        var isValid = preset.IsValid();

        // Assert
        isValid.Should().BeFalse();
    }

    [Fact]
    public void ConversionPreset_WithNullCRF_ShouldBeValid()
    {
        // Arrange
        var preset = new ConversionPreset
        {
            Name = "Test",
            OutputFormat = "mp4",
            VideoCodec = "libx264",
            CRF = null
        };

        // Act
        var isValid = preset.IsValid();

        // Assert
        isValid.Should().BeTrue();
    }

    [Fact]
    public void ConversionPreset_VideoFormat_WithOptionalParameters_ShouldBeValid()
    {
        // Arrange
        var preset = new ConversionPreset
        {
            Name = "Custom Preset",
            OutputFormat = "mp4",
            VideoCodec = "libx264",
            AudioCodec = "aac",
            VideoBitrate = "5M",
            AudioBitrate = "192k",
            Resolution = "1920x1080",
            CRF = 21,
            AdditionalArgs = "-preset fast"
        };

        // Act
        var isValid = preset.IsValid();

        // Assert
        isValid.Should().BeTrue();
    }
}
