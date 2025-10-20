using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Models.Import;
using Microsoft.Extensions.Logging;

namespace MakeItOffline.Avalonia.Services.Import;

/// <summary>
/// Service for importing Tartube database exports (recursive db_dict format)
/// </summary>
public class TartubeImportService : ITartubeImportService
{
    private readonly MakeItOfflineDbContext _dbContext;
    private readonly IChannelRepository _channelRepository;
    private readonly IPlaylistRepository _playlistRepository;
    private readonly IVideoRepository _videoRepository;
    private readonly TartubeDataMapper _mapper;
    private readonly ILogger<TartubeImportService>? _logger;

    public TartubeImportService(
        MakeItOfflineDbContext dbContext,
        IChannelRepository channelRepository,
        IPlaylistRepository playlistRepository,
        IVideoRepository videoRepository,
        TartubeDataMapper mapper,
        ILogger<TartubeImportService>? logger = null)
    {
        _dbContext = dbContext;
        _channelRepository = channelRepository;
        _playlistRepository = playlistRepository;
        _videoRepository = videoRepository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<ImportResult<TartubeExportData>> LoadExportAsync(string filePath)
    {
        try
        {
            _logger?.LogInformation("Loading Tartube export from {FilePath}", filePath);

            if (!File.Exists(filePath))
            {
                return new ImportResult<TartubeExportData>
                {
                    Success = false,
                    ErrorMessage = $"File not found: {filePath}"
                };
            }

            // Offload CPU-intensive JSON deserialization to background thread
            var export = await Task.Run(async () =>
            {
                var jsonContent = await File.ReadAllTextAsync(filePath).ConfigureAwait(false);
                return JsonSerializer.Deserialize<TartubeExport>(jsonContent, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    AllowTrailingCommas = true
                });
            }).ConfigureAwait(false);

            if (export == null)
            {
                return new ImportResult<TartubeExportData>
                {
                    Success = false,
                    ErrorMessage = "Failed to parse JSON file"
                };
            }

            _logger?.LogInformation("Successfully loaded Tartube export (version {Version})", export.ScriptVersion);

            return new ImportResult<TartubeExportData>
            {
                Success = true,
                Data = new TartubeExportData { Export = export }
            };
        }
        catch (JsonException ex)
        {
            _logger?.LogError(ex, "Invalid JSON format");
            return new ImportResult<TartubeExportData>
            {
                Success = false,
                ErrorMessage = $"Invalid JSON format: {ex.Message}"
            };
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error loading file");
            return new ImportResult<TartubeExportData>
            {
                Success = false,
                ErrorMessage = $"Error loading file: {ex.Message}"
            };
        }
    }

    public async Task<ValidationResult> ValidateAsync(TartubeExportData data)
    {
        var result = new ValidationResult { IsValid = true };

        // Validate version
        if (data.Export.ScriptName != "tartube")
        {
            result.Warnings.Add($"Unknown script name: {data.Export.ScriptName}. Expected 'tartube'");
        }

        // Offload CPU-intensive tree traversal to background thread to avoid blocking UI
        var (missingUrlCount, invalidUrlCount) = await Task.Run(() =>
            CountValidationIssues(data.Export.DbDict)
        ).ConfigureAwait(false);

        // Add summary warnings instead of individual item warnings (performance optimization)
        if (missingUrlCount > 0)
        {
            result.Warnings.Add($"{missingUrlCount} videos/channels/playlists have no URL and will be skipped during import");
        }
        if (invalidUrlCount > 0)
        {
            result.Warnings.Add($"{invalidUrlCount} items have invalid URLs and may fail during import");
        }

        return result;
    }

    /// <summary>
    /// Lightweight validation that just counts issues instead of creating individual warning messages
    /// This is much faster than creating thousands of warning strings
    /// Runs synchronously on background thread (called via Task.Run)
    /// </summary>
    private (int missingUrlCount, int invalidUrlCount) CountValidationIssues(Dictionary<string, TartubeMediaObject>? dbDict)
    {
        if (dbDict == null) return (0, 0);

        int missingUrlCount = 0;
        int invalidUrlCount = 0;

        foreach (var kvp in dbDict)
        {
            var obj = kvp.Value;

            // Count validation issues (don't create warning strings - performance optimization)
            if (obj.IsVideo || obj.IsChannel || obj.IsPlaylist)
            {
                if (string.IsNullOrWhiteSpace(obj.Source))
                {
                    missingUrlCount++;
                }
                else if (!_mapper.IsValidUrl(obj.Source))
                {
                    invalidUrlCount++;
                }
            }

            // Recursively count children
            if (obj.DbDict != null && obj.DbDict.Count > 0)
            {
                var (childMissing, childInvalid) = CountValidationIssues(obj.DbDict);
                missingUrlCount += childMissing;
                invalidUrlCount += childInvalid;
            }
        }

        return (missingUrlCount, invalidUrlCount);
    }

