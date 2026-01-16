using System;
using System.Globalization;
using System.IO;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;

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

        // Check if it's NOT an HTTP/HTTPS URL and the file exists
        var isHttpUrl = path.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                        path.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

        if (isHttpUrl)
            return false;

        // Check if file exists (supports both local and network paths via GVFS)
        try
        {
            return File.Exists(path);
        }
        catch
        {
            return false;
        }
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// Converter that loads a Bitmap from a local file path.
/// Returns null if the file doesn't exist or can't be loaded.
/// </summary>
public class FilePathToBitmapConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string path || string.IsNullOrWhiteSpace(path))
            return null;

        // Skip HTTP/HTTPS URLs - those should use AsyncImageLoader
        if (path.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            return null;

        try
        {
            if (!File.Exists(path))
                return null;

            // Load bitmap from file
            return new Bitmap(path);
        }
        catch
        {
            // Failed to load image (corrupt, unsupported format, etc.)
            return null;
        }
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
