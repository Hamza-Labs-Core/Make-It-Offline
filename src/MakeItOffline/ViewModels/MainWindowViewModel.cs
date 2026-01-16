using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.Services.Import;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Views;

namespace MakeItOffline.Avalonia.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private DownloadService _downloadService;
    private readonly SettingsService _settingsService;
    private readonly IVideoRepository _videoRepository;
    private readonly MakeItOfflineDbContext _dbContext;
    private readonly LibraryViewModel _libraryViewModel;
    private readonly SubscriptionsViewModel _subscriptionsViewModel;
    private readonly QueueViewModel? _queueViewModel;
    private readonly ILoggerService _logger;

    [ObservableProperty]
    private string _title = "Make-It-Offline";

    [ObservableProperty]
    private ObservableCollection<DownloadItem> _downloadItems = new();

    [ObservableProperty]
    private ObservableCollection<DownloadItem> _activeDownloads = new();

    [ObservableProperty]
    private ObservableCollection<DownloadItem> _completedDownloads = new();

    [ObservableProperty]
    private DownloadItem? _selectedDownloadItem;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLibraryActive))]
    [NotifyPropertyChangedFor(nameof(IsQueueActive))]
    [NotifyPropertyChangedFor(nameof(IsSubscriptionsActive))]
    private string _currentView = "Downloads";

    [ObservableProperty]
    private object _currentContentViewModel;

    // Computed properties for tab highlighting
    public bool IsLibraryActive => CurrentView == "Library";
    public bool IsQueueActive => CurrentView == "Queue";
    public bool IsSubscriptionsActive => CurrentView == "Subscriptions";

    [ObservableProperty]
    private bool _isAddDownloadDialogOpen = false;

    [ObservableProperty]
    private bool _isSettingsWindowOpen = false;

    [ObservableProperty]
    private bool _isSettingsOverlayVisible = false;

    [ObservableProperty]
    private string _newDownloadUrl = string.Empty;

    [ObservableProperty]
    private bool _isSettingsSaveMessageVisible = false;

    [ObservableProperty]
    private string _settingsSaveMessage = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SubtitleLanguagesDisplay))]
    [NotifyPropertyChangedFor(nameof(BandwidthDisplay))]
    private AppSettings _settings = new();

    /// <summary>
    /// Display string for bandwidth limit
    /// </summary>
    public string BandwidthDisplay
    {
        get
        {
            if (Settings?.Bandwidth == null || !Settings.Bandwidth.LimitEnabled)
            {
                return "Unlimited";
            }

            var kbps = Settings.Bandwidth.LimitKbps;
            if (kbps >= 1024)
            {
                var mbps = kbps / 1024.0;
                return $"{mbps:F1} MB/s";
            }
            else
            {
                return $"{kbps:F1} KB/s";
            }
        }
    }

    /// <summary>
    /// Display string for subtitle languages
    /// </summary>
    public string SubtitleLanguagesDisplay
    {
        get
        {
            if (Settings?.Subtitle == null || !Settings.Subtitle.AutoDownload)
            {
                return "Disabled";
            }

            if (Settings.Subtitle.DownloadAllLanguages)
            {
                return "All available languages";
            }

            if (Settings.Subtitle.PreferredLanguages.Count == 0)
            {
                return "No languages selected";
            }

            var languageNames = new System.Collections.Generic.List<string>();
            foreach (var code in Settings.Subtitle.PreferredLanguages)
            {
                var lang = SubtitleLanguage.GetByCode(code);
                languageNames.Add(lang?.Name ?? code.ToUpperInvariant());
            }

            return string.Join(", ", languageNames);
        }
    }

    // Background import tracking
    [ObservableProperty]
    private bool _isBackgroundImportActive = false;

    [ObservableProperty]
    private double _importProgressPercent = 0;

    [ObservableProperty]
    private string _importProgressMessage = string.Empty;

    private ImportWizardView? _importWizardWindow;
    private readonly BackgroundImportService _backgroundImportService;
    private readonly BackgroundJobService _backgroundJobService;

    [ObservableProperty]
    private StatusBarViewModel _statusBarViewModel;

    public MainWindowViewModel()
    {
        // Initialize logger
        _logger = LoggerService.ForContext<MainWindowViewModel>();

        // Initialize services
        _settingsService = new SettingsService();
        _dbContext = new MakeItOfflineDbContext();
        _videoRepository = new VideoRepository(_dbContext);

        // Initialize download service with default settings
        _downloadService = new DownloadService(Settings, _videoRepository, _logger);

        // Initialize library view model
        _libraryViewModel = new LibraryViewModel(_videoRepository, _dbContext);

        // Initialize subscriptions view model
        var channelRepo = new Data.Repositories.ChannelRepository(_dbContext);
        var playlistRepo = new Data.Repositories.PlaylistRepository(_dbContext);
        var subscriptionService = new Services.SubscriptionService(channelRepo, playlistRepo, _videoRepository, Settings);
        var pollingService = new Services.BackgroundPollingService(subscriptionService, Settings);
        _subscriptionsViewModel = new SubscriptionsViewModel(subscriptionService, pollingService);

        // Initialize queue view model (requires DownloadQueueManager)
        try
        {
            var queueRepo = new Data.Repositories.DownloadQueueRepository(_dbContext);
            var throttleService = new Services.DownloadThrottleService(Settings, _logger);
            var queueManager = new Services.DownloadQueueManager(queueRepo, _downloadService, _logger, throttleService, Settings);
            var batchImportService = new Services.BatchImportService(_logger);
            _queueViewModel = new QueueViewModel(queueManager, _logger, batchImportService);
            _logger.LogInformation("Queue management initialized successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize queue management. Queue view will not be available.");
            _queueViewModel = null;
        }

        // Initialize background import service
        var importService = new TartubeImportService(_dbContext, channelRepo, playlistRepo, _videoRepository, new TartubeDataMapper());
        var importCoordinator = new TartubeImportCoordinator(importService);
        _backgroundImportService = new BackgroundImportService(importCoordinator);

        // Subscribe to import completion events
        _backgroundImportService.ImportCompleted += OnImportCompleted;

        // Initialize background job service and status bar
        _backgroundJobService = new BackgroundJobService();
        _statusBarViewModel = _backgroundJobService.StatusBarViewModel;

        // Set default view to Library
        _currentContentViewModel = _libraryViewModel;
        _currentView = "Library";

        // Load settings asynchronously and recreate service
        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        await LoadSettingsAsync();
        RecreateDownloadService();
    }

    private async Task LoadSettingsAsync()
    {
        try
        {
            Settings = await _settingsService.LoadSettingsAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load settings");
            Settings = new AppSettings();
        }
    }

    private void RecreateDownloadService()
    {
        // Recreate download service with updated settings
        _downloadService = new DownloadService(Settings, _videoRepository, _logger);
    }

    [RelayCommand]
    private void ShowAddDownloadDialog()
    {
        IsAddDownloadDialogOpen = true;
        NewDownloadUrl = string.Empty;
    }

    [RelayCommand]
    private void CloseAddDownloadDialog()
    {
        IsAddDownloadDialogOpen = false;
    }

    [RelayCommand]
    private void AddDownload()
    {
        if (string.IsNullOrWhiteSpace(NewDownloadUrl))
            return;

        var downloadItem = new DownloadItem
        {
            Url = NewDownloadUrl,
            Title = "Fetching video info...",
            Status = DownloadStatus.Queued,
            ProgressInfo = "Fetching info..."
        };

        DownloadItems.Add(downloadItem);
        IsAddDownloadDialogOpen = false;
        NewDownloadUrl = string.Empty;

        // Start download process in background
        _ = Task.Run(async () =>
        {
            try
            {
                // Fetch video info first
                var videoInfo = await _downloadService.FetchVideoInfoAsync(downloadItem);

                if (videoInfo != null)
                {
                    // Start actual download
                    await _downloadService.DownloadVideoAsync(downloadItem);
                }
            }
            catch (Exception ex)
            {
                downloadItem.Status = DownloadStatus.Failed;
                downloadItem.ErrorMessage = ex.Message;
            }
        });
    }

    [RelayCommand]
    private void NavigateToDownloads()
    {
        CurrentView = "Downloads";
        CurrentContentViewModel = this;
    }

    [RelayCommand]
    private void NavigateToQueue()
    {
        if (_queueViewModel != null)
        {
            CurrentView = "Queue";
            CurrentContentViewModel = _queueViewModel;
        }
        else
        {
            _logger.LogWarning("Queue view not available");
        }
    }

    [RelayCommand]
    private void NavigateToLibrary()
    {
        CurrentView = "Library";
        CurrentContentViewModel = _libraryViewModel;
    }

    [RelayCommand]
    private void NavigateToSubscriptions()
    {
        CurrentView = "Subscriptions";
        CurrentContentViewModel = _subscriptionsViewModel;
    }

    [RelayCommand]
    private void NavigateToPlaylists()
    {
        CurrentView = "Playlists";
        CurrentContentViewModel = this; // TODO: Create PlaylistsViewModel
    }

    [RelayCommand]
    private void NavigateToChannels()
    {
        CurrentView = "Channels";
        CurrentContentViewModel = this; // TODO: Create ChannelsViewModel
    }

    [RelayCommand]
    private void NavigateToSettings()
    {
        IsSettingsOverlayVisible = true;
    }

    [RelayCommand]
    private void CloseSettingsOverlay()
    {
        IsSettingsOverlayVisible = false;
    }

    [RelayCommand]
    private async Task SaveSettings()
    {
        try
        {
            await _settingsService.SaveSettingsAsync(Settings);

            // Recreate download service with new settings
            RecreateDownloadService();

            _logger.LogInformation("Settings saved successfully. yt-dlp: {YtDlpPath}, FFmpeg: {FFmpegPath}, Download folder: {DownloadFolder}, Max concurrent: {MaxConcurrent}",
                Settings.YtDlpPath, Settings.FFmpegPath, Settings.DownloadFolder, Settings.MaxConcurrentDownloads);

            // Show success confirmation
            SettingsSaveMessage = "Settings saved successfully!";
            IsSettingsSaveMessageVisible = true;

            // Auto-hide after 3 seconds
            _ = Task.Run(async () =>
            {
                await Task.Delay(3000);
                IsSettingsSaveMessageVisible = false;
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save settings");

            // Show error message
            SettingsSaveMessage = "Failed to save settings. Check logs for details.";
            IsSettingsSaveMessageVisible = true;

            _ = Task.Run(async () =>
            {
                await Task.Delay(5000);
                IsSettingsSaveMessageVisible = false;
            });
        }
    }

    [RelayCommand]
    private async Task ResetSettings()
    {
        try
        {
            await _settingsService.ResetToDefaultsAsync();
            Settings = await _settingsService.LoadSettingsAsync();

            // Recreate download service with default settings
            RecreateDownloadService();

            _logger.LogInformation("Settings reset to defaults");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to reset settings");
        }
    }

    [RelayCommand]
    private void CancelDownload(DownloadItem? item)
    {
        if (item != null)
        {
            item.Status = DownloadStatus.Cancelled;
            item.ProgressInfo = "Cancelled";
        }
    }

    [RelayCommand]
    private void RetryDownload(DownloadItem? item)
    {
        if (item != null)
        {
            item.Status = DownloadStatus.Queued;
            item.Progress = 0;
            item.ProgressInfo = "Retrying...";

            // Restart download in background
            _ = Task.Run(async () =>
            {
                try
                {
                    await _downloadService.DownloadVideoAsync(item);
                }
                catch (Exception ex)
                {
                    item.Status = DownloadStatus.Failed;
                    item.ErrorMessage = ex.Message;
                }
            });
        }
    }

    [RelayCommand]
    private void RemoveDownload(DownloadItem? item)
    {
        if (item != null)
        {
            DownloadItems.Remove(item);
        }
    }

    [RelayCommand]
    private void ViewLogs()
    {
        try
        {
            var logPath = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Make-It-Offline", "logs");

            if (System.IO.Directory.Exists(logPath))
            {
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = logPath,
                    UseShellExecute = true
                };
                System.Diagnostics.Process.Start(psi);
                _logger.LogInformation("Opened log directory: {LogPath}", logPath);
            }
            else
            {
                _logger.LogWarning("Log directory not found at: {LogPath}", logPath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to open log directory");
        }
    }

    // ===== Background Import Management =====

    /// <summary>
    /// Store reference to import wizard window for reopening
    /// </summary>
    public void SetImportWizardWindow(ImportWizardView window)
    {
        _importWizardWindow = window;

        // Subscribe to background import service property changes
        _backgroundImportService.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(BackgroundImportService.IsImporting))
            {
                IsBackgroundImportActive = _backgroundImportService.IsImporting;
            }
            else if (e.PropertyName == nameof(BackgroundImportService.ProgressPercent))
            {
                ImportProgressPercent = _backgroundImportService.ProgressPercent;
            }
            else if (e.PropertyName == nameof(BackgroundImportService.ProgressMessage))
            {
                ImportProgressMessage = _backgroundImportService.ProgressMessage;
            }
        };
    }

    /// <summary>
    /// Get the background import service (for ImportWizardViewModel to use)
    /// </summary>
    public BackgroundImportService GetBackgroundImportService() => _backgroundImportService;

    /// <summary>
    /// Show/reopen the import wizard window
    /// </summary>
    [RelayCommand]
    private void ShowImportProgress()
    {
        if (_importWizardWindow != null)
        {
            _importWizardWindow.Show();
            _importWizardWindow.Activate();
            _logger.LogInformation("Reopened import wizard window");
        }
    }

    /// <summary>
    /// Hide import progress indicator (import continues in background)
    /// </summary>
    [RelayCommand]
    private void HideImportProgress()
    {
        IsBackgroundImportActive = false;
        _logger.LogInformation("Hidden import progress indicator");
    }

    /// <summary>
    /// Handle import completion event
    /// </summary>
    private void OnImportCompleted(object? sender, ImportCompletedEventArgs e)
    {
        _logger.LogInformation("Import completed event received. Success: {Success}", e.Result.Success);

        // Auto-hide progress indicator after 5 seconds on completion
        _ = Task.Run(async () =>
        {
            await Task.Delay(5000);
            IsBackgroundImportActive = false;
        });
    }

    /// <summary>
    /// Open the File Scanner window to match video files to database records
    /// </summary>
    [RelayCommand]
    private void ShowFileScanner()
    {
        var fileScannerWindow = new FileScannerView();

        // Subscribe to scan completed event to refresh library
        fileScannerWindow.ScanCompleted += async (sender, args) =>
        {
            _logger.LogInformation("File scan completed - refreshing library view");

            // Refresh the library view if it's currently displayed or initialized
            if (_libraryViewModel != null)
            {
                await _libraryViewModel.RefreshCommand.ExecuteAsync(null);
                _logger.LogInformation("Library view refreshed after file scan");
            }
        };

        fileScannerWindow.Show();
        _logger.LogInformation("Opened file scanner window");
    }
}
