using System.Collections.Generic;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository interface for SubtitleFile entity operations
/// </summary>
public interface ISubtitleRepository
{
    /// <summary>
    /// Get subtitle by ID
    /// </summary>
    Task<SubtitleFile?> GetByIdAsync(int id);

    /// <summary>
    /// Get all subtitles for a video
    /// </summary>
    Task<IEnumerable<SubtitleFile>> GetByVideoIdAsync(int videoId);

    /// <summary>
    /// Get subtitle by video ID and language code
    /// </summary>
    Task<SubtitleFile?> GetByVideoAndLanguageAsync(int videoId, string languageCode);

    /// <summary>
    /// Get all subtitles
    /// </summary>
    Task<IEnumerable<SubtitleFile>> GetAllAsync();

    /// <summary>
    /// Add a new subtitle
    /// </summary>
    Task<SubtitleFile> AddAsync(SubtitleFile subtitle);

    /// <summary>
    /// Update an existing subtitle
    /// </summary>
    Task<SubtitleFile> UpdateAsync(SubtitleFile subtitle);

    /// <summary>
    /// Delete a subtitle
    /// </summary>
    Task DeleteAsync(int id);

    /// <summary>
    /// Check if a subtitle exists for a video and language
    /// </summary>
    Task<bool> ExistsAsync(int videoId, string languageCode);

    /// <summary>
    /// Get count of videos with subtitles
    /// </summary>
    Task<int> GetVideosWithSubtitlesCountAsync();

    /// <summary>
    /// Get videos without subtitles
    /// </summary>
    Task<IEnumerable<Video>> GetVideosWithoutSubtitlesAsync();

    /// <summary>
    /// Get videos with subtitles in specific language
    /// </summary>
    Task<IEnumerable<Video>> GetVideosBySubtitleLanguageAsync(string languageCode);
}
