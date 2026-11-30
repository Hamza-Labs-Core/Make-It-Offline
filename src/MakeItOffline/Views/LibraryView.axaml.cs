using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using MakeItOffline.Avalonia.Models.Data;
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
    private bool _isPlayerOpen;

    public LibraryView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => ShowFilters();

        // Subscribe to loaded event to hook up virtualization events
        this.AttachedToLogicalTree += OnAttachedToLogicalTree;
    }

    private async void PlayVideo(object? sender, RoutedEventArgs e)
    {
        if (_isPlayerOpen || sender is not Button { DataContext: Video video } ||
            TopLevel.GetTopLevel(this) is not Window owner || App.ServiceProvider is not { } services)
            return;

        _isPlayerOpen = true;
        try
        {
            // LibVLC's first load is slow; load it off the UI thread so the window stays responsive
            await VideoPlayerService.WarmUpAsync(services.GetService<ILoggerService>());
            using var scope = services.CreateScope();
            using var player = ActivatorUtilities.CreateInstance<VideoPlayerViewModel>(scope.ServiceProvider);
            var view = new VideoPlayerView { DataContext = player };
            var window = new Window
            {
                Title = video.Title,
                Width = 1000,
                Height = 700,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Content = view
            };

            var startup = Task.CompletedTask;
            var stop = Task.CompletedTask;
            window.Loaded += (_, _) => startup = player.LoadVideoAsync(video, autoplay: true);
            window.Closing += (_, _) =>
            {
                stop = player.StopAndSaveAsync();
                view.DetachPlayer();
            };

            await window.ShowDialog(owner);
            await startup;
            await stop;
        }
        finally
        {
            _isPlayerOpen = false;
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
