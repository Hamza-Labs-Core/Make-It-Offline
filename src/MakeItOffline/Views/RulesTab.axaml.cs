using Avalonia;
using Avalonia.Controls;
using MakeItOffline.Avalonia.ViewModels;

namespace MakeItOffline.Avalonia.Views;

/// <summary>The Rules tab of Subscriptions. Its rules are loaded the first time it is shown.</summary>
public partial class RulesTab : UserControl
{
    public RulesTab()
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
        if (DataContext is DownloadRulesViewModel rules)
            _ = rules.EnsureLoadedAsync();
    }
}
