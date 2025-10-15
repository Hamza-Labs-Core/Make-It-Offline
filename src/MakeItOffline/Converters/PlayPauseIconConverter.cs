using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace MakeItOffline.Avalonia.Converters;

/// <summary>
/// Converts boolean playing state to play/pause icon path data
/// </summary>
public class PlayPauseIconConverter : IValueConverter
{
    private const string PlayIcon = "M 0,0 L 16,8 L 0,16 Z";
    private const string PauseIcon = "M 0,0 L 5,0 L 5,16 L 0,16 Z M 11,0 L 16,0 L 16,16 L 11,16 Z";

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool isPlaying)
        {
            return isPlaying ? PauseIcon : PlayIcon;
        }

        return PlayIcon;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
