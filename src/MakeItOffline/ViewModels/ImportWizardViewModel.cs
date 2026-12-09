using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Input.Platform;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Common;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Services.Import;
using Microsoft.Extensions.Logging;
using Serilog.Extensions.Logging;

namespace MakeItOffline.Avalonia.ViewModels;

/// <summary>
/// ViewModel for the Tartube Import Wizard
/// Uses TartubeImportCoordinator for seamless pickle/JSON import
/// </summary>
public partial class ImportWizardViewModel : ViewModelBase
{
    private readonly TartubeImportCoordinator _coordinator;
    private readonly ILogger<ImportWizardViewModel>? _logger;
    private BackgroundImportService? _backgroundImportService;

    // Event to request hiding the window
    public event EventHandler? RequestHideWindow;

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

    /// <summary>Keep Tartube's favourite, bookmark, waiting (watch later), archive and new marks.</summary>
    [ObservableProperty]
    private bool _importUserMarks = true;

    /// <summary>Tartube folders become library folders, with their channels, playlists and videos in them.</summary>
    [ObservableProperty]
    private bool _importFolders = true;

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

    [ObservableProperty]
    private bool _isLoadingFile;

    [ObservableProperty]
    private bool _isLoadingPreview;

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

    public ImportWizardViewModel(
        TartubeImportCoordinator? coordinator = null,
        ILogger<ImportWizardViewModel>? logger = null)
    {
        // Initialize services
        if (coordinator == null)
        {
            // Fallback for design-time or testing
            var factory = new SimpleDbContextFactory();
            var channelRepository = new ChannelRepository(factory);
            var playlistRepository = new PlaylistRepository(factory);
            var videoRepository = new VideoRepository(factory);
            var mapper = new TartubeDataMapper();

            // Create logger using Serilog's static Log instance wrapped for Microsoft.Extensions.Logging
            var loggerFactory = new SerilogLoggerFactory(Serilog.Log.Logger, dispose: false);
            var importServiceLogger = loggerFactory.CreateLogger<TartubeImportService>();

            // TartubeImportService still uses DbContext directly (not concurrent)
            var dbContext = factory.CreateDbContext();
            var importService = new TartubeImportService(
                dbContext,
                channelRepository,
                playlistRepository,
                videoRepository,
                mapper,
                importServiceLogger);

            _coordinator = new TartubeImportCoordinator(importService);
        }
        else
        {
            _coordinator = coordinator;
        }

        // Create logger for ViewModel if not provided
        if (logger == null)
        {
            var loggerFactory = new SerilogLoggerFactory(Serilog.Log.Logger, dispose: false);
            _logger = loggerFactory.CreateLogger<ImportWizardViewModel>();
        }
        else
        {
            _logger = logger;
        }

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
        // This is called from the view when user selects a file
        await Task.CompletedTask;
    }

    public void SetSelectedFile(string filePath)
    {
        SelectedFilePath = filePath;
        ErrorMessage = string.Empty;
        _logger?.LogInformation("User selected file: {FilePath}", filePath);
    }

    [RelayCommand]
    private async Task AutoDetectAsync()
    {
        try
        {
            _logger?.LogInformation("Auto-detecting Tartube database");

            var detectedPath = _coordinator.AutoDetectTartubeDatabase();
            if (detectedPath != null)
            {
                SelectedFilePath = detectedPath;
                ErrorMessage = string.Empty;
                _logger?.LogInformation("Auto-detected Tartube database at: {Path}", detectedPath);
            }
            else
            {
                ErrorMessage = "No Tartube database found in common locations.\n\n" +
                              "Common paths checked:\n" +
                              "• ~/tartube-data/tartube.db\n" +
                              "• ~/.tartube/tartube.db\n" +
                              "• ~/Documents/tartube-data/tartube.db";
                _logger?.LogInformation("Auto-detection failed - no database found");
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error during auto-detection: {ex.Message}";
            _logger?.LogError(ex, "Auto-detection error");
        }

        await Task.CompletedTask;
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
            // Show loading indicator immediately by moving to Step 2 first
            CurrentStep++;
            IsLoadingPreview = true;

            // Then load preview data
            await LoadPreviewStatisticsAsync();

            // If preview failed, go back to step 1
            if (PreviewStatistics == null)
            {
                CurrentStep--;
            }
        }
        await Task.CompletedTask;
    }

