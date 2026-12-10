using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using MakeItOffline.Avalonia.Models.Data;
using WatchStateFilter = MakeItOffline.Avalonia.Models.WatchStateFilter;
using LibraryShow = MakeItOffline.Avalonia.Models.LibraryShow;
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
    private LibraryViewModel? _watched;

    public LibraryView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) =>
        {
            WatchShowChoice();
            ShowFilters();
            if (DataContext is LibraryViewModel viewModel)
            {
                // A saved search puts back Show; the list shows it
                viewModel.FiltersRestored -= OnFiltersRestored;
                viewModel.FiltersRestored += OnFiltersRestored;
                viewModel.PageLoaded -= OnPageLoaded;
                viewModel.PageLoaded += OnPageLoaded;
            }
        };
        SetupDragAndDrop();

        // Subscribe to loaded event to hook up virtualization events
        this.AttachedToLogicalTree += OnAttachedToLogicalTree;
    }

    private async void PlayVideo(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (sender is Button { DataContext: Video video } && TopLevel.GetTopLevel(this) is Window owner)
            {
                if (DataContext is LibraryViewModel library)
                {
                    var (queue, startIndex) = await library.BuildPlaybackQueueAsync(video);
                    await PlayerWindow.ShowQueueAsync(owner, queue, startIndex, shuffle: false);
                    await library.RefreshCurrentPageAsync();
                }
                else
                {
                    await PlayerWindow.ShowAsync(owner, video);
                }
            }
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Failed to play video");
        }
    }

    private async void PlayFeaturedVideo(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (DataContext is LibraryViewModel { FeaturedVideo: { } video } library && TopLevel.GetTopLevel(this) is Window owner)
            {
                var (queue, startIndex) = await library.BuildPlaybackQueueAsync(video);
                await PlayerWindow.ShowQueueAsync(owner, queue, startIndex, shuffle: false);
                await library.RefreshCurrentPageAsync();
            }
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Failed to play featured video");
        }
    }

    private async void PlayInspectorVideo(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (DataContext is LibraryViewModel { InspectorVideo: { } video } library && TopLevel.GetTopLevel(this) is Window owner)
            {
                var (queue, startIndex) = await library.BuildPlaybackQueueAsync(video);
                await PlayerWindow.ShowQueueAsync(owner, queue, startIndex, shuffle: false);
                await library.RefreshCurrentPageAsync();
            }
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Failed to play inspected video");
        }
    }

    private async void PlayAllVideos(object? sender, RoutedEventArgs e)
    {
        await PlayCurrentViewQueueAsync(shuffle: false);
    }

    private async void ExportSelectedVideos(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (DataContext is not LibraryViewModel library || library.SelectedCount == 0 || TopLevel.GetTopLevel(this) is not TopLevel topLevel)
                return;

            var path = await FilePickers.PickSaveFileAsync(topLevel, new FilePickerSaveOptions
            {
                Title = "Export selected videos metadata",
                SuggestedFileName = "selected-videos.json",
                DefaultExtension = "json",
                FileTypeChoices =
                [
                    new FilePickerFileType("JSON files") { Patterns = ["*.json"] }
                ]
            });
            if (!string.IsNullOrWhiteSpace(path))
            {
                await library.ExportSelectedCommand.ExecuteAsync(path);
            }
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Failed to export selected videos");
        }
    }

    private async void ShuffleAllVideos(object? sender, RoutedEventArgs e)
    {
        await PlayCurrentViewQueueAsync(shuffle: true);
    }

    private async Task PlayCurrentViewQueueAsync(bool shuffle)
    {
        try
        {
            if (DataContext is LibraryViewModel library && TopLevel.GetTopLevel(this) is Window owner)
            {
                var (queue, _) = await library.BuildPlaybackQueueAsync();
                if (queue.Count == 0)
                    return;

                await PlayerWindow.ShowQueueAsync(owner, queue, startIndex: 0, shuffle: shuffle);
                await library.RefreshCurrentPageAsync();
            }
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Failed to start continuous playback (Shuffle={Shuffle})", shuffle);
        }
    }

    private void GalleryCard_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is Control { DataContext: Video video } && DataContext is LibraryViewModel library)
        {
            library.SelectedVideo = video;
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
    /// A system view in the sidebar changes "Show" too: keep the combo in step.
    /// </summary>
    private void WatchShowChoice()
    {
        if (_watched != null)
            _watched.PropertyChanged -= OnViewModelPropertyChanged;

        _watched = DataContext as LibraryViewModel;
        if (_watched != null)
            _watched.PropertyChanged += OnViewModelPropertyChanged;
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(LibraryViewModel.Show))
            ShowFilters();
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
            { Show: not LibraryShow.All } => viewModel.Show.ToString(),
            { WatchFilter: not WatchStateFilter.Any } => viewModel.WatchFilter.ToString(),
            { IsFavoritesFilter: true } => "Favorites",
            { IsArchivedFilter: true } => "Archived",
            { IsDownloadedFilter: true } => "Downloaded",
            { IsNotDownloadedFilter: true } => "NotDownloaded",
            { IsLivestreamsFilter: true } => "Livestreams",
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

    private void OnPageLoaded(object? sender, EventArgs e)
    {
        if (!ReferenceEquals(sender, DataContext))
            return;

        Dispatcher.UIThread.Post(() =>
        {
            if (_scrollViewer != null)
                _scrollViewer.Offset = Vector.Zero;
            if (_galleryScrollViewer != null)
                _galleryScrollViewer.Offset = Vector.Zero;
        }, DispatcherPriority.Loaded);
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

        // One choice for the combo and the sidebar's system views
        if (System.Enum.TryParse<LibraryShow>(selectedItem.Tag as string, out var show))
            viewModel.ChooseShow(show);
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
