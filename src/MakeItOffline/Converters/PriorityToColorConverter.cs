using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Converters;

/// <summary>
/// Converts DownloadPriority to color
/// </summary>
public class PriorityToColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is DownloadPriority priority)
        {
            return priority switch
            {
                DownloadPriority.High => new SolidColorBrush(Color.Parse("#F48771")), // Red
                DownloadPriority.Normal => new SolidColorBrush(Color.Parse("#B0B0B0")), // Gray
                DownloadPriority.Low => new SolidColorBrush(Color.Parse("#808080")), // Dark Gray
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
