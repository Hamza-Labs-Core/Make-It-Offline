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

        var brushKey = status switch
        {
            TranslationStatus.Pending => "StatusQueuedBrush",
            TranslationStatus.InProgress => "StatusDownloadingBrush",
            TranslationStatus.Completed => "StatusCompleteBrush",
            TranslationStatus.Failed => "StatusFailedBrush",
            TranslationStatus.Cancelled => "StatusPausedBrush",
            _ => "TextTertiaryBrush"
        };
        return GetThemeBrush(brushKey);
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
