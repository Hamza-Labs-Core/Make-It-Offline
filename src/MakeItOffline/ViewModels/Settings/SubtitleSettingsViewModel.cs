using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.ViewModels.Settings;

/// <summary>Which subtitles downloads save.</summary>
public enum SubtitleChoice
{
    /// <summary>No subtitles.</summary>
    None,

    /// <summary>Every subtitle the creator uploaded, in any language, without live chat or machine-made ones.</summary>
    AllCreatorLanguages,

    /// <summary>The languages in the list, with the extra choices that go with them.</summary>
    ChosenLanguages
}

/// <summary>A subtitle choice as the Settings list shows it.</summary>
public sealed record SubtitleChoiceOption(SubtitleChoice Choice, string Label)
{
    public override string ToString() => Label;
}

/// <summary>A subtitle file format as the Settings list shows it.</summary>
public sealed record SubtitleFormatOption(SubtitleFormat Format, string Label)
{
    public override string ToString() => Label;
}

/// <summary>
/// The Subtitles page of Settings. It writes straight into the one settings object the whole application uses,
/// which Settings saves by itself; it keeps no copy of its own.
/// </summary>
/// <remarks>
/// The three choices map onto the saved settings without changing what yt-dlp is asked for:
/// none = <c>Download.WriteSubtitles</c> off and <c>Subtitle.AutoDownload</c> off;
/// every creator-made language = <c>WriteSubtitles</c> on, which sends <c>--sub-langs all,-live_chat</c>;
/// chosen languages = <c>Subtitle.AutoDownload</c> on, which sends <c>Subtitle.ToYtDlpOptions()</c>.
/// </remarks>
public partial class SubtitleSettingsViewModel : ViewModelBase
{
    public const string NoneLabel = "Don't save subtitles";
    public const string AllCreatorLanguagesLabel = "Every language the creator uploaded";
    public const string ChosenLanguagesLabel = "Only the languages I choose";

    private readonly Func<AppSettings> _getSettings;
    private readonly ILoggerService _logger;

    public SubtitleSettingsViewModel(Func<AppSettings> getSettings, ILoggerService? logger = null)
    {
        _getSettings = getSettings;
        _logger = logger ?? LoggerService.ForContext<SubtitleSettingsViewModel>();
        AvailableLanguages = SubtitleLanguage.GetAllLanguages();
        Refresh();
    }

    public static IReadOnlyList<SubtitleChoiceOption> Choices { get; } =
    [
        new(SubtitleChoice.None, NoneLabel),
        new(SubtitleChoice.AllCreatorLanguages, AllCreatorLanguagesLabel),
        new(SubtitleChoice.ChosenLanguages, ChosenLanguagesLabel)
    ];

    public static IReadOnlyList<SubtitleFormatOption> Formats { get; } =
    [
        new(SubtitleFormat.Best, "Best available (no conversion)"),
        new(SubtitleFormat.SRT, "SRT (SubRip, plays almost everywhere)"),
        new(SubtitleFormat.VTT, "VTT (WebVTT)"),
        new(SubtitleFormat.ASS, "ASS (Advanced SubStation Alpha)"),
        new(SubtitleFormat.SSA, "SSA (SubStation Alpha)"),
        new(SubtitleFormat.SUB, "SUB (MicroDVD)"),
        new(SubtitleFormat.TTML, "TTML (W3C)")
    ];

    private AppSettings Settings => _getSettings();

    private SubtitleSettings Subtitle => Settings.Subtitle ??= new SubtitleSettings();

    private DownloadSettings Download => Settings.Download ??= new DownloadSettings();

    public SubtitleChoice Choice
    {
        get => Subtitle.AutoDownload
            ? SubtitleChoice.ChosenLanguages
            : Download.WriteSubtitles ? SubtitleChoice.AllCreatorLanguages : SubtitleChoice.None;
        set
        {
            if (value == Choice)
            {
                return;
            }

            Subtitle.AutoDownload = value == SubtitleChoice.ChosenLanguages;
            Download.WriteSubtitles = value != SubtitleChoice.None;
            _logger.LogInformation("Subtitles chosen: {Choice}", value);
            OnPropertyChanged();
            OnPropertyChanged(nameof(SelectedChoice));
            OnPropertyChanged(nameof(IsChoosingLanguages));
            OnPropertyChanged(nameof(Summary));
        }
    }

    public SubtitleChoiceOption SelectedChoice
    {
        get => Choices.First(c => c.Choice == Choice);
        set
        {
            if (value != null)
            {
                Choice = value.Choice;
            }
        }
    }

    /// <summary>The language list and its extra choices only matter for chosen languages.</summary>
    public bool IsChoosingLanguages => Choice == SubtitleChoice.ChosenLanguages;

    /// <summary>The chosen languages, the preferred one first.</summary>
    public ObservableCollection<SubtitleLanguage> PreferredLanguages { get; } = new();

