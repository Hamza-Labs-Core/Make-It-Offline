using System;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Converters;

/// <summary>
/// Converts DownloadStatus to theme-aware color brush for status badge
/// </summary>
public class StatusColorConverter : IValueConverter
{
    private static readonly SolidColorBrush FallbackBrush = new(Colors.Gray);

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not DownloadStatus status)
            return FallbackBrush;

        var brushKey = status switch
        {
            DownloadStatus.Complete => "StatusCompleteBrush",
            DownloadStatus.Downloading => "StatusDownloadingBrush",
            DownloadStatus.Failed => "StatusFailedBrush",
            DownloadStatus.Queued => "StatusQueuedBrush",
            DownloadStatus.Cancelled => "StatusQueuedBrush",
            DownloadStatus.Paused => "StatusPausedBrush",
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
