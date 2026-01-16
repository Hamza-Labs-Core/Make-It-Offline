using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace MakeItOffline.Avalonia.Views;

/// <summary>
/// View for clipboard URL detection notification popup
/// </summary>
public partial class ClipboardNotificationView : UserControl
{
    public ClipboardNotificationView()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
