using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using FluentAssertions;
using MakeItOffline.Avalonia.ViewModels;
using MakeItOffline.Avalonia.Views;
using MakeItOffline.UI.Tests.Helpers;

namespace MakeItOffline.UI.Tests.Views;

/// <summary>
/// UI tests for SettingsWindow using Avalonia Headless testing.
/// </summary>
public class SettingsWindowTests : AvaloniaTestBase
{
    [AvaloniaFact]
    public void SettingsWindow_ShouldInitializeSuccessfully()
    {
        // Arrange & Act
        var window = RunOnUIThread(() => new SettingsWindow());

        // Assert
        window.Should().NotBeNull();
    }

    [AvaloniaFact]
    public void SettingsWindow_ShouldHaveCorrectDefaultSize()
    {
        // Arrange & Act
        var window = RunOnUIThread(() => new SettingsWindow());

        // Assert
        window.Width.Should().Be(800);
        window.Height.Should().Be(600);
    }

    [AvaloniaFact]
    public void SettingsWindow_ShouldHaveCorrectTitle()
    {
        // Arrange & Act
        var window = RunOnUIThread(() => new SettingsWindow());

        // Assert
        window.Title.Should().Be("Settings - Make-It-Offline");
    }

    [AvaloniaFact]
    public void SettingsWindow_WithViewModel_ShouldBindCorrectly()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        var window = RunOnUIThread(() =>
        {
            var w = new SettingsWindow
            {
                DataContext = viewModel
            };
            return w;
        });

        WaitForIdle();

        // Assert
        window.DataContext.Should().NotBeNull();
        window.DataContext.Should().Be(viewModel);
    }

    [AvaloniaFact]
    public void SettingsWindow_RenderTest_ShouldNotThrow()
    {
        // Arrange & Act
        var exception = Record.Exception(() =>
        {
            var window = RunOnUIThread(() =>
            {
                var w = new SettingsWindow
                {
                    DataContext = new MainWindowViewModel()
                };
                // Simulate showing the window
                w.Show();
                return w;
            });

            WaitForIdle();

            RunOnUIThread(() => window.Close());
        });

        // Assert
        exception.Should().BeNull("settings window should render without throwing exceptions");
    }
}