    public async Task<ImportStatistics> GetStatisticsAsync(TartubeExportData data, ImportOptions options)
    {
        var stats = new ImportStatistics();

        // Offload CPU-intensive tree traversal to background thread to avoid blocking UI
        await Task.Run(() => CountMediaObjects(data.Export.DbDict, options, stats)).ConfigureAwait(false);

        _logger?.LogInformation("Preview: {Videos} videos, {Channels} channels, {Playlists} playlists",
            stats.TotalVideos, stats.TotalChannels, stats.TotalPlaylists);

        return stats;
    }

    /// <summary>
    /// Recursively count all media objects - runs synchronously on background thread (called via Task.Run)
    /// </summary>
    private void CountMediaObjects(Dictionary<string, TartubeMediaObject>? dbDict, ImportOptions options, ImportStatistics stats)
    {
        if (dbDict == null) return;

        foreach (var kvp in dbDict)
        {
            var obj = kvp.Value;

            if (obj.IsVideo && options.ImportVideos)
            {
                stats.TotalVideos++;

                // Check if file exists
                if (obj.DlFlag == true && !string.IsNullOrEmpty(options.TartubeDownloadsPath))
                {
                    var filePath = _mapper.ConstructFilePath(options.TartubeDownloadsPath, obj);
                    if (!string.IsNullOrEmpty(filePath) && File.Exists(filePath))
                    {
                        stats.FilesFound++;
                    }
                    else
                    {
                        stats.FilesMissing++;
                    }
                }
            }
            else if (obj.IsChannel)
            {
                stats.TotalChannels++;
            }
            else if (obj.IsPlaylist && options.ImportPlaylists)
            {
                stats.TotalPlaylists++;
            }

            // Recursively count children
            if (obj.DbDict != null && obj.DbDict.Count > 0)
            {
                CountMediaObjects(obj.DbDict, options, stats);
            }
        }
    }

    public async Task<ImportResult<ImportStatistics>> ImportAsync(
        TartubeExportData data,
        ImportOptions options,
        IProgress<ImportProgress>? progress = null)
    {
        var stopwatch = Stopwatch.StartNew();
        var stats = new ImportStatistics();
        var idMapping = new TartubeIdMapping();

        _logger?.LogInformation("Starting Tartube import - incremental commit mode");

        // NO TRANSACTION - commit each item immediately for incremental progress
        try
        {
            // Phase 1: First pass - collect all objects by type
            progress?.Report(new ImportProgress
            {
                Phase = ImportPhase.Loading,
                Current = 0,
                Total = 1,
                Message = "Analyzing import structure..."
            });

            var allChannels = new List<TartubeMediaObject>();
            var allPlaylists = new List<TartubeMediaObject>();
            var allVideos = new List<(TartubeMediaObject Video, TartubeMediaObject? Parent)>();

            // Offload CPU-intensive tree collection to background thread to avoid blocking UI
            await Task.Run(() => CollectMediaObjects(data.Export.DbDict, allChannels, allPlaylists, allVideos, null)).ConfigureAwait(false);

            stats.TotalChannels = allChannels.Count;
            stats.TotalPlaylists = options.ImportPlaylists ? allPlaylists.Count : 0;
            stats.TotalVideos = options.ImportVideos ? allVideos.Count : 0;

            _logger?.LogInformation("Found {Channels} channels, {Playlists} playlists, {Videos} videos",
                stats.TotalChannels, stats.TotalPlaylists, stats.TotalVideos);

            // Phase 2: Import Channels
            progress?.Report(new ImportProgress
            {
                Phase = ImportPhase.ImportingChannels,
                Current = 0,
                Total = stats.TotalChannels,
                Message = "Importing channels..."
            });

            await ImportChannelsAsync(allChannels, options, stats, idMapping, progress);

            // Phase 3: Import Playlists
            if (options.ImportPlaylists)
            {
                progress?.Report(new ImportProgress
                {
                    Phase = ImportPhase.ImportingPlaylists,
                    Current = 0,
                    Total = stats.TotalPlaylists,
                    Message = "Importing playlists..."
                });

                await ImportPlaylistsAsync(allPlaylists, options, stats, idMapping, progress);
            }

            // Phase 4: Import Videos
            if (options.ImportVideos)
            {
                progress?.Report(new ImportProgress
                {
                    Phase = ImportPhase.ImportingVideos,
                    Current = 0,
                    Total = stats.TotalVideos,
                    Message = "Importing videos..."
                });

                await ImportVideosAsync(allVideos, options, stats, idMapping, progress);
            }

            // No transaction commit needed - each item commits immediately
            stopwatch.Stop();
            stats.Duration = stopwatch.Elapsed;

            _logger?.LogInformation("Import completed: {Summary}", GetStatisticsSummary(stats));

            progress?.Report(new ImportProgress
            {
                Phase = ImportPhase.Complete,
                Current = stats.TotalImported,
                Total = stats.TotalChannels + stats.TotalPlaylists + stats.TotalVideos,
                Message = "Import complete!"
            });

            return new ImportResult<ImportStatistics>
            {
                Success = true,
                Data = stats
            };
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Import failed");

            // No rollback needed - already committed items remain in database
            stopwatch.Stop();
            stats.Duration = stopwatch.Elapsed;

            return new ImportResult<ImportStatistics>
            {
                Success = false,
                ErrorMessage = $"Import failed: {ex.Message}",
                Data = stats
            };
        }
    }

