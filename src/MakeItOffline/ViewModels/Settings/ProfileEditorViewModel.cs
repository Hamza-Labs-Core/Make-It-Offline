using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.ViewModels.Settings;

/// <summary>
/// The dialog that creates, clones or edits a download profile. Values are checked with
/// <see cref="ProfileValidator"/> as they are typed; Save stays disabled until they are allowed.
/// </summary>
public partial class ProfileEditorViewModel : ViewModelBase
{
    public const string DefaultTemplate = "%(title)s.%(ext)s";

    private readonly ProfilesService _profiles;
    private readonly ILoggerService _logger;

    /// <summary>The profile being edited; null when a new profile (or a clone) is made.</summary>
    private DownloadProfile? _editing;

    /// <summary>A clone keeps the settings this dialog does not show (subtitles) from its source.</summary>
    private DownloadProfile? _cloneSource;

    public ProfileEditorViewModel(ProfilesService profiles, ILoggerService? logger = null)
    {
        _profiles = profiles ?? throw new ArgumentNullException(nameof(profiles));
        _logger = logger ?? LoggerService.ForContext<ProfileEditorViewModel>();
    }

    /// <summary>Run, and awaited, after a profile is saved.</summary>
    public Func<DownloadProfile, Task>? OnSavedAsync { get; set; }

    public IReadOnlyList<string> VideoQualities { get; } = ["best", "2160", "1440", "1080", "720", "480", "360", "worst"];

    public IReadOnlyList<string> Containers { get; } = ["mp4", "mkv", "webm"];

    public IReadOnlyList<string> AudioFormats { get; } = ["mp3", "m4a", "opus", "best"];

    public IReadOnlyList<string> AudioQualities { get; } = ["128", "192", "320", "best"];

    [ObservableProperty]
    private bool _isOpen;

