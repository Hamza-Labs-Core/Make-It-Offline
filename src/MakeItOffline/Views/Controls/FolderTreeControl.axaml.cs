using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace MakeItOffline.Avalonia.Views.Controls;

/// <summary>
/// Reusable folder tree control for displaying and managing hierarchical folder structure.
/// Supports expand/collapse, context menu operations, and drag-drop (future).
/// </summary>
public partial class FolderTreeControl : UserControl
{
    public FolderTreeControl()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
