using System;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Converters;

/// <summary>
/// Converts DownloadStatus to theme-aware color brush
/// </summary>
public class DownloadStatusToColorConverter : IValueConverter
{
    private static readonly SolidColorBrush FallbackBrush = new(Colors.Gray);

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is DownloadStatus status)
        {
            var brushKey = status switch
            {
                DownloadStatus.Queued => "StatusQueuedBrush",
                DownloadStatus.Downloading => "StatusDownloadingBrush",
                DownloadStatus.Complete => "StatusCompleteBrush",
                DownloadStatus.Failed => "StatusFailedBrush",
                DownloadStatus.Paused => "StatusPausedBrush",
                DownloadStatus.Cancelled => "StatusQueuedBrush", // Use queued color for cancelled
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
