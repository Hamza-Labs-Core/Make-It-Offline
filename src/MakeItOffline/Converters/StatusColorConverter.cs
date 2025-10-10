using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Converters;

/// <summary>
/// Converts DownloadStatus to color brush for status badge
/// </summary>
public class StatusColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not DownloadStatus status)
            return new SolidColorBrush(Colors.Gray);

        return status switch
        {
            DownloadStatus.Complete => new SolidColorBrush(Color.Parse("#28A745")), // Green
            DownloadStatus.Downloading => new SolidColorBrush(Color.Parse("#007BFF")), // Blue
            DownloadStatus.Failed => new SolidColorBrush(Color.Parse("#DC3545")), // Red
            DownloadStatus.Queued => new SolidColorBrush(Color.Parse("#FFC107")), // Yellow
            DownloadStatus.Cancelled => new SolidColorBrush(Color.Parse("#6C757D")), // Gray
            DownloadStatus.Paused => new SolidColorBrush(Color.Parse("#17A2B8")), // Cyan
            _ => new SolidColorBrush(Colors.Gray)
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
