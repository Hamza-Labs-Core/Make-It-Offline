using System;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Converters;

/// <summary>
/// Converts DownloadPriority to theme-aware color brush
/// </summary>
public class PriorityToColorConverter : IValueConverter
{
    private static readonly SolidColorBrush FallbackBrush = new(Colors.Gray);

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is DownloadPriority priority)
        {
            var brushKey = priority switch
            {
                DownloadPriority.High => "PriorityHighBrush",
                DownloadPriority.Normal => "PriorityNormalBrush",
                DownloadPriority.Low => "PriorityLowBrush",
                _ => "TextPrimaryBrush"
            };
            return GetThemeBrush(brushKey);
        }

        return GetThemeBrush("TextPrimaryBrush");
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
