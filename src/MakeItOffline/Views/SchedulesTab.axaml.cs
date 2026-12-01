using Avalonia;
using Avalonia.Controls;
using MakeItOffline.Avalonia.ViewModels;

namespace MakeItOffline.Avalonia.Views;

/// <summary>The Schedules tab of Subscriptions. Its schedules are loaded the first time it is shown.</summary>
public partial class SchedulesTab : UserControl
{
    public SchedulesTab()
    {
        InitializeComponent();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Load();
    }

    protected override void OnDataContextChanged(System.EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (VisualRoot != null)
            Load();
    }

    private void Load()
    {
        if (DataContext is ScheduledDownloadViewModel schedules)
            _ = schedules.EnsureLoadedAsync();
    }
}
