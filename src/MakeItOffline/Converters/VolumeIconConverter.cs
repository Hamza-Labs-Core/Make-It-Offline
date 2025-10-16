using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace MakeItOffline.Avalonia.Converters;

/// <summary>
/// Converts boolean muted state to volume icon path data
/// </summary>
public class VolumeIconConverter : IValueConverter
{
    private const string VolumeIcon = "M 0,6 L 4,6 L 8,2 L 8,14 L 4,10 L 0,10 Z M 10,4 Q 12,6 12,8 Q 12,10 10,12";
    private const string MutedIcon = "M 0,6 L 4,6 L 8,2 L 8,14 L 4,10 L 0,10 Z M 10,4 L 14,8 M 14,4 L 10,8";

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool isMuted)
        {
            return isMuted ? MutedIcon : VolumeIcon;
        }

        return VolumeIcon;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
