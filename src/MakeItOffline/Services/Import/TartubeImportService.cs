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

            var jsonContent = await File.ReadAllTextAsync(filePath);
            var export = JsonSerializer.Deserialize<TartubeExport>(jsonContent, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                AllowTrailingCommas = true
            });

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

        // Recursively validate all media objects
        await ValidateMediaObjectsAsync(data.Export.DbDict, result);

        return result;
    }

    private async Task ValidateMediaObjectsAsync(Dictionary<string, TartubeMediaObject>? dbDict, ValidationResult result)
    {
        if (dbDict == null) return;

        foreach (var kvp in dbDict)
        {
            var obj = kvp.Value;

            // Validate based on type
            if (obj.IsVideo)
            {
                if (string.IsNullOrWhiteSpace(obj.Source))
                {
                    result.Errors.Add($"Video {obj.DbId} ({obj.Name}) has no URL");
                    result.IsValid = false;
                }
                else if (!_mapper.IsValidUrl(obj.Source))
                {
                    result.Warnings.Add($"Video {obj.DbId} has invalid URL: {obj.Source}");
                }
            }
            else if (obj.IsChannel || obj.IsPlaylist)
            {
                if (string.IsNullOrWhiteSpace(obj.Source))
                {
                    result.Warnings.Add($"{obj.Type} {obj.DbId} ({obj.Name}) has no URL");
                }
                else if (!_mapper.IsValidUrl(obj.Source))
                {
                    result.Warnings.Add($"{obj.Type} {obj.DbId} has invalid URL: {obj.Source}");
                }
            }

            // Recursively validate children
            if (obj.DbDict != null && obj.DbDict.Count > 0)
            {
                await ValidateMediaObjectsAsync(obj.DbDict, result);
            }
        }
    }

    public async Task<ImportStatistics> GetStatisticsAsync(TartubeExportData data, ImportOptions options)
    {
        var stats = new ImportStatistics();

        // Recursively count all media objects
        await CountMediaObjectsAsync(data.Export.DbDict, options, stats);

        _logger?.LogInformation("Preview: {Videos} videos, {Channels} channels, {Playlists} playlists",
            stats.TotalVideos, stats.TotalChannels, stats.TotalPlaylists);

        return stats;
    }

    private async Task CountMediaObjectsAsync(Dictionary<string, TartubeMediaObject>? dbDict, ImportOptions options, ImportStatistics stats)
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
                await CountMediaObjectsAsync(obj.DbDict, options, stats);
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

        _logger?.LogInformation("Starting Tartube import");

        // Use database transaction for atomic import
        await using var transaction = await _dbContext.Database.BeginTransactionAsync();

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
            var allVideos = new List<TartubeMediaObject>();

            await CollectMediaObjectsAsync(data.Export.DbDict, allChannels, allPlaylists, allVideos);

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

            // Commit transaction if all imports succeeded
            await transaction.CommitAsync();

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

            // Rollback transaction on any error
            await transaction.RollbackAsync();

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
    /// </summary>
    private async Task CollectMediaObjectsAsync(
        Dictionary<string, TartubeMediaObject>? dbDict,
        List<TartubeMediaObject> channels,
        List<TartubeMediaObject> playlists,
        List<TartubeMediaObject> videos)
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
                videos.Add(obj);

            // Recursively process children
            if (obj.DbDict != null && obj.DbDict.Count > 0)
            {
                await CollectMediaObjectsAsync(obj.DbDict, channels, playlists, videos);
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
                    stats.FailedChannels++;
                    stats.Errors.Add($"Channel {tartubeChannel.DbId} has no URL");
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
                    stats.FailedPlaylists++;
                    stats.Errors.Add($"Playlist {tartubePlaylist.DbId} has no URL");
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
        List<TartubeMediaObject> videos,
        ImportOptions options,
        ImportStatistics stats,
        TartubeIdMapping idMapping,
        IProgress<ImportProgress>? progress)
    {
        int current = 0;

        foreach (var tartubeVideo in videos)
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
                    stats.FailedVideos++;
                    stats.Errors.Add($"Video {tartubeVideo.DbId} has no URL");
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

                // Map video
                var video = _mapper.MapVideo(tartubeVideo, options.TartubeDownloadsPath);

                var addedVideo = await _videoRepository.AddAsync(video);

                // Track file statistics
                if (video.Status == DownloadStatus.Complete)
                    stats.FilesFound++;
                else if (tartubeVideo.DlFlag == true)
                    stats.FilesMissing++;

                stats.ImportedVideos++;

                if (current % 100 == 0)
                {
                    _logger?.LogDebug("Imported {Count} videos so far...", current);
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

    private string GetStatisticsSummary(ImportStatistics stats)
    {
        var totalImported = stats.ImportedChannels + stats.ImportedPlaylists + stats.ImportedVideos;
        var totalSkipped = stats.SkippedChannels + stats.SkippedPlaylists + stats.SkippedVideos;
        var totalFailed = stats.FailedChannels + stats.FailedPlaylists + stats.FailedVideos;

        return $"Imported: {totalImported} ({stats.ImportedChannels} channels, {stats.ImportedPlaylists} playlists, {stats.ImportedVideos} videos) | " +
               $"Skipped: {totalSkipped} | Failed: {totalFailed} | Duration: {stats.Duration.TotalSeconds:F1}s";
    }
}
