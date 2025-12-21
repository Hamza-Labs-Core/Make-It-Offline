using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using FluentAssertions;
using MakeItOffline.Avalonia.ViewModels;
using MakeItOffline.Avalonia.Views;
using MakeItOffline.UI.Tests.Helpers;

namespace MakeItOffline.UI.Tests.Views;

/// <summary>
/// UI tests for LibraryView using Avalonia Headless testing.
/// Tests rendering, layout, and UI element interactions.
/// </summary>
public class LibraryViewTests : AvaloniaTestBase
{
    [AvaloniaFact]
    public void LibraryView_ShouldInitializeSuccessfully()
    {
        // Arrange & Act
        var view = RunOnUIThread(() => new LibraryView());

        // Assert
        view.Should().NotBeNull();
    }

    [AvaloniaFact]
    public void LibraryView_WithViewModel_ShouldBindCorrectly()
    {
        // Arrange
        var viewModel = new LibraryViewModel();
        var view = RunOnUIThread(() =>
        {
            var v = new LibraryView
            {
                DataContext = viewModel
            };
            return v;
        });

        WaitForIdle();

        // Assert
        view.DataContext.Should().Be(viewModel);
    }

    [AvaloniaFact]
    public void LibraryView_ShouldContainSearchBox()
    {
        // Arrange
        var viewModel = new LibraryViewModel();
        var view = RunOnUIThread(() =>
        {
            var v = new LibraryView
            {
                DataContext = viewModel
            };
            return v;
        });

        WaitForIdle();

        // Act
        var searchBox = view.FindControl<TextBox>("SearchBox");

        // Assert
        searchBox.Should().NotBeNull("SearchBox should be defined in XAML");
    }

    [AvaloniaFact]
    public void LibraryView_ShouldContainVideoListBox()
    {
        // Arrange
        var viewModel = new LibraryViewModel();
        var view = RunOnUIThread(() =>
        {
            var v = new LibraryView
            {
                DataContext = viewModel
            };
            return v;
        });

        WaitForIdle();

        // Act
        var listBox = view.FindControl<ListBox>("VideoListBox");

        // Assert
        listBox.Should().NotBeNull("VideoListBox should be defined in XAML");
    }

    [AvaloniaFact]
    public void LibraryView_RenderTest_ShouldNotThrow()
    {
        // Arrange & Act
        var exception = Record.Exception(() =>
        {
            var window = RunOnUIThread(() =>
            {
                // Host the UserControl in a Window for rendering test
                var w = new Window
                {
                    Content = new LibraryView
                    {
                        DataContext = new LibraryViewModel()
                    }
                };
                w.Show();
                return w;
            });

            WaitForIdle();

            RunOnUIThread(() => window.Close());
        });

        // Assert
        exception.Should().BeNull("LibraryView should render without throwing exceptions");
    }
}
