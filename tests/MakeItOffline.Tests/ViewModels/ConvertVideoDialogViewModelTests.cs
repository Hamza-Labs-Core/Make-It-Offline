using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.ViewModels;
using Moq;
using Xunit;

namespace MakeItOffline.Tests.ViewModels;

public sealed class ConvertVideoDialogViewModelTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), $"mio-convert-vm-{Guid.NewGuid():N}");

    public ConvertVideoDialogViewModelTests() => Directory.CreateDirectory(_tempDir);

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, recursive: true);
        }
        catch
        {
        }
    }

    [Fact]
    public void Open_PopulatesVideoPresetsAndCollisionSafeOutputPath()
    {
        var input = Path.Combine(_tempDir, "lecture.webm");
        File.WriteAllText(input, "dummy");
        var existingOut = Path.Combine(_tempDir, "lecture_mp4.mp4");
        File.WriteAllText(existingOut, "already here");

        var mockService = new Mock<IConversionService>();
        var vm = new ConvertVideoDialogViewModel(mockService.Object);
        var video = new Video { Id = 1, Title = "Lecture 1", Url = "https://example.com/1", FilePath = input };

        vm.Open(video);

        vm.IsOpen.Should().BeTrue();
        vm.Presets.Should().HaveCountGreaterThanOrEqualTo(7);
        vm.SelectedPreset.OutputFormat.Should().Be("mp4");
        vm.TargetVideoTitle.Should().Be("Lecture 1");
        vm.BuildOutputPath().Should().Be(Path.Combine(_tempDir, "lecture_mp4 (2).mp4"));
    }

    [Fact]
    public async Task StartConversionCommand_RunsConversionServiceAndReportsProgressAndResult()
    {
        var input = Path.Combine(_tempDir, "clip.webm");
        File.WriteAllText(input, "dummy");
        ConversionPreset? capturedPreset = null;
        string? capturedOutput = null;

        var mockService = new Mock<IConversionService>();
        mockService
            .Setup(s => s.ConvertVideoAsync(
                input,
                It.IsAny<string>(),
                It.IsAny<ConversionPreset>(),
                It.IsAny<IProgress<double>?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((string _, string outPath, ConversionPreset preset, IProgress<double>? progress, CancellationToken _) =>
            {
                capturedPreset = preset;
                capturedOutput = outPath;
                progress?.Report(50);
                progress?.Report(100);
                File.WriteAllText(outPath, "converted");
                return outPath;
            });

        var vm = new ConvertVideoDialogViewModel(mockService.Object);
        vm.Open(new Video { Id = 2, Title = "Clip", Url = "https://example.com/2", FilePath = input });
        vm.SelectedPreset = ConversionPreset.AudioOnly_MP3;
        vm.AdditionalArgs = "-q:a 2";

        await vm.StartConversionCommand.ExecuteAsync(null);

        capturedPreset.Should().NotBeNull();
        capturedPreset!.OutputFormat.Should().Be("mp3");
        capturedPreset.AdditionalArgs.Should().Be("-q:a 2");
        capturedOutput.Should().EndWith("clip_mp3.mp3");
        vm.IsError.Should().BeFalse();
        vm.HasOutputFile.Should().BeTrue();
        vm.OutputFilePath.Should().Be(capturedOutput);
        vm.StatusText.Should().Contain("Converted");
    }

    [Fact]
    public async Task StartConversionCommand_OnFailure_SetsErrorStateAndMessage()
    {
        var input = Path.Combine(_tempDir, "bad.mkv");
        File.WriteAllText(input, "dummy");

        var mockService = new Mock<IConversionService>();
        mockService
            .Setup(s => s.ConvertVideoAsync(
                input,
                It.IsAny<string>(),
                It.IsAny<ConversionPreset>(),
                It.IsAny<IProgress<double>?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("FFmpeg not found"));

        var vm = new ConvertVideoDialogViewModel(mockService.Object);
        vm.Open(new Video { Id = 3, Title = "Bad", Url = "https://example.com/3", FilePath = input });

        await vm.StartConversionCommand.ExecuteAsync(null);

        vm.IsError.Should().BeTrue();
        vm.HasOutputFile.Should().BeFalse();
        vm.StatusText.Should().Contain("FFmpeg not found");
    }
}
