using System;
using System.Globalization;
using Avalonia.Data.Converters;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Converters;

/// <summary>
/// Converts DownloadStatus to icon emoji
/// </summary>
public class DownloadStatusToIconConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is DownloadStatus status)
        {
            return status switch
            {
                DownloadStatus.Queued => "⏱️",
                DownloadStatus.Downloading => "⬇️",
                DownloadStatus.Complete => "✅",
                DownloadStatus.Failed => "❌",
                DownloadStatus.Paused => "⏸️",
                DownloadStatus.Cancelled => "⏹️",
                _ => "❓"
            };
        }

        return "❓";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
