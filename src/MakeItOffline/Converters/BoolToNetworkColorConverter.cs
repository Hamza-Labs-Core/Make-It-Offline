using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace MakeItOffline.Avalonia.Converters;

/// <summary>
/// Converts a boolean network status to a color brush.
/// True = Green (#107C10 - Online), False = Red (#E81123 - Offline)
/// </summary>
public class BoolToNetworkColorConverter : IValueConverter
{
    private static readonly SolidColorBrush OnlineBrush = new(Color.Parse("#107C10"));
    private static readonly SolidColorBrush OfflineBrush = new(Color.Parse("#E81123"));

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool isOnline)
        {
            return isOnline ? OnlineBrush : OfflineBrush;
        }

        return OfflineBrush;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
