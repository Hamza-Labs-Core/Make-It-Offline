using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.ViewModels.Settings;
using Xunit;

namespace MakeItOffline.Tests.ViewModels.Settings;

public class SettingsViewModelTests
{
    private sealed class Harness
    {
        public AppSettings Settings { get; set; } = new() { DownloadFolder = Path.GetTempPath() };
        public int Saves { get; private set; }
        public Action? Tick { get; private set; }
        public bool TimerStopped { get; private set; }

        public SettingsViewModel Create() => new(
            () => Settings,
            _ =>
            {
                Saves++;
                return Task.CompletedTask;
            },
            new SettingsValidator(_ => true, _ => true),
            tick =>
            {
                Tick = tick;
                TimerStopped = false;
                return new Stop(() => TimerStopped = true);
            });

        private sealed class Stop(Action stop) : IDisposable
        {
            public void Dispose() => stop();
        }
    }

    [Fact]
    public void Categories_ShouldBeInTheOrderOfTheSections()
    {
        var screen = new Harness().Create();

        screen.Categories.Select(c => c.Section).Should().Equal(Enum.GetValues<SettingsSection>());
        screen.SelectedCategory!.Section.Should().Be(SettingsSection.General);
    }

    [Fact]
    public async Task Changes_ShouldBeSavedByTheTimerAndOnClose()
    {
        var harness = new Harness();
        var screen = harness.Create();
        screen.Open();

        harness.Settings.MaxConcurrentDownloads = 5;
        await screen.CheckForChangesAsync();

        harness.Saves.Should().Be(1);
        screen.IsSaved.Should().BeTrue();
        screen.SaveStatusText.Should().Be(SettingsViewModel.SavedText);

        harness.Settings.MaxConcurrentDownloads = 6;
        await screen.CloseAsync();

        harness.Saves.Should().Be(2);
        harness.TimerStopped.Should().BeTrue();
    }

    [Fact]
    public async Task AFieldWithAnError_ShouldShowItsProblemAndHoldTheSave()
    {
        var harness = new Harness();
        var screen = harness.Create();
        screen.Open();

        harness.Settings.DownloadFolder = "not a full path";
        await screen.CheckForChangesAsync();

        harness.Saves.Should().Be(0);
        screen.SaveState.Should().Be(SettingsSaveState.Invalid);
        screen.Problems.DownloadFolder.Should().NotBeNull();
        screen.Problems.ErrorCount.Should().Be(1);
        screen.SaveStatusText.Should().Contain("one field");
    }

    [Fact]
    public void Search_ShouldCountMatchesPerPage()
    {
        var screen = new Harness().Create();

        screen.SearchText = "proxy";
        screen.ReportMatches(new Dictionary<SettingsSection, int> { [SettingsSection.Network] = 5 });

        screen.IsSearching.Should().BeTrue();
        screen.Categories.Single(c => c.Section == SettingsSection.Network).MatchText.Should().Be("5");
        screen.Categories.Single(c => c.Section == SettingsSection.General).HasNoMatches.Should().BeTrue();
        screen.SearchSummary.Should().Be("5 settings match");

        screen.ClearSearchCommand.Execute(null);

        screen.IsSearching.Should().BeFalse();
        screen.Categories.Should().OnlyContain(c => c.MatchCount == -1);
    }

    [Fact]
    public void Search_WithoutMatches_ShouldSaySo()
    {
        var screen = new Harness().Create();

        screen.SearchText = "zzz";
        screen.ReportMatches(new Dictionary<SettingsSection, int>());

        screen.SearchSummary.Should().Contain("No setting matches \"zzz\"");
    }

    [Fact]
    public void ChoosingAPage_ShouldLeaveTheSearch()
    {
        var screen = new Harness().Create();
        screen.SearchText = "folder";

        screen.ShowSection(SettingsSection.Tools);

        screen.SelectedCategory!.Section.Should().Be(SettingsSection.Tools);
        screen.SearchText.Should().BeEmpty();
    }

    [Fact]
    public void DelayInSeconds_ShouldBeSavedInMilliseconds()
    {
        var harness = new Harness();
        var screen = harness.Create();

        screen.DelayBetweenDownloadsSeconds = 2.5m;
        harness.Settings.DelayBetweenDownloadsMs.Should().Be(2500);

        screen.DelayBetweenDownloadsSeconds = 9999m;
        harness.Settings.DelayBetweenDownloadsMs.Should().Be(600_000);
    }

    [Fact]
    public void CookieBrowser_ShouldMapToTheSavedId()
    {
        var harness = new Harness();
        var screen = harness.Create();

        screen.UsesCookies.Should().BeFalse();
        screen.SelectedCookieBrowser = SettingsViewModel.CookieBrowsers.Single(b => b.Id == "firefox");

        harness.Settings.Download.CookiesFromBrowser.Should().Be("firefox");
        screen.UsesCookies.Should().BeTrue();
    }

    [Fact]
    public void TurningTheProxyOn_ShouldPickAKind()
    {
        var harness = new Harness();
        var screen = harness.Create();

        screen.ProxyEnabled = true;

        harness.Settings.Proxy.IsEnabled.Should().BeTrue();
        harness.Settings.Proxy.ProxyType.Should().Be(ProxyType.Http);
        screen.SelectedProxyType!.Type.Should().Be(ProxyType.Http);
    }

    [Fact]
    public void SpeedPresets_ShouldTurnTheLimitOn()
    {
        var harness = new Harness();
        var screen = harness.Create();

        screen.SetBandwidthLimitCommand.Execute(5120);

        harness.Settings.Bandwidth.LimitEnabled.Should().BeTrue();
        harness.Settings.Bandwidth.LimitKbps.Should().Be(5120);
        screen.BandwidthLimitText.Should().Contain("5").And.Contain("MB/s");
    }

