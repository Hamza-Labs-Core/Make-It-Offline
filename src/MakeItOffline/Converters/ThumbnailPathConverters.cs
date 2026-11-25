using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace MakeItOffline.Avalonia.Converters;

/// <summary>
/// Converter that returns true if the thumbnail URL is an HTTP/HTTPS URL
/// </summary>
public class IsHttpUrlConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string url || string.IsNullOrWhiteSpace(url))
            return false;

        return url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
               url.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// Converter that returns true if the thumbnail URL is a local file path
/// </summary>
public class IsLocalFileConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string path || string.IsNullOrWhiteSpace(path))
            return false;

        // Only what the text says: asking the disk would make the window wait, and network drives can take minutes
        return !path.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
               !path.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
