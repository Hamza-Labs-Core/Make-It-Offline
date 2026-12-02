using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for exporting and importing the video library
/// Handles serialization, deserialization, and merge strategies
/// </summary>
public class LibraryExportService : ILibraryExportService
{
    private readonly IVideoRepository _videoRepository;
    private readonly IChannelRepository _channelRepository;
    private readonly IPlaylistRepository _playlistRepository;
    private readonly ITagRepository _tagRepository;
    private readonly ICollectionRepository _collectionRepository;
    private readonly IProfileRepository _profileRepository;
    private readonly AppSettings _settings;
    private readonly ILoggerService _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public LibraryExportService(
        IVideoRepository videoRepository,
        IChannelRepository channelRepository,
        IPlaylistRepository playlistRepository,
        ITagRepository tagRepository,
        ICollectionRepository collectionRepository,
        IProfileRepository profileRepository,
        AppSettings settings,
        ILoggerService logger)
    {
        _videoRepository = videoRepository ?? throw new ArgumentNullException(nameof(videoRepository));
        _channelRepository = channelRepository ?? throw new ArgumentNullException(nameof(channelRepository));
        _playlistRepository = playlistRepository ?? throw new ArgumentNullException(nameof(playlistRepository));
        _tagRepository = tagRepository ?? throw new ArgumentNullException(nameof(tagRepository));
        _collectionRepository = collectionRepository ?? throw new ArgumentNullException(nameof(collectionRepository));
        _profileRepository = profileRepository ?? throw new ArgumentNullException(nameof(profileRepository));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<bool> ExportLibraryAsync(string filePath, bool includeSettings = true, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Starting library export to {FilePath}", filePath);

            // Ensure directory exists
            var directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            using var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write);
            await ExportLibraryToStreamAsync(stream, includeSettings, cancellationToken);

            _logger.LogInformation("Library export completed successfully to {FilePath}", filePath);
            return true;
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Library export was cancelled");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export library to {FilePath}", filePath);
            return false;
        }
    }

    public async Task<LibraryExport> ExportLibraryToStreamAsync(Stream stream, bool includeSettings = true, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _logger.LogDebug("Gathering data for export");

        // Gather all data from repositories
        var videos = (await _videoRepository.GetAllAsync()).ToList();
        var channels = (await _channelRepository.GetAllAsync()).ToList();
        var playlists = (await _playlistRepository.GetAllAsync()).ToList();
        var tags = (await _tagRepository.GetAllAsync()).ToList();
        var collections = (await _collectionRepository.GetAllAsync()).ToList();
        var profiles = (await _profileRepository.GetAllAsync()).ToList();

        cancellationToken.ThrowIfCancellationRequested();

        // Build URL lookup maps for efficient reference resolution
        var videoUrlMap = videos.ToDictionary(v => v.Id, v => v.Url);
        var channelUrlMap = channels.ToDictionary(c => c.Id, c => c.Url);
        var profileNameMap = profiles.ToDictionary(p => p.Id, p => p.Name);

        // Create export object
        var export = new LibraryExport
        {
            Metadata = new ExportMetadata
            {
                Version = "1.0",
                ExportedAt = DateTime.UtcNow,
                ApplicationVersion = GetApplicationVersion(),
                VideoCount = videos.Count,
                ChannelCount = channels.Count,
                PlaylistCount = playlists.Count,
                TagCount = tags.Count,
                CollectionCount = collections.Count
            },
            Settings = includeSettings ? _settings : null,
            Videos = videos.Select(v => MapVideoToExport(v, channelUrlMap, profileNameMap)).ToList(),
            Channels = channels.Select(MapChannelToExport).ToList(),
            Playlists = playlists.Select(p => MapPlaylistToExport(p, videoUrlMap, channelUrlMap, profileNameMap)).ToList(),
            Tags = tags.Select(MapTagToExport).ToList(),
            Collections = collections.Select(c => MapCollectionToExport(c, videoUrlMap)).ToList(),
            DownloadProfiles = profiles.Select(MapProfileToExport).ToList()
        };

        cancellationToken.ThrowIfCancellationRequested();

        // Serialize to stream
        await JsonSerializer.SerializeAsync(stream, export, JsonOptions, cancellationToken);

        _logger.LogInformation("Exported {VideoCount} videos, {ChannelCount} channels, {PlaylistCount} playlists, {TagCount} tags, {CollectionCount} collections",
            videos.Count, channels.Count, playlists.Count, tags.Count, collections.Count);

        return export;
    }

    public async Task<ImportResult> ImportLibraryAsync(
        string filePath,
        ImportMergeStrategy mergeStrategy = ImportMergeStrategy.Skip,
        bool importSettings = false,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Starting library import from {FilePath} with strategy {Strategy}", filePath, mergeStrategy);

            if (!File.Exists(filePath))
            {
                return new ImportResult
                {
                    Success = false,
                    ErrorMessage = $"File not found: {filePath}"
                };
            }

            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
            var result = await ImportLibraryFromStreamAsync(stream, mergeStrategy, importSettings, cancellationToken);

            _logger.LogInformation("Library import completed. Imported: {TotalImported}, Skipped: {TotalSkipped}, Updated: {TotalUpdated}",
                result.Statistics.TotalImported, result.Statistics.TotalSkipped, result.Statistics.TotalUpdated);

            return result;
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Library import was cancelled");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import library from {FilePath}", filePath);
            return new ImportResult
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task<ImportResult> ImportLibraryFromStreamAsync(
        Stream stream,
        ImportMergeStrategy mergeStrategy = ImportMergeStrategy.Skip,
        bool importSettings = false,
        CancellationToken cancellationToken = default)
    {
        var result = new ImportResult { Success = true };

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Deserialize export
            var export = await JsonSerializer.DeserializeAsync<LibraryExport>(stream, JsonOptions, cancellationToken);

            if (export == null || export.Metadata == null)
            {
                return new ImportResult
                {
                    Success = false,
                    ErrorMessage = "Invalid export file format"
                };
            }

            _logger.LogDebug("Importing library export version {Version} from {ExportDate}",
                export.Metadata.Version, export.Metadata.ExportedAt);

            // Import in order: Tags -> Channels -> Profiles -> Playlists -> Videos -> Collections
            // This ensures dependencies exist before importing items that reference them

            // 1. Import tags (no dependencies)
            await ImportTagsAsync(export.Tags, mergeStrategy, result, cancellationToken);

            // 2. Import channels (no dependencies, but videos reference them)
            await ImportChannelsAsync(export.Channels, mergeStrategy, result, cancellationToken);

            // 3. Import download profiles (no dependencies)
            await ImportDownloadProfilesAsync(export.DownloadProfiles, mergeStrategy, result, cancellationToken);

            // 4. Import playlists (depend on channels)
            await ImportPlaylistsAsync(export.Playlists, mergeStrategy, result, cancellationToken);

            // 5. Import videos (depend on channels, tags, playlists)
            await ImportVideosAsync(export.Videos, mergeStrategy, result, cancellationToken);

            // 6. Import collections (depend on videos)
            await ImportCollectionsAsync(export.Collections, mergeStrategy, result, cancellationToken);

            // 7. Import settings if requested
            if (importSettings && export.Settings != null)
            {
                _logger.LogInformation("Settings import requested but not implemented (requires settings service)");
                result.Warnings.Add("Settings import is not yet implemented");
            }

            result.Success = true;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse import file - invalid JSON format");
            result.Success = false;
            result.ErrorMessage = $"Invalid JSON format: {ex.Message}";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Import failed with error");
            result.Success = false;
            result.ErrorMessage = ex.Message;
        }

        return result;
    }

    public async Task<bool> ValidateExportFileAsync(string filePath, CancellationToken cancellationToken = default)
    {
        try
        {
            if (!File.Exists(filePath))
                return false;

            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
            var export = await JsonSerializer.DeserializeAsync<LibraryExport>(stream, JsonOptions, cancellationToken);

            return export != null && export.Metadata != null;
        }
        catch
        {
            return false;
        }
    }

    public async Task<ExportMetadata?> GetExportMetadataAsync(string filePath, CancellationToken cancellationToken = default)
    {
        try
        {
            if (!File.Exists(filePath))
                return null;

            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
            var export = await JsonSerializer.DeserializeAsync<LibraryExport>(stream, JsonOptions, cancellationToken);

            return export?.Metadata;
        }
        catch
        {
            return null;
        }
    }

    #region Import Helper Methods

    private async Task ImportTagsAsync(List<ExportTag> exportTags, ImportMergeStrategy strategy, ImportResult result, CancellationToken cancellationToken)
    {
        foreach (var exportTag in exportTags)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var existing = await _tagRepository.GetByNameAsync(exportTag.Name);

            if (existing != null)
            {
                if (strategy == ImportMergeStrategy.Skip)
                {
                    result.Statistics.TagsSkipped++;
                    continue;
                }

                if (strategy == ImportMergeStrategy.Overwrite || strategy == ImportMergeStrategy.Merge)
                {
                    existing.Color = exportTag.Color;
                    await _tagRepository.UpdateAsync(existing);
                    result.Statistics.TagsUpdated++;
                }
            }
            else
            {
                var tag = new Tag
                {
                    Name = exportTag.Name,
                    Color = exportTag.Color,
                    CreatedAt = exportTag.CreatedAt
                };
                await _tagRepository.AddAsync(tag);
                result.Statistics.TagsImported++;
            }
        }

        _logger.LogDebug("Imported {Imported} tags, skipped {Skipped}, updated {Updated}",
            result.Statistics.TagsImported, result.Statistics.TagsSkipped, result.Statistics.TagsUpdated);
    }

    private async Task ImportChannelsAsync(List<ExportChannel> exportChannels, ImportMergeStrategy strategy, ImportResult result, CancellationToken cancellationToken)
    {
        foreach (var exportChannel in exportChannels)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var existing = await _channelRepository.GetByUrlAsync(exportChannel.Url);

            if (existing != null)
            {
                if (strategy == ImportMergeStrategy.Skip)
                {
                    result.Statistics.ChannelsSkipped++;
                    continue;
                }

                if (strategy == ImportMergeStrategy.Overwrite)
                {
                    MapExportToChannel(exportChannel, existing);
                    await _channelRepository.UpdateAsync(existing);
                    result.Statistics.ChannelsUpdated++;
                }
                else if (strategy == ImportMergeStrategy.Merge)
                {
                    MergeChannelData(exportChannel, existing);
                    await _channelRepository.UpdateAsync(existing);
                    result.Statistics.ChannelsUpdated++;
                }
            }
            else
            {
                var channel = new Channel
                {
                    Url = exportChannel.Url,
                    Name = exportChannel.Name
                };
                MapExportToChannel(exportChannel, channel);
                await _channelRepository.AddAsync(channel);
                result.Statistics.ChannelsImported++;
            }
        }

        _logger.LogDebug("Imported {Imported} channels, skipped {Skipped}, updated {Updated}",
            result.Statistics.ChannelsImported, result.Statistics.ChannelsSkipped, result.Statistics.ChannelsUpdated);
    }

    private async Task ImportDownloadProfilesAsync(List<ExportDownloadProfile> exportProfiles, ImportMergeStrategy strategy, ImportResult result, CancellationToken cancellationToken)
    {
        foreach (var exportProfile in exportProfiles)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var existing = await _profileRepository.GetByNameAsync(exportProfile.Name);

            if (existing != null)
            {
                if (strategy == ImportMergeStrategy.Skip || existing.IsBuiltIn)
                {
                    result.Statistics.DownloadProfilesSkipped++;
                    continue;
                }

                if (strategy == ImportMergeStrategy.Overwrite || strategy == ImportMergeStrategy.Merge)
                {
                    MapExportToProfile(exportProfile, existing);
                    await _profileRepository.UpdateAsync(existing);
                    result.Statistics.DownloadProfilesUpdated++;
                }
            }
            else
            {
                var profile = new DownloadProfile
                {
                    Name = exportProfile.Name
                };
                MapExportToProfile(exportProfile, profile);
                await _profileRepository.AddAsync(profile);
                result.Statistics.DownloadProfilesImported++;
            }
        }

        _logger.LogDebug("Imported {Imported} profiles, skipped {Skipped}, updated {Updated}",
            result.Statistics.DownloadProfilesImported, result.Statistics.DownloadProfilesSkipped, result.Statistics.DownloadProfilesUpdated);
    }

    private async Task ImportPlaylistsAsync(List<ExportPlaylist> exportPlaylists, ImportMergeStrategy strategy, ImportResult result, CancellationToken cancellationToken)
    {
        foreach (var exportPlaylist in exportPlaylists)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var existing = await _playlistRepository.GetByUrlAsync(exportPlaylist.Url);

            if (existing != null)
            {
                if (strategy == ImportMergeStrategy.Skip)
                {
                    result.Statistics.PlaylistsSkipped++;
                    continue;
                }

                if (strategy == ImportMergeStrategy.Overwrite)
                {
                    MapExportToPlaylist(exportPlaylist, existing);
                    await _playlistRepository.UpdateAsync(existing);
                    result.Statistics.PlaylistsUpdated++;
                }
                else if (strategy == ImportMergeStrategy.Merge)
                {
                    MergePlaylistData(exportPlaylist, existing);
                    await _playlistRepository.UpdateAsync(existing);
                    result.Statistics.PlaylistsUpdated++;
                }
            }
            else
            {
                var playlist = new Playlist
                {
                    Url = exportPlaylist.Url,
                    Name = exportPlaylist.Name
                };
                MapExportToPlaylist(exportPlaylist, playlist);

                // Resolve channel reference
                if (!string.IsNullOrEmpty(exportPlaylist.ChannelUrl))
                {
                    var channel = await _channelRepository.GetByUrlAsync(exportPlaylist.ChannelUrl);
                    if (channel != null)
                    {
                        playlist.ChannelId = channel.Id;
                    }
                }

                await _playlistRepository.AddAsync(playlist);
                result.Statistics.PlaylistsImported++;
            }
        }

        _logger.LogDebug("Imported {Imported} playlists, skipped {Skipped}, updated {Updated}",
            result.Statistics.PlaylistsImported, result.Statistics.PlaylistsSkipped, result.Statistics.PlaylistsUpdated);
    }

    private async Task ImportVideosAsync(List<ExportVideo> exportVideos, ImportMergeStrategy strategy, ImportResult result, CancellationToken cancellationToken)
    {
        foreach (var exportVideo in exportVideos)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var existing = await _videoRepository.GetByUrlAsync(exportVideo.Url);

            if (existing != null)
            {
                if (strategy == ImportMergeStrategy.Skip)
                {
                    result.Statistics.VideosSkipped++;
                    continue;
                }

                if (strategy == ImportMergeStrategy.Overwrite)
                {
                    MapExportToVideo(exportVideo, existing);
                    await _videoRepository.UpdateAsync(existing);
                    result.Statistics.VideosUpdated++;
                }
                else if (strategy == ImportMergeStrategy.Merge)
                {
                    MergeVideoData(exportVideo, existing);
                    await _videoRepository.UpdateAsync(existing);
                    result.Statistics.VideosUpdated++;
                }
            }
            else
            {
                var video = new Video
                {
                    Url = exportVideo.Url,
                    Title = exportVideo.Title
                };
                MapExportToVideo(exportVideo, video);

                // Resolve channel reference
                if (!string.IsNullOrEmpty(exportVideo.ChannelUrl))
                {
                    var channel = await _channelRepository.GetByUrlAsync(exportVideo.ChannelUrl);
                    if (channel != null)
                    {
                        video.ChannelId = channel.Id;
                    }
                }

                await _videoRepository.AddAsync(video);
                result.Statistics.VideosImported++;
            }
        }

        _logger.LogDebug("Imported {Imported} videos, skipped {Skipped}, updated {Updated}",
            result.Statistics.VideosImported, result.Statistics.VideosSkipped, result.Statistics.VideosUpdated);
    }

    private async Task ImportCollectionsAsync(List<ExportCollection> exportCollections, ImportMergeStrategy strategy, ImportResult result, CancellationToken cancellationToken)
    {
        foreach (var exportCollection in exportCollections)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Collections are identified by name
            var allCollections = await _collectionRepository.GetAllAsync();
            var existing = allCollections.FirstOrDefault(c => c.Name.Equals(exportCollection.Name, StringComparison.OrdinalIgnoreCase));

            if (existing != null)
            {
                if (strategy == ImportMergeStrategy.Skip)
                {
                    result.Statistics.CollectionsSkipped++;
                    continue;
                }

                // For collections, we always merge video references
                existing.Description = exportCollection.Description;
                existing.Color = exportCollection.Color;
                existing.UpdatedAt = DateTime.UtcNow;

                await _collectionRepository.UpdateAsync(existing);
                result.Statistics.CollectionsUpdated++;
            }
            else
            {
                var collection = await _collectionRepository.CreateAsync(
                    exportCollection.Name,
                    exportCollection.Description,
                    exportCollection.Color);

                result.Statistics.CollectionsImported++;
            }

            // Add video references (for both new and existing collections in merge mode)
            if (strategy != ImportMergeStrategy.Skip && exportCollection.VideoUrls.Count > 0)
            {
                var collectionId = existing?.Id ?? (await _collectionRepository.GetAllAsync())
                    .First(c => c.Name.Equals(exportCollection.Name, StringComparison.OrdinalIgnoreCase)).Id;

                foreach (var videoUrl in exportCollection.VideoUrls)
                {
                    var video = await _videoRepository.GetByUrlAsync(videoUrl);
                    if (video != null)
                    {
                        try
                        {
                            await _collectionRepository.AddVideoToCollectionAsync(collectionId, video.Id);
                        }
                        catch
                        {
                            // Video might already be in collection, ignore
                        }
                    }
                }
            }
        }

        _logger.LogDebug("Imported {Imported} collections, skipped {Skipped}, updated {Updated}",
            result.Statistics.CollectionsImported, result.Statistics.CollectionsSkipped, result.Statistics.CollectionsUpdated);
    }

    #endregion

    #region Mapping Methods

    private ExportVideo MapVideoToExport(Video video, Dictionary<int, string> channelUrlMap, Dictionary<int, string> profileNameMap)
    {
        return new ExportVideo
        {
            Url = video.Url,
            Title = video.Title,
            Description = video.Description,
            ThumbnailUrl = video.ThumbnailUrl,
            FilePath = video.FilePath,
            PartialFilePath = video.PartialFilePath,
            FileSizeBytes = video.FileSizeBytes,
            Duration = video.Duration,
            Format = video.Format,
            Quality = video.Quality,
            ThumbnailFilePath = video.ThumbnailFilePath,
            InfoJsonPath = video.InfoJsonPath,
            FileHash = video.FileHash,
            Uploader = video.Uploader,
            UploadDate = video.UploadDate,
            ViewCount = video.ViewCount,
            LikeCount = video.LikeCount,
            Status = (Models.Data.DownloadStatus)(int)video.Status, // Cast from Data.DownloadStatus to Models.DownloadStatus
            CreatedAt = video.CreatedAt,
            DownloadedAt = video.DownloadedAt,
            ErrorMessage = video.ErrorMessage,
            IsFavorite = video.IsFavorite,
            FavoriteChangedAt = video.FavoriteChangedAt,
            ChannelUrl = video.ChannelId.HasValue && channelUrlMap.ContainsKey(video.ChannelId.Value)
                ? channelUrlMap[video.ChannelId.Value]
                : null,
            DownloadProfileName = video.DownloadProfileId.HasValue && profileNameMap.ContainsKey(video.DownloadProfileId.Value)
                ? profileNameMap[video.DownloadProfileId.Value]
                : null,
            TagNames = video.Tags.Select(t => t.Name).ToList(),
            CollectionNames = video.Collections.Select(c => c.Name).ToList(),
            PlaylistUrls = video.PlaylistVideos.Select(pv => pv.Playlist.Url).ToList()
        };
    }

    private ExportChannel MapChannelToExport(Channel channel)
    {
        return new ExportChannel
        {
            Url = channel.Url,
            Name = channel.Name,
            ChannelId = channel.ChannelId,
            Description = channel.Description,
            ThumbnailUrl = channel.ThumbnailUrl,
            SubscriberCount = channel.SubscriberCount,
            ThumbnailFilePath = channel.ThumbnailFilePath,
            IsSubscribed = channel.IsSubscribed,
            AutoDownload = channel.AutoDownload,
            LastChecked = channel.LastChecked,
            CreatedAt = channel.CreatedAt,
            DownloadProfileName = channel.DownloadProfile?.Name
        };
    }

    private ExportPlaylist MapPlaylistToExport(Playlist playlist, Dictionary<int, string> videoUrlMap, Dictionary<int, string> channelUrlMap, Dictionary<int, string> profileNameMap)
    {
        return new ExportPlaylist
        {
            Url = playlist.Url,
            Name = playlist.Name,
            PlaylistId = playlist.PlaylistId,
            Description = playlist.Description,
            ThumbnailUrl = playlist.ThumbnailUrl,
            IsSubscribed = playlist.IsSubscribed,
            AutoDownload = playlist.AutoDownload,
            LastChecked = playlist.LastChecked,
            CreatedAt = playlist.CreatedAt,
            ChannelUrl = playlist.ChannelId.HasValue && channelUrlMap.ContainsKey(playlist.ChannelId.Value)
                ? channelUrlMap[playlist.ChannelId.Value]
                : null,
            DownloadProfileName = playlist.DownloadProfileId.HasValue && profileNameMap.ContainsKey(playlist.DownloadProfileId.Value)
                ? profileNameMap[playlist.DownloadProfileId.Value]
                : null,
            VideoUrls = playlist.PlaylistVideos
                .Where(pv => videoUrlMap.ContainsKey(pv.VideoId))
                .Select(pv => videoUrlMap[pv.VideoId])
                .ToList()
        };
    }

    private ExportTag MapTagToExport(Tag tag)
    {
        return new ExportTag
        {
            Name = tag.Name,
            Color = tag.Color,
            CreatedAt = tag.CreatedAt
        };
    }

    private ExportCollection MapCollectionToExport(Collection collection, Dictionary<int, string> videoUrlMap)
    {
        return new ExportCollection
        {
            Name = collection.Name,
            Description = collection.Description,
            Color = collection.Color,
            CreatedAt = collection.CreatedAt,
            UpdatedAt = collection.UpdatedAt,
            VideoUrls = collection.Videos
                .Where(v => videoUrlMap.ContainsKey(v.Id))
                .Select(v => videoUrlMap[v.Id])
                .ToList()
        };
    }

    private ExportDownloadProfile MapProfileToExport(DownloadProfile profile)
    {
        return new ExportDownloadProfile
        {
            Name = profile.Name,
            Format = profile.Format,
            VideoQuality = profile.VideoQuality,
            AudioQuality = profile.AudioQuality,
            AudioOnly = profile.AudioOnly,
            AudioFormat = profile.AudioFormat,
            EmbedSubtitles = profile.EmbedSubtitles,
            SubtitleLanguages = profile.SubtitleLanguages,
            IncludeAutoGeneratedSubtitles = profile.IncludeAutoGeneratedSubtitles,
            DownloadAllSubtitles = profile.DownloadAllSubtitles,
            SubtitleMode = profile.SubtitleMode,
            SubtitleFormat = profile.SubtitleFormat,
            SponsorBlockMode = profile.SponsorBlockMode,
            EmbedThumbnail = profile.EmbedThumbnail,
            EmbedMetadata = profile.EmbedMetadata,
            IsBuiltIn = profile.IsBuiltIn,
            IsDefault = profile.IsDefault,
            OutputTemplate = profile.OutputTemplate,
            CustomArguments = profile.CustomArguments,
            Description = profile.Description,
            CreatedAt = profile.CreatedAt,
            UpdatedAt = profile.UpdatedAt
        };
    }

    private void MapExportToVideo(ExportVideo export, Video video)
    {
        video.Title = export.Title;
        video.Description = export.Description;
        video.ThumbnailUrl = export.ThumbnailUrl;
        video.FilePath = export.FilePath;
        video.PartialFilePath = export.PartialFilePath;
        video.FileSizeBytes = export.FileSizeBytes;
        video.Duration = export.Duration;
        video.Format = export.Format;
        video.Quality = export.Quality;
        video.ThumbnailFilePath = export.ThumbnailFilePath;
        video.InfoJsonPath = export.InfoJsonPath;
        video.FileHash = export.FileHash;
        video.Uploader = export.Uploader;
        video.UploadDate = export.UploadDate;
        video.ViewCount = export.ViewCount;
        video.LikeCount = export.LikeCount;
        video.Status = (Models.Data.DownloadStatus)(int)export.Status; // Cast from Models.DownloadStatus to Data.DownloadStatus
        video.CreatedAt = export.CreatedAt;
        video.DownloadedAt = export.DownloadedAt;
        video.ErrorMessage = export.ErrorMessage;
        video.IsFavorite = export.IsFavorite;
        video.FavoriteChangedAt = export.FavoriteChangedAt;
    }

    private void MergeVideoData(ExportVideo export, Video existing)
    {
        // Merge strategy: keep newer data, preserve favorites and status
        if (export.DownloadedAt > existing.DownloadedAt)
        {
            existing.Title = export.Title;
            existing.Description = export.Description;
        }

        // Always update metadata that might have changed
        existing.ViewCount = export.ViewCount;
        existing.LikeCount = export.LikeCount;

        // Preserve favorite status (don't overwrite)
        if (export.IsFavorite && !existing.IsFavorite)
        {
            existing.IsFavorite = true;
            existing.FavoriteChangedAt = export.FavoriteChangedAt;
        }

        // Don't overwrite successful downloads with failures
        if (existing.Status == Models.Data.DownloadStatus.Complete &&
            (Models.Data.DownloadStatus)(int)export.Status == Models.Data.DownloadStatus.Failed)
        {
            return;
        }

        existing.Status = (Models.Data.DownloadStatus)(int)export.Status;
    }

    private void MapExportToChannel(ExportChannel export, Channel channel)
    {
        channel.Name = export.Name;
        channel.ChannelId = export.ChannelId;
        channel.Description = export.Description;
        channel.ThumbnailUrl = export.ThumbnailUrl;
        channel.SubscriberCount = export.SubscriberCount;
        channel.ThumbnailFilePath = export.ThumbnailFilePath;
        channel.IsSubscribed = export.IsSubscribed;
        channel.AutoDownload = export.AutoDownload;
        channel.LastChecked = export.LastChecked;
        channel.CreatedAt = export.CreatedAt;
    }

    private void MergeChannelData(ExportChannel export, Channel existing)
    {
        // Merge: update metadata but preserve subscription settings
        existing.Description = export.Description;
        existing.SubscriberCount = export.SubscriberCount;

        // Only update subscription if import has it enabled
        if (export.IsSubscribed)
        {
            existing.IsSubscribed = true;
            existing.AutoDownload = export.AutoDownload;
        }
    }

    private void MapExportToPlaylist(ExportPlaylist export, Playlist playlist)
    {
        playlist.Name = export.Name;
        playlist.PlaylistId = export.PlaylistId;
        playlist.Description = export.Description;
        playlist.ThumbnailUrl = export.ThumbnailUrl;
        playlist.IsSubscribed = export.IsSubscribed;
        playlist.AutoDownload = export.AutoDownload;
        playlist.LastChecked = export.LastChecked;
        playlist.CreatedAt = export.CreatedAt;
    }

    private void MergePlaylistData(ExportPlaylist export, Playlist existing)
    {
        existing.Description = export.Description;

        if (export.IsSubscribed)
        {
            existing.IsSubscribed = true;
            existing.AutoDownload = export.AutoDownload;
        }
    }

    private void MapExportToProfile(ExportDownloadProfile export, DownloadProfile profile)
    {
        profile.Format = export.Format;
        profile.VideoQuality = export.VideoQuality;
        profile.AudioQuality = export.AudioQuality;
        profile.AudioOnly = export.AudioOnly;
        profile.AudioFormat = export.AudioFormat;
        profile.EmbedSubtitles = export.EmbedSubtitles;
        profile.SubtitleLanguages = export.SubtitleLanguages;
        profile.IncludeAutoGeneratedSubtitles = export.IncludeAutoGeneratedSubtitles;
        profile.DownloadAllSubtitles = export.DownloadAllSubtitles;
        profile.SubtitleMode = export.SubtitleMode;
        profile.SubtitleFormat = export.SubtitleFormat;
        profile.SponsorBlockMode = export.SponsorBlockMode;
        profile.EmbedThumbnail = export.EmbedThumbnail;
        profile.EmbedMetadata = export.EmbedMetadata;
        profile.IsBuiltIn = export.IsBuiltIn;
        profile.IsDefault = export.IsDefault;
        profile.OutputTemplate = export.OutputTemplate;
        profile.CustomArguments = export.CustomArguments;
        profile.Description = export.Description;
        profile.CreatedAt = export.CreatedAt;
        profile.UpdatedAt = export.UpdatedAt;
    }

    #endregion

    private string GetApplicationVersion()
    {
        var version = typeof(LibraryExportService).Assembly.GetName().Version;
        return version?.ToString() ?? "0.1.0";
    }
}
