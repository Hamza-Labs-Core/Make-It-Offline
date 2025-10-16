using System;
using System.Collections.Generic;
using System.Linq;

namespace MakeItOffline.Avalonia.Models;

/// <summary>
/// Represents a language supported for translation
/// </summary>
public class TranslationLanguage
{
    /// <summary>
    /// Language code (ISO 639-1 or DeepL-specific)
    /// </summary>
    public required string Code { get; set; }

    /// <summary>
    /// Language name in English
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Native language name
    /// </summary>
    public string? NativeName { get; set; }

    /// <summary>
    /// Whether this language supports formality settings in DeepL
    /// </summary>
    public bool SupportsFormality { get; set; }

    /// <summary>
    /// Whether this can be used as a source language
    /// </summary>
    public bool CanBeSource { get; set; } = true;

    /// <summary>
    /// Whether this can be used as a target language
    /// </summary>
    public bool CanBeTarget { get; set; } = true;

    /// <summary>
    /// Get display name (Native name if available, otherwise English name)
    /// </summary>
    public string GetDisplayName()
    {
        return !string.IsNullOrWhiteSpace(NativeName) ? $"{Name} ({NativeName})" : Name;
    }

    /// <summary>
    /// Format for dropdown display
    /// </summary>
    public override string ToString()
    {
        return GetDisplayName();
    }

    /// <summary>
    /// Get all DeepL supported languages
    /// </summary>
    public static List<TranslationLanguage> GetDeepLLanguages()
    {
        return new List<TranslationLanguage>
        {
            // Source and target languages
            new() { Code = "BG", Name = "Bulgarian", NativeName = "Български", SupportsFormality = false },
            new() { Code = "CS", Name = "Czech", NativeName = "Čeština", SupportsFormality = false },
            new() { Code = "DA", Name = "Danish", NativeName = "Dansk", SupportsFormality = false },
            new() { Code = "DE", Name = "German", NativeName = "Deutsch", SupportsFormality = true },
            new() { Code = "EL", Name = "Greek", NativeName = "Ελληνικά", SupportsFormality = false },
            new() { Code = "EN", Name = "English", NativeName = "English", SupportsFormality = false, CanBeTarget = false }, // Source only
            new() { Code = "EN-GB", Name = "English (British)", NativeName = "English (UK)", SupportsFormality = false, CanBeSource = false }, // Target only
            new() { Code = "EN-US", Name = "English (American)", NativeName = "English (US)", SupportsFormality = false, CanBeSource = false }, // Target only
            new() { Code = "ES", Name = "Spanish", NativeName = "Español", SupportsFormality = true },
            new() { Code = "ET", Name = "Estonian", NativeName = "Eesti", SupportsFormality = false },
            new() { Code = "FI", Name = "Finnish", NativeName = "Suomi", SupportsFormality = false },
            new() { Code = "FR", Name = "French", NativeName = "Français", SupportsFormality = true },
            new() { Code = "HU", Name = "Hungarian", NativeName = "Magyar", SupportsFormality = false },
            new() { Code = "ID", Name = "Indonesian", NativeName = "Bahasa Indonesia", SupportsFormality = false },
            new() { Code = "IT", Name = "Italian", NativeName = "Italiano", SupportsFormality = true },
            new() { Code = "JA", Name = "Japanese", NativeName = "日本語", SupportsFormality = true },
            new() { Code = "KO", Name = "Korean", NativeName = "한국어", SupportsFormality = false },
            new() { Code = "LT", Name = "Lithuanian", NativeName = "Lietuvių", SupportsFormality = false },
            new() { Code = "LV", Name = "Latvian", NativeName = "Latviešu", SupportsFormality = false },
            new() { Code = "NB", Name = "Norwegian (Bokmål)", NativeName = "Norsk (Bokmål)", SupportsFormality = false },
            new() { Code = "NL", Name = "Dutch", NativeName = "Nederlands", SupportsFormality = true },
            new() { Code = "PL", Name = "Polish", NativeName = "Polski", SupportsFormality = true },
            new() { Code = "PT", Name = "Portuguese", NativeName = "Português", SupportsFormality = false, CanBeTarget = false }, // Source only
            new() { Code = "PT-BR", Name = "Portuguese (Brazilian)", NativeName = "Português (Brasil)", SupportsFormality = true, CanBeSource = false }, // Target only
            new() { Code = "PT-PT", Name = "Portuguese (European)", NativeName = "Português (Portugal)", SupportsFormality = true, CanBeSource = false }, // Target only
            new() { Code = "RO", Name = "Romanian", NativeName = "Română", SupportsFormality = false },
            new() { Code = "RU", Name = "Russian", NativeName = "Русский", SupportsFormality = true },
            new() { Code = "SK", Name = "Slovak", NativeName = "Slovenčina", SupportsFormality = false },
            new() { Code = "SL", Name = "Slovenian", NativeName = "Slovenščina", SupportsFormality = false },
            new() { Code = "SV", Name = "Swedish", NativeName = "Svenska", SupportsFormality = false },
            new() { Code = "TR", Name = "Turkish", NativeName = "Türkçe", SupportsFormality = false },
            new() { Code = "UK", Name = "Ukrainian", NativeName = "Українська", SupportsFormality = false },
            new() { Code = "ZH", Name = "Chinese (Simplified)", NativeName = "中文（简体）", SupportsFormality = false }
        };
    }

