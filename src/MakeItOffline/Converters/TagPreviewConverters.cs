using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia.Data.Converters;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Converters;

/// <summary>The first tags of a video for its row, by name: three at most.</summary>
public sealed class TagPreviewConverter : IValueConverter
{
    public const int Shown = 3;

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is IEnumerable<Tag> tags
            ? tags.OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase).Take(Shown).ToList()
            : null;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>"+2" when a video has more tags than its row shows, else nothing.</summary>
public sealed class MoreTagsConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is IEnumerable<Tag> tags && tags.Count() is var count && count > TagPreviewConverter.Shown
            ? $"+{count - TagPreviewConverter.Shown}"
            : null;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
