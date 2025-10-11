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

namespace MakeItOffline.Avalonia.Services.Import;

/// <summary>
/// Service for importing Tartube database exports
/// </summary>
public class TartubeImportService : ITartubeImportService
{
    private readonly MakeItOfflineDbContext _dbContext;
    private readonly IChannelRepository _channelRepository;
    private readonly IPlaylistRepository _playlistRepository;
    private readonly IVideoRepository _videoRepository;
    private readonly TartubeDataMapper _mapper;

    public TartubeImportService(
        MakeItOfflineDbContext dbContext,
        IChannelRepository channelRepository,
        IPlaylistRepository playlistRepository,
        IVideoRepository videoRepository,
        TartubeDataMapper mapper)
    {
        _dbContext = dbContext;
        _channelRepository = channelRepository;
        _playlistRepository = playlistRepository;
        _videoRepository = videoRepository;
        _mapper = mapper;
    }

    public async Task<ImportResult<TartubeExportData>> LoadExportAsync(string filePath)
    {
        try
        {
            if (!File.Exists(filePath))
            {
                return new ImportResult<TartubeExportData>
                {
                    Success = false,
                    ErrorMessage = $"File not found: {filePath}"
                };
            }

            var jsonContent = await File.ReadAllTextAsync(filePath);
            var export = JsonSerializer.Deserialize<TartubeExport>(jsonContent);

            if (export == null)
            {
                return new ImportResult<TartubeExportData>
                {
                    Success = false,
                    ErrorMessage = "Failed to parse JSON file"
                };
            }

            return new ImportResult<TartubeExportData>
            {
                Success = true,
                Data = new TartubeExportData { Export = export }
            };
        }
        catch (JsonException ex)
        {
            return new ImportResult<TartubeExportData>
            {
                Success = false,
                ErrorMessage = $"Invalid JSON format: {ex.Message}"
            };
        }
        catch (Exception ex)
        {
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
        if (data.Export.Version != "1.0")
        {
            result.Warnings.Add($"Unknown export version: {data.Export.Version}. Expected 1.0");
        }

        // Validate source
        if (data.Export.Source != "tartube")
        {
            result.Warnings.Add($"Unknown export source: {data.Export.Source}. Expected tartube");
        }

        // Validate channels
        foreach (var channel in data.Export.Channels)
        {
            if (string.IsNullOrWhiteSpace(channel.Url))
            {
                result.Errors.Add($"Channel {channel.Dbid} has no URL");
                result.IsValid = false;
            }
            else if (!_mapper.IsValidUrl(channel.Url))
            {
                result.Warnings.Add($"Channel {channel.Dbid} has invalid URL: {channel.Url}");
            }
        }

        // Validate playlists
        foreach (var playlist in data.Export.Playlists)
        {
            if (string.IsNullOrWhiteSpace(playlist.Url))
            {
                result.Errors.Add($"Playlist {playlist.Dbid} has no URL");
                result.IsValid = false;
            }
            else if (!_mapper.IsValidUrl(playlist.Url))
            {
                result.Warnings.Add($"Playlist {playlist.Dbid} has invalid URL: {playlist.Url}");
            }

            if (playlist.ChannelDbid.HasValue)
            {
                var channelExists = data.Export.Channels.Any(c => c.Dbid == playlist.ChannelDbid.Value);
                if (!channelExists)
                {
                    result.Warnings.Add($"Playlist {playlist.Dbid} references non-existent channel {playlist.ChannelDbid}");
                }
            }
        }

        // Validate videos
        foreach (var video in data.Export.Videos)
        {
            if (string.IsNullOrWhiteSpace(video.Url))
            {
                result.Errors.Add($"Video {video.Dbid} has no URL");
                result.IsValid = false;
            }
            else if (!_mapper.IsValidUrl(video.Url))
            {
                result.Warnings.Add($"Video {video.Dbid} has invalid URL: {video.Url}");
            }

            if (video.ChannelDbid.HasValue)
            {
                var channelExists = data.Export.Channels.Any(c => c.Dbid == video.ChannelDbid.Value);
                if (!channelExists)
                {
                    result.Warnings.Add($"Video {video.Dbid} references non-existent channel {video.ChannelDbid}");
                }
            }
        }

        return await Task.FromResult(result);
    }

    public async Task<ImportStatistics> GetStatisticsAsync(TartubeExportData data, ImportOptions options)
    {
        var stats = new ImportStatistics
        {
            TotalChannels = data.Export.Channels.Count,
            TotalPlaylists = options.ImportPlaylists ? data.Export.Playlists.Count : 0,
            TotalVideos = options.ImportVideos ? data.Export.Videos.Count : 0
        };

        // Count downloadable videos
        if (options.ImportVideos && !string.IsNullOrWhiteSpace(options.TartubeDownloadsPath))
        {
            int filesFound = 0;
            int filesMissing = 0;

            foreach (var video in data.Export.Videos.Where(v => v.IsDownloaded && !string.IsNullOrEmpty(v.FileName)))
            {
                var channel = data.Export.Channels.FirstOrDefault(c => c.Dbid == video.ChannelDbid);
                var channelName = channel?.Name;
                
                var filePath = Path.Combine(options.TartubeDownloadsPath, channelName ?? "", video.FileName!);
                
                if (File.Exists(filePath))
                    filesFound++;
                else
                    filesMissing++;
            }

            stats.FilesFound = filesFound;
            stats.FilesMissing = filesMissing;
        }

        return await Task.FromResult(stats);
    }

    public async Task<ImportResult<ImportStatistics>> ImportAsync(
        TartubeExportData data,
        ImportOptions options,
        IProgress<ImportProgress>? progress = null)
    {
        var stopwatch = Stopwatch.StartNew();
        var stats = new ImportStatistics
        {
            TotalChannels = data.Export.Channels.Count,
            TotalPlaylists = options.ImportPlaylists ? data.Export.Playlists.Count : 0,
            TotalVideos = options.ImportVideos ? data.Export.Videos.Count : 0
        };

        // Use database transaction for atomic import
        await using var transaction = await _dbContext.Database.BeginTransactionAsync();

        try
        {
            // Phase 1: Import Channels
            progress?.Report(new ImportProgress
            {
                Phase = ImportPhase.ImportingChannels,
                Current = 0,
                Total = stats.TotalChannels,
                Message = "Importing channels..."
            });

            var channelMapping = await ImportChannelsAsync(data.Export.Channels, options, stats, progress);

            // Phase 2: Import Playlists
            if (options.ImportPlaylists)
            {
                progress?.Report(new ImportProgress
                {
                    Phase = ImportPhase.ImportingPlaylists,
                    Current = 0,
                    Total = stats.TotalPlaylists,
                    Message = "Importing playlists..."
                });

                var playlistMapping = await ImportPlaylistsAsync(data.Export.Playlists, channelMapping, options, stats, progress);

                // Phase 3: Import Videos
                if (options.ImportVideos)
                {
                    progress?.Report(new ImportProgress
                    {
                        Phase = ImportPhase.ImportingVideos,
                        Current = 0,
                        Total = stats.TotalVideos,
                        Message = "Importing videos..."
                    });

                    await ImportVideosAsync(data, channelMapping, playlistMapping, options, stats, progress);
                }
            }

            // Commit transaction if all imports succeeded
            await transaction.CommitAsync();

            stopwatch.Stop();
            stats.Duration = stopwatch.Elapsed;

            progress?.Report(new ImportProgress
            {
                Phase = ImportPhase.Complete,
                Current = stats.TotalChannels + stats.TotalPlaylists + stats.TotalVideos,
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

    private async Task<Dictionary<int, int>> ImportChannelsAsync(
        List<TartubeChannel> channels,
        ImportOptions options,
        ImportStatistics stats,
        IProgress<ImportProgress>? progress)
    {
        var mapping = new Dictionary<int, int>(); // Tartube dbid → MIO Id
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
                if (string.IsNullOrWhiteSpace(tartubeChannel.Url))
                {
                    stats.FailedChannels++;
                    stats.Errors.Add($"Channel {tartubeChannel.Dbid} has no URL");
                    continue;
                }

                // Check for duplicates
                var existing = await _channelRepository.GetByUrlAsync(tartubeChannel.Url);
                if (existing != null)
                {
                    if (options.SkipDuplicates)
                    {
                        stats.SkippedChannels++;
                        mapping[tartubeChannel.Dbid] = existing.Id;
                        continue;
                    }
                    // Otherwise, we'd update - but for now, just skip
                    stats.SkippedChannels++;
                    mapping[tartubeChannel.Dbid] = existing.Id;
                    continue;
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
                mapping[tartubeChannel.Dbid] = addedChannel.Id;
                stats.ImportedChannels++;
            }
            catch (Exception ex)
            {
                stats.FailedChannels++;
                stats.Errors.Add($"Failed to import channel {tartubeChannel.Dbid}: {ex.Message}");
            }
        }

        return mapping;
    }

    private async Task<Dictionary<int, int>> ImportPlaylistsAsync(
        List<TartubePlaylist> playlists,
        Dictionary<int, int> channelMapping,
        ImportOptions options,
        ImportStatistics stats,
        IProgress<ImportProgress>? progress)
    {
        var mapping = new Dictionary<int, int>();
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
                if (string.IsNullOrWhiteSpace(tartubePlaylist.Url))
                {
                    stats.FailedPlaylists++;
                    stats.Errors.Add($"Playlist {tartubePlaylist.Dbid} has no URL");
                    continue;
                }

                // Check for duplicates
                var existing = await _playlistRepository.GetByUrlAsync(tartubePlaylist.Url);
                if (existing != null)
                {
                    if (options.SkipDuplicates)
                    {
                        stats.SkippedPlaylists++;
                        mapping[tartubePlaylist.Dbid] = existing.Id;
                        continue;
                    }
                    stats.SkippedPlaylists++;
                    mapping[tartubePlaylist.Dbid] = existing.Id;
                    continue;
                }

                // Map playlist
                var playlist = _mapper.MapPlaylist(tartubePlaylist);
                
                // Set channel relationship if exists
                if (tartubePlaylist.ChannelDbid.HasValue &&
                    channelMapping.TryGetValue(tartubePlaylist.ChannelDbid.Value, out int channelId))
                {
                    playlist.ChannelId = channelId;
                }

                if (!options.PreserveAutoDownloadSettings)
                {
                    playlist.AutoDownload = false;
                }

                var addedPlaylist = await _playlistRepository.AddAsync(playlist);
                mapping[tartubePlaylist.Dbid] = addedPlaylist.Id;
                stats.ImportedPlaylists++;
            }
            catch (Exception ex)
            {
                stats.FailedPlaylists++;
                stats.Errors.Add($"Failed to import playlist {tartubePlaylist.Dbid}: {ex.Message}");
            }
        }

        return mapping;
    }

    private async Task ImportVideosAsync(
        TartubeExportData data,
        Dictionary<int, int> channelMapping,
        Dictionary<int, int> playlistMapping,
        ImportOptions options,
        ImportStatistics stats,
        IProgress<ImportProgress>? progress)
    {
        int current = 0;

        foreach (var tartubeVideo in data.Export.Videos)
        {
            current++;
            
            if (current % 100 == 0)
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
                if (string.IsNullOrWhiteSpace(tartubeVideo.Url))
                {
                    stats.FailedVideos++;
                    stats.Errors.Add($"Video {tartubeVideo.Dbid} has no URL");
                    continue;
                }

                // Check for duplicates
                var existing = await _videoRepository.GetByUrlAsync(tartubeVideo.Url);
                if (existing != null)
                {
                    if (options.SkipDuplicates)
                    {
                        stats.SkippedVideos++;
                        continue;
                    }
                    stats.SkippedVideos++;
                    continue;
                }

                // Get channel name for file path construction
                string? channelName = null;
                if (tartubeVideo.ChannelDbid.HasValue)
                {
                    var tartubeChannel = data.Export.Channels.FirstOrDefault(c => c.Dbid == tartubeVideo.ChannelDbid.Value);
                    channelName = tartubeChannel?.Name;
                }

                // Map video
                var video = _mapper.MapVideo(tartubeVideo, options.TartubeDownloadsPath, channelName);

                // Set channel relationship
                if (tartubeVideo.ChannelDbid.HasValue &&
                    channelMapping.TryGetValue(tartubeVideo.ChannelDbid.Value, out int channelId))
                {
                    video.ChannelId = channelId;
                }

                var addedVideo = await _videoRepository.AddAsync(video);
                
                // Track file statistics
                if (video.Status == DownloadStatus.Complete)
                    stats.FilesFound++;
                else if (tartubeVideo.IsDownloaded)
                    stats.FilesMissing++;

                stats.ImportedVideos++;

                // Create playlist-video relationships
                // Note: This would require access to a PlaylistVideo repository
                // For now, we'll skip this and handle it separately
            }
            catch (Exception ex)
            {
                stats.FailedVideos++;
                stats.Errors.Add($"Failed to import video {tartubeVideo.Dbid}: {ex.Message}");
            }
        }

        // Final progress update
        progress?.Report(new ImportProgress
        {
            Phase = ImportPhase.ImportingVideos,
            Current = stats.TotalVideos,
            Total = stats.TotalVideos,
            Message = $"Imported {stats.ImportedVideos} videos"
        });
    }
}
