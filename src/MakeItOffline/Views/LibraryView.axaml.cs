using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using MakeItOffline.Avalonia.Models.Data;
using WatchStateFilter = MakeItOffline.Avalonia.Models.WatchStateFilter;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace MakeItOffline.Avalonia.Views;

public partial class LibraryView : UserControl
{
    private ListBox? _listBox;
    private ScrollViewer? _scrollViewer;
    private ScrollViewer? _galleryScrollViewer;
    private bool _isShowingFilters;

    public LibraryView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) =>
        {
            ShowFilters();
            if (DataContext is LibraryViewModel viewModel)
            {
                // A saved search puts back Show; the list shows it
                viewModel.FiltersRestored -= OnFiltersRestored;
                viewModel.FiltersRestored += OnFiltersRestored;
            }
        };

        // Subscribe to loaded event to hook up virtualization events
        this.AttachedToLogicalTree += OnAttachedToLogicalTree;
    }

    private async void PlayVideo(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: Video video } && TopLevel.GetTopLevel(this) is Window owner)
        {
            await PlayerWindow.ShowAsync(owner, video);

            // The player remembers how far the video was watched
            if (DataContext is LibraryViewModel library)
                await library.RefreshCurrentPageAsync();
        }
    }

    private void OpenInDefaultPlayer(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { CommandParameter: Video video } && DataContext is LibraryViewModel library)
            library.OpenVideoFileCommand.Execute(video);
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

    private void SidebarHandle_DragDelta(object? sender, VectorEventArgs e)
    {
        SidebarPanel.Width = Math.Clamp(SidebarPanel.Bounds.Width + e.Vector.X, SidebarPanel.MinWidth, SidebarPanel.MaxWidth);
    }

    /// <summary>
    /// The page is rebuilt on every visit, but the filters of the view model stay.
    /// </summary>
    private void ShowFilters()
    {
        if (DataContext is not LibraryViewModel viewModel)
            return;

        var filter = viewModel switch
        {
            { WatchFilter: not WatchStateFilter.Any } => viewModel.WatchFilter.ToString(),
            { IsFavoritesFilter: true } => "Favorites",
            { IsDownloadedFilter: true } => "Downloaded",
            { IsNotDownloadedFilter: true } => "NotDownloaded",
            { StatusFilter: { } status } => status.ToString(),
            _ => "All"
        };

        _isShowingFilters = true;
        SelectByTag(StatusFilterComboBox, filter);
        SelectByTag(PageSizeComboBox, viewModel.PageSize.ToString());
        _isShowingFilters = false;
    }

    private void OnFiltersRestored(object? sender, EventArgs e)
    {
        if (ReferenceEquals(sender, DataContext))
            ShowFilters();
    }

    private static void SelectByTag(ComboBox comboBox, string tag)
    {
        comboBox.SelectedItem = comboBox.Items.OfType<ComboBoxItem>().FirstOrDefault(i => Equals(i.Tag, tag));
    }

    /// <summary>
    /// Handle status filter selection changes
    /// </summary>
    private void StatusFilterComboBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_isShowingFilters || sender is not ComboBox comboBox || DataContext is not LibraryViewModel viewModel)
            return;

        if (comboBox.SelectedItem is not ComboBoxItem selectedItem)
            return;

        var tag = selectedItem.Tag as string;

        // Reset all filter flags first
        viewModel.IsFavoritesFilter = false;
        viewModel.IsDownloadedFilter = false;
        viewModel.IsNotDownloadedFilter = false;
        viewModel.StatusFilter = null;
        viewModel.WatchFilter = WatchStateFilter.Any;

        if (System.Enum.TryParse<WatchStateFilter>(tag, out var watchState) && watchState != WatchStateFilter.Any)
        {
            viewModel.WatchFilter = watchState;
        }
        else if (tag == "Favorites")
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
        if (_isShowingFilters || sender is not ComboBox comboBox || DataContext is not LibraryViewModel viewModel)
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
