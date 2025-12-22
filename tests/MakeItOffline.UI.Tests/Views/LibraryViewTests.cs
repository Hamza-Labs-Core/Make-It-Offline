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

    [AvaloniaFact]
    public void LibraryViewModel_DefaultViewMode_ShouldBeList()
    {
        // Arrange & Act
        var viewModel = new LibraryViewModel();

        // Assert
        viewModel.CurrentViewMode.Should().Be(ViewMode.List, "default view mode should be List");
    }

    [AvaloniaFact]
    public void LibraryViewModel_ToggleViewMode_ShouldSwitchFromListToGallery()
    {
        // Arrange
        var viewModel = new LibraryViewModel();
        viewModel.CurrentViewMode.Should().Be(ViewMode.List);

        // Act
        viewModel.ToggleViewModeCommand.Execute(null);

        // Assert
        viewModel.CurrentViewMode.Should().Be(ViewMode.Gallery, "should switch to Gallery view");
    }

    [AvaloniaFact]
    public void LibraryViewModel_ToggleViewMode_ShouldSwitchFromGalleryToList()
    {
        // Arrange
        var viewModel = new LibraryViewModel();
        viewModel.ToggleViewModeCommand.Execute(null); // Switch to Gallery
        viewModel.CurrentViewMode.Should().Be(ViewMode.Gallery);

        // Act
        viewModel.ToggleViewModeCommand.Execute(null); // Switch back to List

        // Assert
        viewModel.CurrentViewMode.Should().Be(ViewMode.List, "should switch back to List view");
    }

    [AvaloniaFact]
    public void LibraryViewModel_ToggleViewModeMultipleTimes_ShouldAlternateBetweenViews()
    {
        // Arrange
        var viewModel = new LibraryViewModel();

        // Act & Assert - Toggle multiple times
        viewModel.CurrentViewMode.Should().Be(ViewMode.List);

        viewModel.ToggleViewModeCommand.Execute(null);
        viewModel.CurrentViewMode.Should().Be(ViewMode.Gallery);

        viewModel.ToggleViewModeCommand.Execute(null);
        viewModel.CurrentViewMode.Should().Be(ViewMode.List);

        viewModel.ToggleViewModeCommand.Execute(null);
        viewModel.CurrentViewMode.Should().Be(ViewMode.Gallery);
    }

    [AvaloniaFact]
    public void LibraryView_ShouldContainGalleryScrollViewer()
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
        var galleryScrollViewer = view.FindControl<ScrollViewer>("GalleryScrollViewer");

        // Assert
        galleryScrollViewer.Should().NotBeNull("GalleryScrollViewer should be defined in XAML");
    }

    [AvaloniaFact]
    public void LibraryView_WhenViewModeIsGallery_GalleryScrollViewerShouldBeVisible()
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

        // Act - Switch to Gallery mode
        RunOnUIThread(() => viewModel.ToggleViewModeCommand.Execute(null));
        WaitForIdle();

        var galleryScrollViewer = view.FindControl<ScrollViewer>("GalleryScrollViewer");

        // Assert
        galleryScrollViewer.Should().NotBeNull();
        galleryScrollViewer!.IsVisible.Should().BeTrue("GalleryScrollViewer should be visible in Gallery mode");
    }
}
