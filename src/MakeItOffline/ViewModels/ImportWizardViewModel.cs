using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Services.Import;

namespace MakeItOffline.Avalonia.ViewModels;

/// <summary>
/// ViewModel for the Tartube Import Wizard
/// </summary>
public partial class ImportWizardViewModel : ViewModelBase
{
    private readonly MakeItOfflineDbContext _dbContext;
    private readonly ITartubeImportService _importService;

    [ObservableProperty]
    private int _currentStep = 1;

    [ObservableProperty]
    private string _selectedFilePath = string.Empty;

    [ObservableProperty]
    private string _tartubeDownloadsPath = string.Empty;

    [ObservableProperty]
    private bool _skipDuplicates = true;

    [ObservableProperty]
    private bool _markChannelsAsSubscribed = true;

    [ObservableProperty]
    private bool _preserveAutoDownloadSettings = false;

    [ObservableProperty]
    private bool _importPlaylists = true;

    [ObservableProperty]
    private bool _importVideos = true;

    [ObservableProperty]
    private ImportStatistics? _previewStatistics;

    [ObservableProperty]
    private ImportStatistics? _importResult;

    [ObservableProperty]
    private double _progressPercent;

    [ObservableProperty]
    private string _progressMessage = string.Empty;

    [ObservableProperty]
    private bool _isImporting;

    [ObservableProperty]
    private bool _importComplete;

    [ObservableProperty]
    private bool _importSuccessful;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private List<string> _warnings = new();

    [ObservableProperty]
    private List<string> _errors = new();

    // Step visibility
    public bool IsStep1 => CurrentStep == 1;
    public bool IsStep2 => CurrentStep == 2;
    public bool IsStep3 => CurrentStep == 3;
    public bool IsStep4 => CurrentStep == 4;

    // Navigation button visibility
    public bool CanGoBack => CurrentStep > 1 && !IsImporting && !ImportComplete;
    public bool CanGoNext => CurrentStep < 2 && !string.IsNullOrWhiteSpace(SelectedFilePath);
    public bool CanStartImport => CurrentStep == 2 && !IsImporting && PreviewStatistics != null;
    public bool CanClose => !IsImporting;

    public ImportWizardViewModel()
    {
        // Initialize services
        _dbContext = new MakeItOfflineDbContext();
        var channelRepository = new ChannelRepository(_dbContext);
        var playlistRepository = new PlaylistRepository(_dbContext);
        var videoRepository = new VideoRepository(_dbContext);
        var mapper = new TartubeDataMapper();

        _importService = new TartubeImportService(
            _dbContext,
            channelRepository,
            playlistRepository,
            videoRepository,
            mapper);

        // Set default Tartube downloads path based on OS
        TartubeDownloadsPath = GetDefaultTartubeDownloadsPath();
    }

    partial void OnCurrentStepChanged(int value)
    {
        OnPropertyChanged(nameof(IsStep1));
        OnPropertyChanged(nameof(IsStep2));
        OnPropertyChanged(nameof(IsStep3));
        OnPropertyChanged(nameof(IsStep4));
        OnPropertyChanged(nameof(CanGoBack));
        OnPropertyChanged(nameof(CanGoNext));
        OnPropertyChanged(nameof(CanStartImport));
    }

    partial void OnSelectedFilePathChanged(string value)
    {
        OnPropertyChanged(nameof(CanGoNext));
    }

    partial void OnIsImportingChanged(bool value)
    {
        OnPropertyChanged(nameof(CanGoBack));
        OnPropertyChanged(nameof(CanStartImport));
        OnPropertyChanged(nameof(CanClose));
    }

    [RelayCommand]
    private async Task SelectFileAsync()
    {
        // In a real implementation, this would open a file dialog
        // For now, this is a placeholder that will be called from the view
        await Task.CompletedTask;
    }

    public void SetSelectedFile(string filePath)
    {
        SelectedFilePath = filePath;
        ErrorMessage = string.Empty;
    }

    [RelayCommand]
    private async Task GoBackAsync()
    {
        if (CurrentStep > 1)
        {
            CurrentStep--;
        }
        await Task.CompletedTask;
    }