    [ObservableProperty]
    private string _title = "New profile";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ValidationError), nameof(HasValidationError), nameof(CanSave))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string _name = string.Empty;

    [ObservableProperty]
    private string? _description;

    [ObservableProperty]
    private string _videoQuality = "best";

    [ObservableProperty]
    private string _container = "mp4";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVideo))]
    private bool _audioOnly;

    [ObservableProperty]
    private string _audioFormat = "mp3";

    [ObservableProperty]
    private string _audioQuality = "192";

    [ObservableProperty]
    private bool _embedThumbnail;

    [ObservableProperty]
    private bool _embedMetadata;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ValidationError), nameof(HasValidationError), nameof(CanSave))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string? _outputTemplate;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ValidationError), nameof(HasValidationError), nameof(CanSave))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string? _customArguments;

    /// <summary>An error from saving, such as a name already in use.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? _errorMessage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSave))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private bool _isSaving;

    public bool IsVideo => !AudioOnly;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    /// <summary>Why the values cannot be saved yet, or null.</summary>
    public string? ValidationError =>
        ProfileValidator.ValidateName(Name) is { } nameProblem && !string.IsNullOrEmpty(Name)
            ? nameProblem
            : ProfileValidator.ValidateOutputTemplate(OutputTemplate) ?? ProfileValidator.ValidateCustomArguments(CustomArguments);

    public bool HasValidationError => ValidationError != null;

    public bool CanSave => !IsSaving && ProfileValidator.ValidateName(Name) == null && ValidationError == null;

    /// <summary>An empty profile.</summary>
    public void OpenNew()
    {
        _editing = null;
        _cloneSource = null;
        Fill(new DownloadProfile
        {
            Name = string.Empty,
            VideoQuality = "best",
            Format = "mp4",
            AudioFormat = "mp3",
            AudioQuality = "192",
            EmbedMetadata = true
        });
        Title = "New profile";
        Show("new");
    }

    /// <summary>A new profile with the settings of <paramref name="source"/>, named "… copy".</summary>
    public void OpenClone(DownloadProfile source)
    {
        _editing = null;
        _cloneSource = source;
        Fill(source);
        Name = $"{source.Name} copy";
        Title = $"Clone {source.Name}";
        Show($"clone of {source.Name} ({source.Id})");
    }

    /// <summary>Changes a user's own profile.</summary>
    public void OpenEdit(DownloadProfile profile)
    {
        _editing = profile;
        _cloneSource = null;
        Fill(profile);
        Title = $"Edit {profile.Name}";
        Show($"edit of {profile.Name} ({profile.Id})");
    }

    private void Show(string what)
    {
        ErrorMessage = null;
        IsOpen = true;
        _logger.LogInformation("Profile editor opened: {What}", what);
    }

    private void Fill(DownloadProfile profile)
    {
        Name = profile.Name;
        Description = profile.Description;
        VideoQuality = string.IsNullOrWhiteSpace(profile.VideoQuality) ? "best" : profile.VideoQuality.TrimEnd('p', 'P');
        Container = string.IsNullOrWhiteSpace(profile.Format) ? "mp4" : profile.Format;
        AudioOnly = profile.AudioOnly;
        AudioFormat = string.IsNullOrWhiteSpace(profile.AudioFormat) ? "best" : profile.AudioFormat;
        AudioQuality = string.IsNullOrWhiteSpace(profile.AudioQuality) ? "best" : profile.AudioQuality;
        EmbedThumbnail = profile.EmbedThumbnail;
        EmbedMetadata = profile.EmbedMetadata;
        OutputTemplate = profile.OutputTemplate;
        CustomArguments = profile.CustomArguments;
    }

    [RelayCommand]
    private void Cancel()
    {
        _logger.LogInformation("Profile editor closed without saving: {Title}", Title);
        IsOpen = false;
        ErrorMessage = null;
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        IsSaving = true;
        ErrorMessage = null;
        try
        {
            var profile = _editing != null ? Copy(_editing)
                : _cloneSource != null ? Copy(_cloneSource, asNew: true)
                : new DownloadProfile { Name = Name.Trim() };
            profile.Name = Name.Trim();
            profile.Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim();
            profile.VideoQuality = VideoQuality;
            profile.Format = Container;
            profile.AudioOnly = AudioOnly;
            profile.AudioFormat = AudioFormat;
            profile.AudioQuality = AudioQuality;
            profile.EmbedThumbnail = EmbedThumbnail;
            profile.EmbedMetadata = EmbedMetadata;
            profile.OutputTemplate = string.IsNullOrWhiteSpace(OutputTemplate) ? null : OutputTemplate.Trim();
            profile.CustomArguments = string.IsNullOrWhiteSpace(CustomArguments) ? null : CustomArguments.Trim();

            DownloadProfile saved;
            if (_editing == null)
            {
                saved = await _profiles.CreateProfileAsync(profile);
                _logger.LogInformation("Profile created: ProfileId={ProfileId}, Name={ProfileName}, Settings={Settings}",
                    saved.Id, saved.Name, saved.GetDescription());
            }
            else
            {
                profile.UpdatedAt = DateTime.UtcNow;
                saved = await _profiles.UpdateProfileAsync(profile);
                _logger.LogInformation("Profile saved: ProfileId={ProfileId}, Name={ProfileName}, Settings={Settings}",
                    saved.Id, saved.Name, saved.GetDescription());
            }

            IsOpen = false;
            if (OnSavedAsync != null)
                await OnSavedAsync(saved);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            ErrorMessage = ex.Message;
            _logger.LogWarning("Profile '{ProfileName}' was not saved: {Error}", Name, ex.Message);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"The profile could not be saved: {ex.Message}";
            _logger.LogError(ex, "Saving profile '{ProfileName}' failed", Name);
        }
        finally
        {
            IsSaving = false;
        }
    }

    /// <summary>The saved values this dialog does not show; <paramref name="asNew"/> makes a new user profile.</summary>
    private static DownloadProfile Copy(DownloadProfile profile, bool asNew = false) => new()
    {
        Id = asNew ? 0 : profile.Id,
        Name = profile.Name,
        IsBuiltIn = !asNew && profile.IsBuiltIn,
        IsDefault = !asNew && profile.IsDefault,
        CreatedAt = asNew ? DateTime.UtcNow : profile.CreatedAt,
        EmbedSubtitles = profile.EmbedSubtitles,
        SubtitleLanguages = profile.SubtitleLanguages,
        IncludeAutoGeneratedSubtitles = profile.IncludeAutoGeneratedSubtitles,
        DownloadAllSubtitles = profile.DownloadAllSubtitles
    };
}
