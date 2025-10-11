using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace MakeItOffline.Avalonia.Converters;

public class AutoDownloadButtonConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool autoDownload)
        {
            return autoDownload ? "Disable Auto-download" : "Enable Auto-download";
        }
        return "Toggle Auto-download";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