    /// <summary>
    /// Recursively collect all media objects into flat lists by type
    /// Tracks parent context for videos to enable detailed logging
    /// Runs synchronously on background thread (called via Task.Run)
    /// </summary>
    private void CollectMediaObjects(
        Dictionary<string, TartubeMediaObject>? dbDict,
        List<TartubeMediaObject> channels,
        List<TartubeMediaObject> playlists,
        List<(TartubeMediaObject Video, TartubeMediaObject? Parent)> videos,
        TartubeMediaObject? parent)
    {
        if (dbDict == null) return;

        foreach (var kvp in dbDict)
        {
            var obj = kvp.Value;

            if (obj.IsChannel)
                channels.Add(obj);
            else if (obj.IsPlaylist)
                playlists.Add(obj);
            else if (obj.IsVideo)
                videos.Add((obj, parent));

            // Recursively process children (use current object as parent if it's a container)
            if (obj.DbDict != null && obj.DbDict.Count > 0)
            {
                var nextParent = obj.IsContainer ? obj : parent;
                CollectMediaObjects(obj.DbDict, channels, playlists, videos, nextParent);
            }
        }
    }

    private async Task ImportChannelsAsync(
        List<TartubeMediaObject> channels,
        ImportOptions options,
        ImportStatistics stats,
        TartubeIdMapping idMapping,
        IProgress<ImportProgress>? progress)
    {
        int current = 0;

        foreach (var tartubeChannel in channels)
        {
            current++;
            progress?.Report(new ImportProgress
            {
                Phase = ImportPhase.ImportingChannels,
                Current = current,
                Total = stats.TotalChannels,
                Message = $"Importing channel: {tartubeChannel.Nickname ?? tartubeChannel.Name}"
            });

            try
            {
                if (string.IsNullOrWhiteSpace(tartubeChannel.Source))
                {
                    stats.SkippedChannels++;
                    _logger?.LogWarning(
                        "Skipping channel {ChannelId} ({ChannelName}): No URL available",
                        tartubeChannel.DbId,
                        tartubeChannel.Nickname ?? tartubeChannel.Name);
                    continue;
                }

                // Check for duplicates
                var existing = await _channelRepository.GetByUrlAsync(tartubeChannel.Source);
                if (existing != null)
                {
                    if (options.SkipDuplicates)
                    {
                        stats.SkippedChannels++;
                        idMapping.AddChannelMapping(tartubeChannel.DbId, existing.Id);
                        _logger?.LogDebug("Skipping duplicate channel: {Name}", tartubeChannel.Name);
                        continue;
                    }
                }

                // Map and add channel
                var channel = _mapper.MapChannel(tartubeChannel);
                if (options.MarkChannelsAsSubscribed)
                {
                    channel.IsSubscribed = true;
                }
                if (!options.PreserveAutoDownloadSettings)
                {
                    channel.AutoDownload = false;
                }

                var addedChannel = await _channelRepository.AddAsync(channel);
                idMapping.AddChannelMapping(tartubeChannel.DbId, addedChannel.Id);
                stats.ImportedChannels++;

                _logger?.LogDebug("Imported channel: {Name} (ID: {Id})", channel.Name, addedChannel.Id);
            }
            catch (Exception ex)
            {
                stats.FailedChannels++;
                stats.Errors.Add($"Failed to import channel {tartubeChannel.DbId}: {ex.Message}");
                _logger?.LogError(ex, "Failed to import channel {Name}", tartubeChannel.Name);
            }
        }
    }

