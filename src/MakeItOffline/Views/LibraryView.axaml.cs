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
    /// Handle scroll changes (pagination replaces infinite scroll)
    /// </summary>
    private void OnScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        // Pagination is now used instead of infinite scroll
        // This handler is kept for future scroll-related features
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

        // Reset all filter flags first
        viewModel.IsFavoritesFilter = false;
        viewModel.IsDownloadedFilter = false;
        viewModel.IsNotDownloadedFilter = false;
        viewModel.StatusFilter = null;

        if (tag == "Favorites")
        {
            viewModel.IsFavoritesFilter = true;
        }
        else if (tag == "Downloaded")
        {
            viewModel.IsDownloadedFilter = true;
        }
        else if (tag == "NotDownloaded")
        {
            viewModel.IsNotDownloadedFilter = true;
        }
        else if (tag == "All")
        {
            // All filters already reset above
        }
        else if (!string.IsNullOrEmpty(tag) && System.Enum.TryParse<DownloadStatus>(tag, out var status))
        {
            viewModel.StatusFilter = status;
        }

        _ = viewModel.ApplyFilterCommand.ExecuteAsync(null);
    }

    /// <summary>
    /// Handle page size selection changes
    /// </summary>
    private void PageSizeComboBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is not ComboBox comboBox || DataContext is not LibraryViewModel viewModel)
            return;

        if (comboBox.SelectedItem is not ComboBoxItem selectedItem)
            return;

        var tag = selectedItem.Tag?.ToString();
        if (!string.IsNullOrEmpty(tag) && int.TryParse(tag, out var pageSize))
        {
            viewModel.PageSize = pageSize;
        }
    }
}
