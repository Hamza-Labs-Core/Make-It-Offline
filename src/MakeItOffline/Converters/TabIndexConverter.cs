using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace MakeItOffline.Avalonia.Converters;

public class TabIndexConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string tab)
        {
            return tab == "Playlists" ? 1 : 0;
        }
        return 0;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is int index)
        {
            return index == 1 ? "Playlists" : "Channels";
        }
        return "Channels";
    }
}
