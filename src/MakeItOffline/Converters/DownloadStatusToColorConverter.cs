using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Converters;

/// <summary>
/// Converts DownloadStatus to color
/// </summary>
public class DownloadStatusToColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is DownloadStatus status)
        {
            return status switch
            {
                DownloadStatus.Queued => new SolidColorBrush(Color.Parse("#B0B0B0")), // Gray
                DownloadStatus.Downloading => new SolidColorBrush(Color.Parse("#007ACC")), // Blue
                DownloadStatus.Complete => new SolidColorBrush(Color.Parse("#4EC9B0")), // Green
                DownloadStatus.Failed => new SolidColorBrush(Color.Parse("#F48771")), // Red
                DownloadStatus.Paused => new SolidColorBrush(Color.Parse("#CE9178")), // Orange
                DownloadStatus.Cancelled => new SolidColorBrush(Color.Parse("#808080")), // Dark Gray
                _ => new SolidColorBrush(Colors.White)
            };
        }

        return new SolidColorBrush(Colors.White);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
