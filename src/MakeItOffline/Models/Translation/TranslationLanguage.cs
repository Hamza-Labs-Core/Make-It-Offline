using System;

namespace MakeItOffline.Models.Translation;

/// <summary>
/// Represents a language supported for translation
/// </summary>
public class TranslationLanguage
{
    /// <summary>
    /// Language code (ISO 639-1, e.g., "en", "es", "fr")
    /// </summary>
    public required string Code { get; set; }

    /// <summary>
    /// Display name in English
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Native name of the language
    /// </summary>
    public string? NativeName { get; set; }

    /// <summary>
    /// Whether the provider supports formality control
    /// </summary>
    public bool SupportsFormality { get; set; }

    /// <summary>
    /// Get display text for UI
    /// </summary>
    public string DisplayName => NativeName != null ? $"{Name} ({NativeName})" : Name;

    public override string ToString() => DisplayName;

    public override bool Equals(object? obj)
    {
        return obj is TranslationLanguage lang && Code.Equals(lang.Code, StringComparison.OrdinalIgnoreCase);
    }

    public override int GetHashCode() => Code.GetHashCode();
}
