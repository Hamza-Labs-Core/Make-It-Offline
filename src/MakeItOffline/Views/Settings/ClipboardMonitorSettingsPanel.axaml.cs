using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace MakeItOffline.Avalonia.Views.Settings;

/// <summary>
/// Settings panel for clipboard monitoring configuration
/// </summary>
public partial class ClipboardMonitorSettingsPanel : UserControl
{
    public ClipboardMonitorSettingsPanel()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
