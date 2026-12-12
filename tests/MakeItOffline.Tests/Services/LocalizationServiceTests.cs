using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Avalonia.Media;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;
using Moq;
using Xunit;

namespace MakeItOffline.Tests.Services;

public class LocalizationServiceTests
{
    private readonly AppSettings _settings = new();
    private LocalizationService Create() => new(_settings, Mock.Of<ILoggerService>());

    [Fact]
    public void EmbeddedCatalogsHaveIdenticalKeysBeforeFallback()
    {
        var english = LocalizationService.LoadCatalog("en");
        Assert.NotEmpty(english);
        var languages = Create().AvailableLanguages;
        Assert.Equal(new[] { "en", "ar", "es", "fr", "de" }, languages.Select(l => l.Code));
        foreach (var language in languages)
        {
            var catalog = LocalizationService.LoadCatalog(language.Code);
            Assert.Equal(english.Keys.Order(), catalog.Keys.Order());
            Assert.All(catalog.Values, value => Assert.False(string.IsNullOrWhiteSpace(value)));
        }
    }

    [Theory]
    [InlineData("en", "Library", false)]
    [InlineData("ar", "المكتبة", true)]
    [InlineData("es", "Biblioteca", false)]
    [InlineData("fr", "Bibliothèque", false)]
    [InlineData("de", "Mediathek", false)]
    public void SwitchUpdatesResourcesAndSettingsBeforeNotifying(string code, string title, bool rtl)
    {
        var service = Create();
        service.SetLanguage(rtl ? "es" : "ar");
        int changes = 0;
        service.LanguageChanged += (_, _) =>
        {
            changes++;
            Assert.Equal(code, service.CurrentLanguage);
            Assert.Equal(code, _settings.Language);
            Assert.Equal(title, service["Nav.Library"]);
            Assert.True(service.Resources.TryGetResource("Loc.Nav.Library", null, out var label));
            Assert.Equal(title, label);
            Assert.Equal(rtl, service.IsRightToLeft);
            Assert.Equal(rtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight, service.CurrentFlowDirection);
            Assert.True(service.Resources.TryGetResource("Loc.FlowDirection", null, out var direction));
            Assert.Equal(service.CurrentFlowDirection, direction);
        };
        service.SetLanguage(code);
        service.SetLanguage(code);
        Assert.Equal(1, changes);
    }

    [Fact]
    public void UnknownLocaleAndMissingTranslationsFallBackSafely()
    {
        var service = Create();
        Assert.Equal("en", service.CurrentLanguage);
        service.SetLanguage("fr");
        service.SetLanguage("unknown");
        Assert.Equal("en", service.CurrentLanguage);
        Assert.Equal("Library", service["Nav.Library"]);
        Assert.Equal("Unknown.Key", service["Unknown.Key"]);
        Assert.Equal("Library", LocalizationService.Resolve("Nav.Library",
            new Dictionary<string, string>(), LocalizationService.LoadCatalog("en")));
    }

    [Fact]
    public void LanguageSurvivesRestartAndResetsWithGeneralSettings()
    {
        var path = Path.GetTempFileName();
        try
        {
            var storage = new SettingsService(path);
            Assert.Equal("en", storage.Settings.Language);
            var service = new LocalizationService(storage.Settings, Mock.Of<ILoggerService>());
            service.SetLanguage("ar");
            storage.SaveSettings();
            var restored = new SettingsService(path).Settings;
            Assert.Equal("ar", restored.Language);
            var restarted = new LocalizationService(restored, Mock.Of<ILoggerService>());
            Assert.True(restarted.IsRightToLeft);
            SettingsDefaults.Reset(restored, SettingsSection.General);
            Assert.Equal("en", restarted.CurrentLanguage);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