    /// <summary>
    /// Get source languages for DeepL
    /// </summary>
    public static List<TranslationLanguage> GetDeepLSourceLanguages()
    {
        return GetDeepLLanguages().Where(l => l.CanBeSource).ToList();
    }

    /// <summary>
    /// Get target languages for DeepL
    /// </summary>
    public static List<TranslationLanguage> GetDeepLTargetLanguages()
    {
        return GetDeepLLanguages().Where(l => l.CanBeTarget).ToList();
    }

    /// <summary>
    /// Find language by code (case-insensitive)
    /// </summary>
    public static TranslationLanguage? FindByCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return null;

        return GetDeepLLanguages().FirstOrDefault(l =>
            l.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Check if a language code is supported
    /// </summary>
    public static bool IsSupported(string code)
    {
        return FindByCode(code) != null;
    }

    /// <summary>
    /// Convert ISO 639-1 code to DeepL format
    /// </summary>
    public static string? ConvertToDeepLCode(string isoCode)
    {
        if (string.IsNullOrWhiteSpace(isoCode))
            return null;

        // Handle common ISO to DeepL conversions
        var conversions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["en"] = "EN",
            ["en-gb"] = "EN-GB",
            ["en-us"] = "EN-US",
            ["pt"] = "PT",
            ["pt-br"] = "PT-BR",
            ["pt-pt"] = "PT-PT",
            ["zh"] = "ZH",
            ["zh-cn"] = "ZH",
            ["zh-hans"] = "ZH",
            ["nb"] = "NB",
            ["no"] = "NB", // Norwegian defaults to Bokmål
        };

        if (conversions.TryGetValue(isoCode, out var deepLCode))
            return deepLCode;

        // Try uppercase version directly
        var upperCode = isoCode.ToUpperInvariant();
        if (IsSupported(upperCode))
            return upperCode;

        // Try first two characters for language variants
        if (isoCode.Length > 2)
        {
            var baseCode = isoCode.Substring(0, 2).ToUpperInvariant();
            if (IsSupported(baseCode))
                return baseCode;
        }

        return null;
    }

    /// <summary>
    /// Get languages that support formality settings
    /// </summary>
    public static List<TranslationLanguage> GetFormalityLanguages()
    {
        return GetDeepLLanguages().Where(l => l.SupportsFormality).ToList();
    }

    /// <summary>
    /// Check if two language codes are equivalent
    /// </summary>
    public static bool AreEquivalent(string code1, string code2)
    {
        if (string.IsNullOrWhiteSpace(code1) || string.IsNullOrWhiteSpace(code2))
            return false;

        // Direct match
        if (code1.Equals(code2, StringComparison.OrdinalIgnoreCase))
            return true;

        // Convert both to DeepL format and compare
        var deepL1 = ConvertToDeepLCode(code1);
        var deepL2 = ConvertToDeepLCode(code2);

        if (deepL1 == null || deepL2 == null)
            return false;

        return deepL1.Equals(deepL2, StringComparison.OrdinalIgnoreCase);
    }
}