    private async Task ImportPlaylistsAsync(
        List<TartubeMediaObject> playlists,
        ImportOptions options,
        ImportStatistics stats,
        TartubeIdMapping idMapping,
        IProgress<ImportProgress>? progress)
    {
        int current = 0;

        foreach (var tartubePlaylist in playlists)
        {
            current++;
            progress?.Report(new ImportProgress
            {
                Phase = ImportPhase.ImportingPlaylists,
                Current = current,
                Total = stats.TotalPlaylists,
                Message = $"Importing playlist: {tartubePlaylist.Nickname ?? tartubePlaylist.Name}"
            });

            try
            {
                if (string.IsNullOrWhiteSpace(tartubePlaylist.Source))
                {
                    stats.SkippedPlaylists++;
                    _logger?.LogWarning(
                        "Skipping playlist {PlaylistId} ({PlaylistName}): No URL available",
                        tartubePlaylist.DbId,
                        tartubePlaylist.Nickname ?? tartubePlaylist.Name);
                    continue;
                }

                // Check for duplicates
                var existing = await _playlistRepository.GetByUrlAsync(tartubePlaylist.Source);
                if (existing != null)
                {
                    if (options.SkipDuplicates)
                    {
                        stats.SkippedPlaylists++;
                        idMapping.AddPlaylistMapping(tartubePlaylist.DbId, existing.Id);
                        _logger?.LogDebug("Skipping duplicate playlist: {Name}", tartubePlaylist.Name);
                        continue;
                    }
                }

                // Map playlist
                var playlist = _mapper.MapPlaylist(tartubePlaylist);

                if (!options.PreserveAutoDownloadSettings)
                {
                    playlist.AutoDownload = false;
                }

                var addedPlaylist = await _playlistRepository.AddAsync(playlist);
                idMapping.AddPlaylistMapping(tartubePlaylist.DbId, addedPlaylist.Id);
                stats.ImportedPlaylists++;

                _logger?.LogDebug("Imported playlist: {Name} (ID: {Id})", playlist.Name, addedPlaylist.Id);
            }
            catch (Exception ex)
            {
                stats.FailedPlaylists++;
                stats.Errors.Add($"Failed to import playlist {tartubePlaylist.DbId}: {ex.Message}");
                _logger?.LogError(ex, "Failed to import playlist {Name}", tartubePlaylist.Name);
            }
        }
    }

