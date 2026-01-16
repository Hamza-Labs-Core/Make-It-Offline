using System;
using System.Collections;
using System.Globalization;
using Avalonia.Data.Converters;

namespace MakeItOffline.Avalonia.Converters;

/// <summary>
/// Converts a collection to a boolean indicating whether it contains a specified item.
/// The item to check is passed via the ConverterParameter.
/// </summary>
public class CollectionContainsConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is IList list && parameter != null)
        {
            return list.Contains(parameter);
        }

        if (value is IEnumerable enumerable && parameter != null)
        {
            foreach (var item in enumerable)
            {
                if (Equals(item, parameter))
                    return true;
            }
        }

        return false;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
