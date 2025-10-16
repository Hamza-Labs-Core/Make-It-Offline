using CommunityToolkit.Mvvm.ComponentModel;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.ViewModels;

/// <summary>
/// ViewModel for displaying subtitle file information in translation UI
/// </summary>
public partial class SubtitleFileViewModel : ViewModelBase
{
    private readonly SubtitleFile _subtitleFile;

    /// <summary>
    /// Subtitle file ID
    /// </summary>
    public int Id => _subtitleFile.Id;

    /// <summary>
    /// Display name for the subtitle file
    /// </summary>
    [ObservableProperty]
    private string _fileName;

    /// <summary>
    /// Language code
    /// </summary>
    [ObservableProperty]
    private string _language;

    /// <summary>
    /// Language display name
    /// </summary>
    [ObservableProperty]
    private string _languageName;

    /// <summary>
    /// File size in bytes
    /// </summary>
    [ObservableProperty]
    private long _fileSize;

    /// <summary>
    /// Subtitle format (SRT, VTT, ASS)
    /// </summary>
    [ObservableProperty]
    private string _format;

    /// <summary>
    /// Whether this subtitle has been translated
    /// </summary>
    [ObservableProperty]
    private bool _isTranslated;

    /// <summary>
    /// Translation status
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsInProgress))]
    private TranslationStatus _status = TranslationStatus.Pending;

    /// <summary>
    /// Whether translation is in progress for this file
    /// </summary>
    public bool IsInProgress => Status == TranslationStatus.InProgress;

    /// <summary>
    /// Error message if translation failed
    /// </summary>
    [ObservableProperty]
    private string? _errorMessage;

    /// <summary>
    /// Progress percentage (0-100)
    /// </summary>
    [ObservableProperty]
    private double _progress;

    /// <summary>
    /// Number of entries in the subtitle
    /// </summary>
    [ObservableProperty]
    private int _entryCount;

    public SubtitleFileViewModel(SubtitleFile subtitleFile)
    {
        _subtitleFile = subtitleFile;
        _fileName = System.IO.Path.GetFileName(subtitleFile.FilePath);
        _language = subtitleFile.LanguageCode;
        _languageName = subtitleFile.LanguageName ?? subtitleFile.LanguageCode.ToUpperInvariant();
        _fileSize = subtitleFile.FileSizeBytes;
        _format = subtitleFile.Format.ToUpperInvariant();
        _entryCount = subtitleFile.EntryCount ?? 0;
    }

    /// <summary>
    /// Get the underlying subtitle file
    /// </summary>
    public SubtitleFile GetSubtitleFile() => _subtitleFile;

    /// <summary>
    /// Get formatted file size
    /// </summary>
    public string GetFormattedFileSize() => _subtitleFile.GetFormattedFileSize();
}

/// <summary>
/// Translation status for a subtitle file
/// </summary>
public enum TranslationStatus
{
    Pending,
    InProgress,
    Completed,
    Failed,
    Cancelled
}
