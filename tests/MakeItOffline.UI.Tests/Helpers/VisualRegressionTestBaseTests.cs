using Avalonia.Headless.XUnit;
using FluentAssertions;
using MakeItOffline.Avalonia.Views;
using MakeItOffline.Avalonia.ViewModels;

namespace MakeItOffline.UI.Tests.Helpers;

/// <summary>
/// Tests for the VisualRegressionTestBase helper class.
/// </summary>
public class VisualRegressionTestBaseTests : VisualRegressionTestBase
{
    [AvaloniaFact]
    public async Task CaptureWindowSnapshotAsync_ShouldReturnNonNullBitmap()
    {
        // Arrange
        var window = RunOnUIThread(() => new MainWindow());

        // Act
        var snapshot = await CaptureWindowSnapshotAsync(window);

        // Assert
        snapshot.Should().NotBeNull();
        snapshot!.PixelSize.Width.Should().BeGreaterThan(0);
        snapshot.PixelSize.Height.Should().BeGreaterThan(0);
    }

    [AvaloniaFact]
    public async Task CaptureWindowSnapshotAsync_WithSpecificSize_ShouldResizeWindow()
    {
        // Arrange
        var window = RunOnUIThread(() => new MainWindow());

        // Act
        var snapshot = await CaptureWindowSnapshotAsync(window, 800, 600);

        // Assert
        window.Width.Should().Be(800);
        window.Height.Should().Be(600);
        snapshot.Should().NotBeNull();
    }

    [AvaloniaFact]
    public async Task CreateWindowWithViewModelAsync_ShouldSetDataContext()
    {
        // Arrange & Act
        var window = await CreateWindowWithViewModelAsync<MainWindow, MainWindowViewModel>(
            () => new MainWindowViewModel());

        // Assert
        window.Should().NotBeNull();
        window.DataContext.Should().BeOfType<MainWindowViewModel>();
        window.IsVisible.Should().BeTrue();
    }

    [AvaloniaFact]
    public void StandardWindowSize_ShouldHaveCorrectDimensions()
    {
        // Assert
        StandardWindowSize.Width.Should().Be(1280);
        StandardWindowSize.Height.Should().Be(720);
    }

    [AvaloniaFact]
    public void CompactWindowSize_ShouldHaveCorrectDimensions()
    {
        // Assert
        CompactWindowSize.Width.Should().Be(800);
        CompactWindowSize.Height.Should().Be(600);
    }

    [AvaloniaFact]
    public void LargeWindowSize_ShouldHaveCorrectDimensions()
    {
        // Assert
        LargeWindowSize.Width.Should().Be(1920);
        LargeWindowSize.Height.Should().Be(1080);
    }
}
