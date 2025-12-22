using System;
using System.Globalization;
using Avalonia.Data.Converters;
using MakeItOffline.Avalonia.ViewModels;

namespace MakeItOffline.Avalonia.Converters;

/// <summary>
/// Converter that returns true if the current view mode matches the parameter.
/// Used to show/hide List vs Gallery views.
/// </summary>
public class ViewModeToVisibilityConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not ViewMode currentMode || parameter is not string targetModeStr)
            return false;

        if (!Enum.TryParse<ViewMode>(targetModeStr, out var targetMode))
            return false;

        return currentMode == targetMode;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// Converter that returns the appropriate icon path data for the view mode toggle button.
/// Shows Grid icon when in List mode (to switch to Gallery), and List icon when in Gallery mode.
/// </summary>
public class ViewModeToIconConverter : IValueConverter
{
    // Grid icon (4 squares) - shown in List mode to indicate "switch to gallery"
    private const string GridIcon = "M3 3h8v8H3V3zm10 0h8v8h-8V3zM3 13h8v8H3v-8zm10 0h8v8h-8v-8z";

    // List icon (horizontal lines) - shown in Gallery mode to indicate "switch to list"
    private const string ListIcon = "M3 18h18v-2H3v2zm0-5h18v-2H3v2zm0-7v2h18V6H3z";

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not ViewMode currentMode)
            return GridIcon;

        return currentMode == ViewMode.List ? GridIcon : ListIcon;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
