using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using MakeItOffline.Avalonia.ViewModels;

namespace MakeItOffline.Avalonia.Converters;

/// <summary>
/// Converts TranslationStatus to a color for UI display
/// </summary>
public class TranslationStatusToColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not TranslationStatus status)
            return new SolidColorBrush(Colors.Gray);

        return status switch
        {
            TranslationStatus.Pending => new SolidColorBrush(Color.Parse("#757575")),      // Gray
            TranslationStatus.InProgress => new SolidColorBrush(Color.Parse("#2196F3")),   // Blue
            TranslationStatus.Completed => new SolidColorBrush(Color.Parse("#4CAF50")),    // Green
            TranslationStatus.Failed => new SolidColorBrush(Color.Parse("#F44336")),       // Red
            TranslationStatus.Cancelled => new SolidColorBrush(Color.Parse("#FF9800")),    // Orange
            _ => new SolidColorBrush(Colors.Gray)
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