    [RelayCommand]
    private async Task GoNextAsync()
    {
        if (CurrentStep == 1 && !string.IsNullOrWhiteSpace(SelectedFilePath))
        {
            // Moving from Step 1 (File Selection) to Step 2 (Preview)
            await LoadPreviewStatisticsAsync();
            if (PreviewStatistics != null)
            {
                CurrentStep++;
            }
        }
        await Task.CompletedTask;
    }

    private async Task LoadPreviewStatisticsAsync()
    {
        try
        {
            ErrorMessage = string.Empty;

            // Load the export file
            var loadResult = await _importService.LoadExportAsync(SelectedFilePath);
            if (!loadResult.Success || loadResult.Data == null)
            {
                ErrorMessage = loadResult.ErrorMessage ?? "Failed to load export file";
                return;
            }

            // Validate the export
            var validation = await _importService.ValidateAsync(loadResult.Data);
            if (!validation.IsValid)
            {
                ErrorMessage = string.Join(Environment.NewLine, validation.Errors);
                Warnings = validation.Warnings;
                return;
            }

            Warnings = validation.Warnings;

            // Get preview statistics
            var options = CreateImportOptions();
            PreviewStatistics = await _importService.GetStatisticsAsync(loadResult.Data, options);
            OnPropertyChanged(nameof(CanStartImport));
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error loading file: {ex.Message}";
            PreviewStatistics = null;
        }
    }

    [RelayCommand]
    private async Task StartImportAsync()
    {
        if (IsImporting || PreviewStatistics == null)
            return;

        try
        {
            IsImporting = true;
            ImportComplete = false;
            ProgressPercent = 0;
            ProgressMessage = "Starting import...";
            CurrentStep = 3; // Move to progress step

            // Load the export file again
            var loadResult = await _importService.LoadExportAsync(SelectedFilePath);
            if (!loadResult.Success || loadResult.Data == null)
            {
                ErrorMessage = loadResult.ErrorMessage ?? "Failed to load export file";
                IsImporting = false;
                ImportSuccessful = false;
                CurrentStep = 4;
                ImportComplete = true;
                return;
            }

            // Create progress reporter
            var progress = new Progress<ImportProgress>(p =>
            {
                ProgressPercent = p.PercentComplete;
                ProgressMessage = p.Message ?? string.Empty;
            });

            // Execute import
            var options = CreateImportOptions();
            var result = await _importService.ImportAsync(loadResult.Data, options, progress);

            // Update results
            ImportSuccessful = result.Success;
            ImportResult = result.Data;
            ErrorMessage = result.ErrorMessage ?? string.Empty;
            Warnings = result.Data?.Warnings ?? new List<string>();
            Errors = result.Data?.Errors ?? new List<string>();

            // Move to results step
            CurrentStep = 4;
            ImportComplete = true;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Import failed: {ex.Message}";
            ImportSuccessful = false;
            CurrentStep = 4;
            ImportComplete = true;
        }
        finally
        {
            IsImporting = false;
        }
    }

    private ImportOptions CreateImportOptions()
    {
        return new ImportOptions
        {
            TartubeDownloadsPath = string.IsNullOrWhiteSpace(TartubeDownloadsPath) ? null : TartubeDownloadsPath,
            SkipDuplicates = SkipDuplicates,
            MarkChannelsAsSubscribed = MarkChannelsAsSubscribed,
            PreserveAutoDownloadSettings = PreserveAutoDownloadSettings,
            ImportPlaylists = ImportPlaylists,
            ImportVideos = ImportVideos
        };
    }

    private static string GetDefaultTartubeDownloadsPath()
    {
        if (OperatingSystem.IsWindows())
        {
            var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return Path.Combine(userProfile, "tartube", "downloads");
        }
        else if (OperatingSystem.IsLinux())
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return Path.Combine(home, ".local", "share", "tartube", "downloads");
        }
        else if (OperatingSystem.IsMacOS())
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return Path.Combine(home, "Library", "Application Support", "tartube", "downloads");
        }

        return string.Empty;
    }

    public void Close()
    {
        // Cleanup if needed
        _dbContext?.Dispose();
    }
}