    public IReadOnlyList<SubtitleLanguage> AvailableLanguages { get; }

    public bool HasNoLanguages => PreferredLanguages.Count == 0;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddLanguageCommand))]
    private SubtitleLanguage? _selectedLanguageToAdd;

    public bool IncludeAutoGenerated
    {
        get => Subtitle.IncludeAutoGenerated;
        set => Change(Subtitle.IncludeAutoGenerated, value, v => Subtitle.IncludeAutoGenerated = v);
    }

    public bool EmbedInVideo
    {
        get => Subtitle.EmbedInVideo;
        set => Change(Subtitle.EmbedInVideo, value, v => Subtitle.EmbedInVideo = v);
    }

    public bool ConvertToPreferredFormat
    {
        get => Subtitle.ConvertToPreferredFormat;
        set => Change(Subtitle.ConvertToPreferredFormat, value, v => Subtitle.ConvertToPreferredFormat = v);
    }

    public SubtitleFormatOption SelectedFormat
    {
        get => Formats.FirstOrDefault(f => f.Format == Subtitle.Format) ?? Formats[0];
        set
        {
            if (value != null)
            {
                Change(Subtitle.Format, value.Format, v => Subtitle.Format = v);
                OnPropertyChanged(nameof(CanConvert));
            }
        }
    }

    /// <summary>Converting needs a format to convert to.</summary>
    public bool CanConvert => Subtitle.Format != SubtitleFormat.Best;

    /// <summary>What downloads will save, in one sentence.</summary>
    public string Summary => Choice switch
    {
        SubtitleChoice.None => "Videos are saved without subtitles.",
        SubtitleChoice.AllCreatorLanguages =>
            "Every subtitle the uploader wrote is saved next to the video, in every language. Machine-made captions and live chat are left out.",
        _ when PreferredLanguages.Count == 0 =>
            "Add at least one language. Until then yt-dlp picks one for you, usually English.",
        _ => $"Saves {string.Join(", ", PreferredLanguages.Select(l => l.Name))}"
             + (IncludeAutoGenerated ? ", machine-made captions included" : string.Empty)
             + (EmbedInVideo ? ", embedded in the video file" : string.Empty)
             + "."
    };

    [RelayCommand(CanExecute = nameof(CanAddLanguage))]
    private void AddLanguage()
    {
        if (SelectedLanguageToAdd is not { } language || !CanAddLanguage())
        {
            return;
        }

        PreferredLanguages.Add(language);
        SelectedLanguageToAdd = null;
        WriteLanguages();
    }

    private bool CanAddLanguage() =>
        SelectedLanguageToAdd != null && PreferredLanguages.All(l => l.Code != SelectedLanguageToAdd.Code);

    [RelayCommand]
    private void RemoveLanguage(SubtitleLanguage? language)
    {
        if (language != null && PreferredLanguages.Remove(language))
        {
            WriteLanguages();
        }
    }

    [RelayCommand]
    private void MoveLanguageUp(SubtitleLanguage? language) => Move(language, -1);

    [RelayCommand]
    private void MoveLanguageDown(SubtitleLanguage? language) => Move(language, +1);

    private void Move(SubtitleLanguage? language, int step)
    {
        var index = language == null ? -1 : PreferredLanguages.IndexOf(language);
        var target = index + step;
        if (index < 0 || target < 0 || target >= PreferredLanguages.Count)
        {
            return;
        }

        PreferredLanguages.Move(index, target);
        WriteLanguages();
    }

    private void WriteLanguages()
    {
        Subtitle.PreferredLanguages = PreferredLanguages.Select(l => l.Code).ToList();
        _logger.LogInformation("Subtitle languages chosen: {Languages}", string.Join(",", Subtitle.PreferredLanguages));
        AddLanguageCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(HasNoLanguages));
        OnPropertyChanged(nameof(Summary));
    }

    /// <summary>
    /// Read the settings again, after they were reset or replaced.
    /// </summary>
    public void Refresh()
    {
        PreferredLanguages.Clear();
        foreach (var code in Subtitle.PreferredLanguages ?? [])
        {
            PreferredLanguages.Add(SubtitleLanguage.GetByCode(code)
                                   ?? new SubtitleLanguage { Code = code, Name = code.ToUpperInvariant() });
        }

        OnPropertyChanged(string.Empty);
        AddLanguageCommand.NotifyCanExecuteChanged();
    }

    private void Change<T>(T current, T value, Action<T> write, [System.Runtime.CompilerServices.CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(current, value))
        {
            return;
        }

        write(value);
        _logger.LogInformation("Subtitle setting changed: {Setting}={Value}", name ?? "?", value?.ToString() ?? "(none)");
        OnPropertyChanged(name);
        OnPropertyChanged(nameof(Summary));
    }
}