    private async Task LoadPreviewStatisticsAsync()
    {
        try
        {
            // IsLoadingPreview is set by GoNextAsync() before calling this method
            ErrorMessage = string.Empty;
            ProgressMessage = "Analyzing database structure...";

            _logger?.LogInformation("Loading preview for: {Path}", SelectedFilePath);

            // Update progress message for better UX
            await Task.Delay(100); // Allow UI to update
            ProgressMessage = "Converting database (if needed)...";

            var options = CreateImportOptions();
            var result = await _coordinator.GetPreviewAsync(SelectedFilePath, options);

            if (!result.Success || result.Data == null)
            {
                ErrorMessage = result.ErrorMessage ?? "Failed to load preview";
                _logger?.LogError("Preview failed: {Error}", ErrorMessage);
                PreviewStatistics = null;
                return;
            }

            ProgressMessage = "Validating data...";
            await Task.Delay(50); // Allow UI to update

            PreviewStatistics = result.Data;
            Warnings = result.Warnings;
            OnPropertyChanged(nameof(CanStartImport));

            _logger?.LogInformation(
                "Preview loaded: {Channels} channels, {Playlists} playlists, {Videos} videos",
                PreviewStatistics.TotalChannels,
                PreviewStatistics.TotalPlaylists,
                PreviewStatistics.TotalVideos);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error loading preview: {ex.Message}";
            _logger?.LogError(ex, "Preview error");
            PreviewStatistics = null;
        }
        finally
        {
            IsLoadingPreview = false;
            ProgressMessage = string.Empty;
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

            _logger?.LogInformation("Starting import for: {Path}", SelectedFilePath);

            // Create progress reporter for UI updates
            using var progress = new OperationProgress<ImportProgress>(p =>
            {
                ProgressPercent = p.PercentComplete;
                ProgressMessage = p.Message ?? GetPhaseMessage(p.Phase);

                _logger?.LogDebug(
                    "Import progress: {Phase} - {Percent}% - {Message}",
                    p.Phase,
                    p.PercentComplete,
                    p.Message);
            });

            // Execute import using background service if available, otherwise use coordinator directly
            var options = CreateImportOptions();
            ImportResult<ImportStatistics> result;

            if (_backgroundImportService != null)
            {
                // Use background service (allows hiding window)
                _logger?.LogInformation("Using background import service");
                result = await _backgroundImportService.StartImportAsync(SelectedFilePath, options, progress);
            }
            else
            {
                // Fallback to direct coordinator (for testing/design-time)
                _logger?.LogInformation("Using direct coordinator import");
                result = await _coordinator.ImportFromTartubeAsync(SelectedFilePath, options, progress);
            }

            // Update results
            ImportSuccessful = result.Success;
            ImportResult = result.Data;
            ErrorMessage = result.ErrorMessage ?? string.Empty;
            Warnings = result.Warnings;
            Errors = result.Data?.Errors ?? new List<string>();

            if (ImportSuccessful && ImportResult != null)
            {
                _logger?.LogInformation(
                    "Import completed successfully: {Summary}; marked videos: {Marks}",
                    GetImportSummary(),
                    ImportResult.MarkedVideosSummary);
            }
            else
            {
                _logger?.LogError("Import failed: {Error}", ErrorMessage);
            }

            // Move to results step
            CurrentStep = 4;
            ImportComplete = true;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Import failed: {ex.Message}";
            _logger?.LogError(ex, "Import exception");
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
            ImportVideos = ImportVideos,
            ImportUserMarks = ImportUserMarks,
            ImportFolders = ImportFolders
        };
    }

    private string GetPhaseMessage(ImportPhase phase)
    {
        return phase switch
        {
            ImportPhase.Loading => "Loading Tartube data...",
            ImportPhase.Validating => "Validating import data...",
            ImportPhase.ImportingChannels => "Importing channels...",
            ImportPhase.ImportingPlaylists => "Importing playlists...",
            ImportPhase.ImportingVideos => "Importing videos...",
            ImportPhase.CreatingRelationships => "Creating relationships...",
            ImportPhase.Complete => "Import complete!",
            _ => "Processing..."
        };
    }

    private string GetImportSummary()
    {
        if (ImportResult == null)
            return "No results";

        var customDestinations = ImportResult.TotalCustomDownloadFolders > 0
            ? $", {ImportResult.TotalCustomDownloadFolders} custom download folder{(ImportResult.TotalCustomDownloadFolders == 1 ? "" : "s")} ({ImportResult.ExternalDownloadFolders} external, {ImportResult.AlternativeDownloadFolders} alternative)"
            : string.Empty;

        return $"{ImportResult.TotalImported} items imported " +
               $"({ImportResult.ImportedChannels} channels, " +
               $"{ImportResult.ImportedPlaylists} playlists, " +
               $"{ImportResult.ImportedFolders} folders, " +
               $"{ImportResult.ImportedVideos} videos{customDestinations})";
    }

    private static string GetDefaultTartubeDownloadsPath()
    {
        var home = Services.AppPaths.HomeRoot;

        if (OperatingSystem.IsWindows())
        {
            return Path.Combine(home, "tartube-data", "downloads");
        }
        else if (OperatingSystem.IsLinux())
        {
            return Path.Combine(home, "tartube-data", "downloads");
        }
        else if (OperatingSystem.IsMacOS())
        {
            return Path.Combine(home, "tartube-data", "downloads");
        }

        return string.Empty;
    }

    [RelayCommand]
    private async Task CopyErrorAsync()
    {
        if (string.IsNullOrWhiteSpace(ErrorMessage))
            return;

        try
        {
            // Get clipboard from TopLevel (works across all Avalonia platforms)
            var topLevel = global::Avalonia.Application.Current?.ApplicationLifetime as global::Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime;
            var clipboard = topLevel?.MainWindow?.Clipboard;

            if (clipboard != null)
            {
                await clipboard.SetTextAsync(ErrorMessage);
                _logger?.LogInformation("Error message copied to clipboard ({Length} chars)", ErrorMessage.Length);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to copy error message to clipboard");
        }
    }

    /// <summary>
    /// Cleanup method called when the wizard is closed
    /// </summary>
    public void Close()
    {
        // Cleanup if needed (e.g., dispose coordinator, cancel operations)
        _logger?.LogInformation("Import wizard closed");
    }

    /// <summary>
    /// Set the background import service (called by MainWindow)
    /// </summary>
    public void SetBackgroundImportService(BackgroundImportService service)
    {
        _backgroundImportService = service;
        _logger?.LogInformation("Background import service connected to wizard");
    }

    /// <summary>
    /// Hide the import wizard window (import continues in background)
    /// </summary>
    [RelayCommand]
    private void HideWindow()
    {
        _logger?.LogInformation("Hiding import wizard window");
        RequestHideWindow?.Invoke(this, EventArgs.Empty);
    }
}
