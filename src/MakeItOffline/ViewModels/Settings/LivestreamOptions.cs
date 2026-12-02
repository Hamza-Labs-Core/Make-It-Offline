using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.ViewModels.Settings;

/// <summary>
/// The choices of Settings → Subscriptions → Livestreams that are combo boxes, written straight into the livestream settings that
/// are saved with Save. Checkboxes and numbers bind to the settings themselves.
/// </summary>
public partial class LivestreamOptions : ObservableObject
{
    public const string RecordOffLabel = "Off";
    public const string RecordAutoDownloadLabel = "Only channels with auto-download on";
    public const string RecordAllLabel = "All channels";

    public const string EndAutomaticLabel = "Download it for channels with auto-download on";
    public const string EndNothingLabel = "Do nothing";
    public const string EndDownloadLabel = "Download the finished video";
    public const string EndInterruptedLabel = "Download it only if the recording was interrupted";

    private static readonly ILoggerService Logger = LoggerService.ForContext<LivestreamOptions>();
    private readonly LivestreamSettings _settings;

    public LivestreamOptions(LivestreamSettings settings) => _settings = settings;

    public static IReadOnlyList<string> AutoRecordModes { get; } = [RecordOffLabel, RecordAutoDownloadLabel, RecordAllLabel];

    public static IReadOnlyList<string> EndActions { get; } = [EndAutomaticLabel, EndNothingLabel, EndDownloadLabel, EndInterruptedLabel];

    /// <summary>"Record automatically when a stream starts", as shown in its combo box.</summary>
    public string SelectedAutoRecordMode
    {
        get => _settings.AutoRecord switch
        {
            AutoRecordMode.Off => RecordOffLabel,
            AutoRecordMode.AllChannels => RecordAllLabel,
            _ => RecordAutoDownloadLabel
        };
        set
        {
            var mode = value switch
            {
                RecordOffLabel => AutoRecordMode.Off,
                RecordAllLabel => AutoRecordMode.AllChannels,
                _ => AutoRecordMode.AutoDownloadChannels
            };
            if (mode == _settings.AutoRecord)
                return;
            _settings.AutoRecord = mode;
            Logger.LogInformation("Livestream auto-record chosen: {Mode}", mode);
            OnPropertyChanged();
        }
    }

    /// <summary>"When a stream ends", as shown in its combo box.</summary>
    public string SelectedEndAction
    {
        get => _settings.WhenStreamEnds switch
        {
            StreamEndAction.DoNothing => EndNothingLabel,
            StreamEndAction.DownloadFinished => EndDownloadLabel,
            StreamEndAction.DownloadIfInterrupted => EndInterruptedLabel,
            _ => EndAutomaticLabel
        };
        set
        {
            var action = value switch
            {
                EndNothingLabel => StreamEndAction.DoNothing,
                EndDownloadLabel => StreamEndAction.DownloadFinished,
                EndInterruptedLabel => StreamEndAction.DownloadIfInterrupted,
                _ => StreamEndAction.Automatic
            };
            if (action == _settings.WhenStreamEnds)
                return;
            _settings.WhenStreamEnds = action;
            Logger.LogInformation("Livestream end action chosen: {Action}", action);
            OnPropertyChanged();
        }
    }
}
