using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;

namespace MakeItOffline.Avalonia.Converters;

/// <summary>
/// The number of new videos of a channel, from its id and the Library's counts per channel. Gives the count as text,
/// or, bound to a bool such as IsVisible, whether there is any.
/// </summary>
public sealed class ChannelNewCountConverter : IMultiValueConverter
{
    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        var count = values.Count == 2 && values[0] is int channelId && values[1] is IReadOnlyDictionary<int, int> counts
            && counts.TryGetValue(channelId, out var found)
                ? found
                : 0;

        return targetType == typeof(bool) || targetType == typeof(bool?)
            ? count > 0
            : count.ToString(culture);
    }
}