    private async Task ImportVideosAsync(
        List<(TartubeMediaObject Video, TartubeMediaObject? Parent)> videos,
        ImportOptions options,
        ImportStatistics stats,
        TartubeIdMapping idMapping,
        IProgress<ImportProgress>? progress)
    {
        int current = 0;

        foreach (var (tartubeVideo, parent) in videos)
        {
            current++;

            if (current % 100 == 0 || current == stats.TotalVideos)
            {
                progress?.Report(new ImportProgress
                {
                    Phase = ImportPhase.ImportingVideos,
                    Current = current,
                    Total = stats.TotalVideos,
                    Message = $"Importing videos... ({current}/{stats.TotalVideos})"
                });
            }

            try
            {
                if (string.IsNullOrWhiteSpace(tartubeVideo.Source))
                {
                    stats.SkippedVideos++;

                    // Log with parent context for detailed Splunk tracking
                    if (parent != null)
                    {
                        _logger?.LogWarning(
                            "Skipping video {VideoId} ({VideoName}) from {ParentType} {ParentId} ({ParentName}): No URL available",
                            tartubeVideo.DbId,
                            tartubeVideo.Name,
                            parent.Type,
                            parent.DbId,
                            parent.Nickname ?? parent.Name);
                    }
                    else
                    {
                        _logger?.LogWarning(
                            "Skipping video {VideoId} ({VideoName}): No URL available (no parent container)",
                            tartubeVideo.DbId,
                            tartubeVideo.Name);
                    }
                    continue;
                }

                // Check for duplicates
                var existing = await _videoRepository.GetByUrlAsync(tartubeVideo.Source);
                if (existing != null)
                {
                    if (options.SkipDuplicates)
                    {
                        stats.SkippedVideos++;
                        _logger?.LogDebug("Skipping duplicate video: {Name}", tartubeVideo.Name);
                        continue;
                    }
                }

                // Map video with parent context for relative path construction and channel/playlist linking
                var video = _mapper.MapVideo(tartubeVideo, options.TartubeDownloadsPath, parent, idMapping);

                var addedVideo = await _videoRepository.AddAsync(video);

                // Track file statistics and log every video import
                if (video.Status == DownloadStatus.Complete)
                {
                    stats.FilesFound++;

                    // Log successful file match with parent context
                    if (parent != null)
                    {
                        _logger?.LogInformation(
                            "Video imported WITH file: VideoId={VideoId}, Title=\"{Title}\", FilePath=\"{Path}\", ParentType={ParentType}, ParentName=\"{ParentName}\"",
                            addedVideo.Id,
                            video.Title,
                            video.FilePath,
                            parent.Type,
                            parent.Nickname ?? parent.Name);
                    }
                    else
                    {
                        _logger?.LogInformation(
                            "Video imported WITH file: VideoId={VideoId}, Title=\"{Title}\", FilePath=\"{Path}\"",
                            addedVideo.Id,
                            video.Title,
                            video.FilePath);
                    }
                }
                else if (tartubeVideo.DlFlag == true)
                {
                    stats.FilesMissing++;

                    // Log missing file with parent context
                    if (parent != null)
                    {
                        _logger?.LogWarning(
                            "Video imported WITHOUT file: VideoId={VideoId}, Title=\"{Title}\", TartubeId={TartubeId}, ParentType={ParentType}, ParentName=\"{ParentName}\"",
                            addedVideo.Id,
                            video.Title,
                            tartubeVideo.DbId,
                            parent.Type,
                            parent.Nickname ?? parent.Name);
                    }
                    else
                    {
                        _logger?.LogWarning(
                            "Video imported WITHOUT file: VideoId={VideoId}, Title=\"{Title}\", TartubeId={TartubeId}\"",
                            addedVideo.Id,
                            video.Title,
                            tartubeVideo.DbId);
                    }
                }
                else
                {
                    // Log videos not marked as downloaded in Tartube
                    _logger?.LogDebug(
                        "Video imported (not downloaded in Tartube): VideoId={VideoId}, Title=\"{Title}\"",
                        addedVideo.Id,
                        video.Title);
                }

                stats.ImportedVideos++;

                if (current % 1000 == 0)
                {
                    _logger?.LogInformation("Import progress: {Count}/{Total} videos processed", current, stats.TotalVideos);
                }
            }
            catch (Exception ex)
            {
                stats.FailedVideos++;
                stats.Errors.Add($"Failed to import video {tartubeVideo.DbId}: {ex.Message}");
                _logger?.LogError(ex, "Failed to import video {Name}", tartubeVideo.Name);
            }
        }

        _logger?.LogInformation("Imported {Imported} videos, skipped {Skipped}, failed {Failed}",
            stats.ImportedVideos, stats.SkippedVideos, stats.FailedVideos);
    }

