using System;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace MakeItOffline.Avalonia.Converters;

/// <summary>
/// Converts a boolean network status to a color brush.
/// Uses theme-aware colors: NetworkOnlineBrush and NetworkOfflineBrush
/// </summary>
public class BoolToNetworkColorConverter : IValueConverter
{
    private static readonly SolidColorBrush FallbackBrush = new(Colors.Gray);

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool isOnline)
        {
            var brushKey = isOnline ? "NetworkOnlineBrush" : "NetworkOfflineBrush";
            return GetThemeBrush(brushKey);
        }

        return GetThemeBrush("NetworkOfflineBrush");
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }

    private static SolidColorBrush GetThemeBrush(string key)
    {
        if (Application.Current?.Resources.TryGetResource(key,
            Application.Current.ActualThemeVariant, out var resource) == true
            && resource is SolidColorBrush brush)
        {
            return brush;
        }
        return FallbackBrush;
    }
}
