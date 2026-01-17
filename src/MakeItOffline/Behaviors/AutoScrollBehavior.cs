using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace MakeItOffline.Avalonia.Behaviors;

/// <summary>
/// Attached property to enable auto-scroll on ScrollViewer when content changes
/// </summary>
public static class AutoScrollBehavior
{
    public static readonly AttachedProperty<bool> AutoScrollProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, bool>(
            "AutoScroll",
            typeof(AutoScrollBehavior),
            defaultValue: false);

    static AutoScrollBehavior()
    {
        AutoScrollProperty.Changed.AddClassHandler<ScrollViewer>(OnAutoScrollChanged);
    }

    public static bool GetAutoScroll(ScrollViewer element) => element.GetValue(AutoScrollProperty);
    public static void SetAutoScroll(ScrollViewer element, bool value) => element.SetValue(AutoScrollProperty, value);

    private static void OnAutoScrollChanged(ScrollViewer scrollViewer, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            scrollViewer.PropertyChanged += ScrollViewer_PropertyChanged;
            scrollViewer.Unloaded += (_, _) => scrollViewer.PropertyChanged -= ScrollViewer_PropertyChanged;
        }
    }

    private static void ScrollViewer_PropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (sender is ScrollViewer sv && e.Property.Name == "Extent")
        {
            // Scroll to bottom when content extent changes
            Dispatcher.UIThread.Post(() =>
            {
                sv.ScrollToEnd();
            }, DispatcherPriority.Background);
        }
    }
}