    public async Task<ImportResult<ImportStatistics>> ImportFromDirectoryAsync(
        string directoryPath,
        ImportOptions options,
        IProgress<ImportProgress>? progress = null)
    {
        var stopwatch = Stopwatch.StartNew();
        var stats = new ImportStatistics();

        _logger?.LogInformation("Starting memory-efficient directory import from: {Path}", directoryPath);

        try
        {
            if (!Directory.Exists(directoryPath))
            {
                return new ImportResult<ImportStatistics>
                {
                    Success = false,
                    ErrorMessage = $"Directory not found: {directoryPath}"
                };
            }

            // Get all JSON files
            var jsonFiles = Directory.GetFiles(directoryPath, "*.json")
                .Where(f => !Path.GetFileName(f).StartsWith("_"))  // Skip orphans file
                .ToArray();

            if (jsonFiles.Length == 0)
            {
                return new ImportResult<ImportStatistics>
                {
                    Success = false,
                    ErrorMessage = $"No JSON files found in directory: {directoryPath}"
                };
            }

            _logger?.LogInformation("Found {Count} channel files to import", jsonFiles.Length);

            // Process each channel file individually (memory efficient - only one channel in memory at a time)
            for (int i = 0; i < jsonFiles.Length; i++)
            {
                var filePath = jsonFiles[i];
                var fileName = Path.GetFileName(filePath);

                progress?.Report(new ImportProgress
                {
                    Phase = ImportPhase.Importing,
                    Current = i + 1,
                    Total = jsonFiles.Length,
                    Message = $"Importing channel file {i + 1}/{jsonFiles.Length}: {fileName}"
                });

                try
                {
                    _logger?.LogInformation("Processing channel file {Index}/{Total}: {File}",
                        i + 1, jsonFiles.Length, fileName);

                    // Load this channel file (only one channel in memory)
                    var channelResult = await LoadExportAsync(filePath);
                    if (!channelResult.Success || channelResult.Data == null)
                    {
                        _logger?.LogError("Failed to load channel file {File}: {Error}",
                            fileName, channelResult.ErrorMessage);
                        stats.Errors.Add($"Failed to load {fileName}: {channelResult.ErrorMessage}");
                        continue;
                    }

                    // Import this channel using existing ImportAsync method
                    var idMapping = new TartubeIdMapping();  // Fresh mapping for each channel
                    var channelData = channelResult.Data;

                    // Collect objects for this channel
                    var allChannels = new List<TartubeMediaObject>();
                    var allPlaylists = new List<TartubeMediaObject>();
                    var allVideos = new List<(TartubeMediaObject Video, TartubeMediaObject? Parent)>();

                    await Task.Run(() => CollectMediaObjects(
                        channelData.Export.DbDict,
                        allChannels,
                        allPlaylists,
                        allVideos,
                        null)).ConfigureAwait(false);

                    // Update totals
                    stats.TotalChannels += allChannels.Count;
                    stats.TotalPlaylists += options.ImportPlaylists ? allPlaylists.Count : 0;
                    stats.TotalVideos += options.ImportVideos ? allVideos.Count : 0;

                    // Import channel
                    if (allChannels.Count > 0)
                    {
                        await ImportChannelsAsync(allChannels, options, stats, idMapping, null);
                    }

                    // Import playlists
                    if (options.ImportPlaylists && allPlaylists.Count > 0)
                    {
                        await ImportPlaylistsAsync(allPlaylists, options, stats, idMapping, null);
                    }

                    // Import videos
                    if (options.ImportVideos && allVideos.Count > 0)
                    {
                        await ImportVideosAsync(allVideos, options, stats, idMapping, null);
                    }

                    // Free memory by clearing channel data
                    allChannels.Clear();
                    allPlaylists.Clear();
                    allVideos.Clear();

                    // Force garbage collection after each channel to reclaim memory
                    if (i % 10 == 0)  // Every 10 channels
                    {
                        GC.Collect();
                        GC.WaitForPendingFinalizers();
                    }

                    _logger?.LogInformation(
                        "Completed channel file {Index}/{Total}: {Channels} channels, {Playlists} playlists, {Videos} videos",
                        i + 1, jsonFiles.Length,
                        allChannels.Count, allPlaylists.Count, allVideos.Count);
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "Error processing channel file: {File}", fileName);
                    stats.Errors.Add($"Error processing {fileName}: {ex.Message}");
                }
            }

            stopwatch.Stop();
            stats.Duration = stopwatch.Elapsed;

            _logger?.LogInformation("Directory import completed: {Summary}", GetStatisticsSummary(stats));

            progress?.Report(new ImportProgress
            {
                Phase = ImportPhase.Complete,
                Current = jsonFiles.Length,
                Total = jsonFiles.Length,
                Message = "Import complete!"
            });

            return new ImportResult<ImportStatistics>
            {
                Success = true,
                Data = stats
            };
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Directory import failed");

            stopwatch.Stop();
            stats.Duration = stopwatch.Elapsed;

            return new ImportResult<ImportStatistics>
            {
                Success = false,
                ErrorMessage = $"Import failed: {ex.Message}",
                Data = stats
            };
        }
    }

    private string GetStatisticsSummary(ImportStatistics stats)
    {
        var totalImported = stats.ImportedChannels + stats.ImportedPlaylists + stats.ImportedVideos;
        var totalSkipped = stats.SkippedChannels + stats.SkippedPlaylists + stats.SkippedVideos;
        var totalFailed = stats.FailedChannels + stats.FailedPlaylists + stats.FailedVideos;

        return $"Imported: {totalImported} ({stats.ImportedChannels} channels, {stats.ImportedPlaylists} playlists, {stats.ImportedVideos} videos) | " +
               $"Skipped: {totalSkipped} | Failed: {totalFailed} | Duration: {stats.Duration.TotalSeconds:F1}s";
    }
}
