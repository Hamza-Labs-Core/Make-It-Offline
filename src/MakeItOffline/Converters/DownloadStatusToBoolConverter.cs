using System;
using System.Globalization;
using Avalonia.Data.Converters;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Converters;

/// <summary>
/// Converts DownloadStatus to boolean for conditional visibility
/// </summary>
public class DownloadStatusToBoolConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is DownloadStatus status && parameter is string targetStatus)
        {
            return status.ToString() == targetStatus;
        }

        return false;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
