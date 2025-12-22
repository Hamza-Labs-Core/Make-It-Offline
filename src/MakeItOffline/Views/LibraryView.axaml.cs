using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.ViewModels;

namespace MakeItOffline.Avalonia.Views;

public partial class LibraryView : UserControl
{
    private ListBox? _listBox;
    private ScrollViewer? _scrollViewer;
    private ScrollViewer? _galleryScrollViewer;

    public LibraryView()
    {
        InitializeComponent();
        DataContext = new LibraryViewModel();

        // Subscribe to loaded event to hook up virtualization events
        this.AttachedToLogicalTree += OnAttachedToLogicalTree;
    }

    private void OnAttachedToLogicalTree(object? sender, LogicalTreeAttachmentEventArgs e)
    {
        // Find the ListBox and ScrollViewer in the visual tree
        _listBox = this.FindControl<ListBox>("VideoListBox");
        _scrollViewer = this.FindControl<ScrollViewer>("VideoScrollViewer");
        _galleryScrollViewer = this.FindControl<ScrollViewer>("GalleryScrollViewer");

        if (_listBox != null)
        {
            // Hook up container events for optimized recycling
            _listBox.ContainerPrepared += OnContainerPrepared;
            _listBox.ContainerClearing += OnContainerClearing;
        }

        if (_scrollViewer != null)
        {
            // Monitor scroll position for infinite scroll (List view)
            _scrollViewer.ScrollChanged += OnScrollChanged;
        }

        if (_galleryScrollViewer != null)
        {
            // Monitor scroll position for infinite scroll (Gallery view)
            _galleryScrollViewer.ScrollChanged += OnScrollChanged;
        }
    }

    /// <summary>
    /// Called when a container is being prepared for display (recycled or new)
    /// </summary>
    private void OnContainerPrepared(object? sender, ContainerPreparedEventArgs e)
    {
        // Container is being prepared - could be used for lazy loading thumbnails
        // For now, this is just a hook for future enhancements
    }

    /// <summary>
    /// Called when a container is being cleared (scrolled out of view)
    /// </summary>
    private void OnContainerClearing(object? sender, ContainerClearingEventArgs e)
    {
        // Container is being cleared - could be used to unload thumbnails
        // For now, this is just a hook for future enhancements
    }

    /// <summary>
    /// Infinite scroll: Load more when user scrolls near bottom
    /// </summary>
    private void OnScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        if (_scrollViewer == null || DataContext is not LibraryViewModel viewModel)
            return;

        // Calculate how close to bottom we are
        var scrollableHeight = _scrollViewer.Extent.Height - _scrollViewer.Viewport.Height;
        if (scrollableHeight <= 0)
            return;

        var scrollPercentage = _scrollViewer.Offset.Y / scrollableHeight;

        // Trigger load more when scrolled 80% down
        if (scrollPercentage > 0.8 && viewModel.HasMore && !viewModel.IsLoadingMore)
        {
            _ = viewModel.LoadMoreCommand.ExecuteAsync(null);
        }
    }

    /// <summary>
    /// Handle status filter selection changes
    /// </summary>
    private void StatusFilterComboBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is not ComboBox comboBox || DataContext is not LibraryViewModel viewModel)
            return;

        if (comboBox.SelectedItem is not ComboBoxItem selectedItem)
            return;

        var tag = selectedItem.Tag as string;

        if (tag == "Favorites")
        {
            viewModel.IsFavoritesFilter = true;
            viewModel.StatusFilter = null;
        }
        else if (tag == "All")
        {
            viewModel.IsFavoritesFilter = false;
            viewModel.StatusFilter = null;
        }
        else if (!string.IsNullOrEmpty(tag) && System.Enum.TryParse<DownloadStatus>(tag, out var status))
        {
            viewModel.IsFavoritesFilter = false;
            viewModel.StatusFilter = status;
        }

        _ = viewModel.ApplyFilterCommand.ExecuteAsync(null);
    }
}