    [Fact]
    public void TypingASpeed_ShouldUpdateItsTextWhileOpen()
    {
        var harness = new Harness();
        var screen = harness.Create();
        screen.Open();
        var changed = new List<string?>();
        screen.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        harness.Settings.Bandwidth.LimitKbps = 512;

        changed.Should().Contain(nameof(SettingsViewModel.BandwidthLimitText));
        screen.BandwidthLimitText.Should().Be("= 512 KB/s");
    }

    [Fact]
    public void ResetSection_ShouldResetThePageAndTellTheViews()
    {
        var harness = new Harness();
        var screen = harness.Create();
        harness.Settings.DelayBetweenDownloadsMs = 0;
        SettingsSection? reset = SettingsSection.Advanced;
        screen.WasReset += section => reset = section;

        screen.ResetSectionCommand.Execute(SettingsSection.Downloads);

        harness.Settings.DelayBetweenDownloadsMs.Should().Be(1000);
        screen.DelayBetweenDownloadsSeconds.Should().Be(1m);
        reset.Should().Be(SettingsSection.Downloads);
    }

    [Fact]
    public void ResetAll_ShouldWaitForConfirmation()
    {
        var harness = new Harness();
        var screen = harness.Create();
        harness.Settings.MaxConcurrentDownloads = 9;

        screen.AskToResetAllCommand.Execute(null);
        screen.IsConfirmingResetAll.Should().BeTrue();
        screen.CancelResetAllCommand.Execute(null);
        harness.Settings.MaxConcurrentDownloads.Should().Be(9);

        screen.AskToResetAllCommand.Execute(null);
        screen.ResetAllCommand.Execute(null);

        harness.Settings.MaxConcurrentDownloads.Should().Be(3);
        screen.IsConfirmingResetAll.Should().BeFalse();
    }

    [Fact]
    public void Pages_ShouldFollowAReplacedSettingsObject()
    {
        var harness = new Harness();
        var screen = harness.Create();

        harness.Settings = new AppSettings { DelayBetweenDownloadsMs = 3000 };

        screen.DelayBetweenDownloadsSeconds.Should().Be(3m);
    }
}

public class SubtitleSettingsViewModelTests
{
    private static (AppSettings Settings, SubtitleSettingsViewModel Page) Create(AppSettings? settings = null)
    {
        settings ??= new AppSettings();
        return (settings, new SubtitleSettingsViewModel(() => settings));
    }

    [Fact]
    public void Defaults_ShouldBeEveryCreatorLanguage()
    {
        var (_, page) = Create();

        page.Choice.Should().Be(SubtitleChoice.AllCreatorLanguages);
        page.IsChoosingLanguages.Should().BeFalse();
    }

    [Theory]
    [InlineData(SubtitleChoice.None, false, false)]
    [InlineData(SubtitleChoice.AllCreatorLanguages, true, false)]
    [InlineData(SubtitleChoice.ChosenLanguages, true, true)]
    public void Choice_ShouldMapOntoTheSavedSettings(SubtitleChoice choice, bool writeSubtitles, bool autoDownload)
    {
        var (settings, page) = Create();

        page.SelectedChoice = SubtitleSettingsViewModel.Choices.Single(c => c.Choice == choice);

        settings.Download.WriteSubtitles.Should().Be(writeSubtitles);
        settings.Subtitle.AutoDownload.Should().Be(autoDownload);
        Create(settings).Page.Choice.Should().Be(choice, "reading the settings again gives the same choice");
    }

    [Fact]
    public void Languages_ShouldBeAddedOnceMovedAndRemoved()
    {
        var (settings, page) = Create();
        page.Choice = SubtitleChoice.ChosenLanguages;
        var english = page.AvailableLanguages.Single(l => l.Code == "en");
        var german = page.AvailableLanguages.Single(l => l.Code == "de");

        page.SelectedLanguageToAdd = english;
        page.AddLanguageCommand.Execute(null);
        page.SelectedLanguageToAdd = german;
        page.AddLanguageCommand.Execute(null);
        page.SelectedLanguageToAdd = english;
        page.AddLanguageCommand.CanExecute(null).Should().BeFalse("it is in the list already");

        page.MoveLanguageUpCommand.Execute(page.PreferredLanguages[1]);
        settings.Subtitle.PreferredLanguages.Should().Equal("de", "en");

        page.RemoveLanguageCommand.Execute(page.PreferredLanguages[0]);
        settings.Subtitle.PreferredLanguages.Should().Equal("en");
        page.Summary.Should().Contain("English");
    }

    [Fact]
    public void Details_ShouldWriteIntoTheSharedSettings()
    {
        var (settings, page) = Create();

        page.IncludeAutoGenerated = false;
        page.EmbedInVideo = true;
        page.SelectedFormat = SubtitleSettingsViewModel.Formats.Single(f => f.Format == SubtitleFormat.VTT);
        page.ConvertToPreferredFormat = true;

        settings.Subtitle.IncludeAutoGenerated.Should().BeFalse();
        settings.Subtitle.EmbedInVideo.Should().BeTrue();
        settings.Subtitle.Format.Should().Be(SubtitleFormat.VTT);
        settings.Subtitle.ConvertToPreferredFormat.Should().BeTrue();
        page.CanConvert.Should().BeTrue();
    }

    [Fact]
    public void Refresh_ShouldReadAReplacedSubtitleObject()
    {
        var (settings, page) = Create();
        settings.Subtitle = new SubtitleSettings { AutoDownload = true, PreferredLanguages = ["fr"] };

        page.Refresh();

        page.Choice.Should().Be(SubtitleChoice.ChosenLanguages);
        page.PreferredLanguages.Select(l => l.Code).Should().Equal("fr");
    }
}
