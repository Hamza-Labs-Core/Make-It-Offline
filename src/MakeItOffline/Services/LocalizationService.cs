using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Media;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Services;

public sealed record InterfaceLanguage(string Code, string DisplayName, bool IsRightToLeft = false);

public interface ILocalizationService
{
    IReadOnlyList<InterfaceLanguage> AvailableLanguages { get; }
    string CurrentLanguage { get; }
    bool IsRightToLeft { get; }
    FlowDirection CurrentFlowDirection { get; }
    ResourceDictionary Resources { get; }
    string this[string key] { get; }
    event EventHandler? LanguageChanged;
    void SetLanguage(string code);
}

/// <summary>Updates the application's merged resources on the UI thread. Settings autosave handles persistence.</summary>
public sealed class LocalizationService : ILocalizationService
{
    private readonly AppSettings _settings;
    private readonly ILoggerService _logger;
    private readonly IReadOnlyDictionary<string, string> _english = LoadCatalog("en");
    private IReadOnlyDictionary<string, string> _strings;
    private InterfaceLanguage _language;

    public IReadOnlyList<InterfaceLanguage> AvailableLanguages { get; } =
    [
        new("en", "English"),
        new("ar", "العربية (Arabic)", true),
        new("es", "Español"),
        new("fr", "Français"),
        new("de", "Deutsch")
    ];

    public LocalizationService(AppSettings settings, ILoggerService logger)
    {
        _settings = settings;
        _logger = logger;
        _language = AvailableLanguages[0];
        _strings = _english;
        ApplyResources();
        SetLanguage(settings.Language);
        settings.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(AppSettings.Language) && settings.Language != CurrentLanguage)
                SetLanguage(settings.Language);
        };
    }

    public string CurrentLanguage => _language.Code;
    public bool IsRightToLeft => _language.IsRightToLeft;
    public FlowDirection CurrentFlowDirection => IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
    public ResourceDictionary Resources { get; } = new();
    public string this[string key] => Resolve(key, _strings, _english);
    public event EventHandler? LanguageChanged;

    public void SetLanguage(string code)
    {
        var next = AvailableLanguages.FirstOrDefault(l => string.Equals(l.Code, code, StringComparison.OrdinalIgnoreCase))
                   ?? AvailableLanguages[0];
        var previous = CurrentLanguage;
        if (previous != next.Code)
        {
            _strings = next.Code == "en" ? _english : LoadCatalog(next.Code);
            _language = next;
            ApplyResources();
        }

        _settings.Language = next.Code;
        if (previous == next.Code)
            return;

        _logger.LogInformation("Interface language changed from {PreviousLanguage} to {Language}", previous, next.Code);
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ApplyResources()
    {
        // Build off-tree so one switch doesn't invalidate the entire UI once per key.
        var catalog = new ResourceDictionary { ["Loc.FlowDirection"] = CurrentFlowDirection };
        foreach (var key in _english.Keys)
            catalog["Loc." + key] = this[key];

        if (Resources.MergedDictionaries.Count == 0)
            Resources.MergedDictionaries.Add(catalog);
        else
            Resources.MergedDictionaries[0] = catalog;
    }

    internal static string Resolve(string key, IReadOnlyDictionary<string, string> strings,
        IReadOnlyDictionary<string, string> english) =>
        strings.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value : english.GetValueOrDefault(key, key);

    internal static IReadOnlyDictionary<string, string> LoadCatalog(string code)
    {
        using var stream = typeof(LocalizationService).Assembly.GetManifestResourceStream(
            $"MakeItOffline.Avalonia.Localization.{code}.json")
            ?? throw new InvalidOperationException($"Missing interface language resource '{code}'.");
        return JsonSerializer.Deserialize<Dictionary<string, string>>(stream)
               ?? throw new InvalidOperationException($"Empty interface language resource '{code}'.");
    }
}
