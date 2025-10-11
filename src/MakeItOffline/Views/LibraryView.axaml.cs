using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.LogicalTree;
using MakeItOffline.Avalonia.ViewModels;

namespace MakeItOffline.Avalonia.Views;

public partial class LibraryView : UserControl
{
    private ListBox? _listBox;
    
    public LibraryView()
    {
        InitializeComponent();
        DataContext = new LibraryViewModel();
        
        // Subscribe to loaded event to hook up virtualization events
        this.AttachedToLogicalTree += OnAttachedToLogicalTree;
    }
    
    private void OnAttachedToLogicalTree(object? sender, LogicalTreeAttachmentEventArgs e)
    {
        // Find the ListBox in the visual tree
        _listBox = this.FindControl<ListBox>("VideoListBox");
        
        if (_listBox != null)
        {
            // Hook up container events for optimized recycling
            _listBox.ContainerPrepared += OnContainerPrepared;
            _listBox.ContainerClearing += OnContainerClearing;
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
}
