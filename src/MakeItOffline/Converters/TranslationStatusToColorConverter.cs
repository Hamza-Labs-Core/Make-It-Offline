using System;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using MakeItOffline.Avalonia.ViewModels;

namespace MakeItOffline.Avalonia.Converters;

/// <summary>
/// Converts TranslationStatus to a theme-aware color for UI display
/// </summary>
public class TranslationStatusToColorConverter : IValueConverter
{
    private static readonly SolidColorBrush FallbackBrush = new(Colors.Gray);

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not TranslationStatus status)
            return FallbackBrush;

        var (brushKey, defaultHex) = status switch
        {
            TranslationStatus.Pending => ("StatusQueuedBrush", "#757575"),
            TranslationStatus.InProgress => ("StatusDownloadingBrush", "#2196F3"),
            TranslationStatus.Completed => ("StatusCompleteBrush", "#4CAF50"),
            TranslationStatus.Failed => ("StatusFailedBrush", "#F44336"),
            TranslationStatus.Cancelled => ("StatusPausedBrush", "#FF9800"),
            _ => ("TextTertiaryBrush", "#808080")
        };
        return GetThemeBrush(brushKey, defaultHex);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }

    private static SolidColorBrush GetThemeBrush(string key, string defaultHex)
    {
        if (Application.Current?.Resources.TryGetResource(key,
            Application.Current.ActualThemeVariant, out var resource) == true
            && resource is SolidColorBrush brush)
        {
            return brush;
        }
        return new SolidColorBrush(Color.Parse(defaultHex));
    }
}
