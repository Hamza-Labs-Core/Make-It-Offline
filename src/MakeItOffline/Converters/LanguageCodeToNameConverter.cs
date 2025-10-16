using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;

namespace MakeItOffline.Avalonia.Converters;

/// <summary>
/// Converts language code to display name
/// </summary>
public class LanguageCodeToNameConverter : IValueConverter
{
    private static readonly Dictionary<string, string> LanguageNames = new()
    {
        { "en", "English" },
        { "es", "Spanish" },
        { "fr", "French" },
        { "de", "German" },
        { "it", "Italian" },
        { "pt", "Portuguese" },
        { "ru", "Russian" },
        { "ja", "Japanese" },
        { "ko", "Korean" },
        { "zh", "Chinese" },
        { "ar", "Arabic" },
        { "hi", "Hindi" },
        { "nl", "Dutch" },
        { "pl", "Polish" },
        { "tr", "Turkish" },
        { "sv", "Swedish" },
        { "da", "Danish" },
        { "fi", "Finnish" },
        { "no", "Norwegian" },
        { "el", "Greek" },
        { "cs", "Czech" },
        { "hu", "Hungarian" },
        { "ro", "Romanian" },
        { "bg", "Bulgarian" },
        { "sk", "Slovak" },
        { "uk", "Ukrainian" },
        { "vi", "Vietnamese" },
        { "th", "Thai" },
        { "id", "Indonesian" },
        { "ms", "Malay" }
    };

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string languageCode)
            return "Unknown";

        var code = languageCode.ToLowerInvariant();
        return LanguageNames.TryGetValue(code, out var name) ? name : code.ToUpperInvariant();
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
