using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository implementation for SubtitleFile entity operations
/// </summary>
public class SubtitleRepository : ISubtitleRepository
{
    private readonly MakeItOfflineDbContext _context;

    public SubtitleRepository(MakeItOfflineDbContext context)
    {
        _context = context;
    }

    public async Task<SubtitleFile?> GetByIdAsync(int id)
    {
        return await _context.SubtitleFiles
            .Include(s => s.Video)
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task<IEnumerable<SubtitleFile>> GetByVideoIdAsync(int videoId)
    {
        return await _context.SubtitleFiles
            .Where(s => s.VideoId == videoId)
            .OrderBy(s => s.LanguageCode)
            .ToListAsync();
    }

    public async Task<SubtitleFile?> GetByVideoAndLanguageAsync(int videoId, string languageCode)
    {
        return await _context.SubtitleFiles
            .FirstOrDefaultAsync(s => s.VideoId == videoId &&
                                     s.LanguageCode == languageCode);
    }

    public async Task<IEnumerable<SubtitleFile>> GetAllAsync()
    {
        return await _context.SubtitleFiles
            .Include(s => s.Video)
            .OrderBy(s => s.VideoId)
            .ThenBy(s => s.LanguageCode)
            .ToListAsync();
    }

    public async Task<SubtitleFile> AddAsync(SubtitleFile subtitle)
    {
        _context.SubtitleFiles.Add(subtitle);
        await _context.SaveChangesAsync();
        return subtitle;
    }

    public async Task<SubtitleFile> UpdateAsync(SubtitleFile subtitle)
    {
        subtitle.UpdatedAt = System.DateTime.UtcNow;
        _context.SubtitleFiles.Update(subtitle);
        await _context.SaveChangesAsync();
        return subtitle;
    }

    public async Task DeleteAsync(int id)
    {
        var subtitle = await GetByIdAsync(id);
        if (subtitle != null)
        {
            _context.SubtitleFiles.Remove(subtitle);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<bool> ExistsAsync(int videoId, string languageCode)
    {
        return await _context.SubtitleFiles
            .AnyAsync(s => s.VideoId == videoId &&
                          s.LanguageCode == languageCode);
    }

    public async Task<int> GetVideosWithSubtitlesCountAsync()
    {
        return await _context.SubtitleFiles
            .Select(s => s.VideoId)
            .Distinct()
            .CountAsync();
    }

    public async Task<IEnumerable<Video>> GetVideosWithoutSubtitlesAsync()
    {
        var videoIdsWithSubtitles = await _context.SubtitleFiles
            .Select(s => s.VideoId)
            .Distinct()
            .ToListAsync();

        return await _context.Videos
            .Where(v => !videoIdsWithSubtitles.Contains(v.Id))
            .ToListAsync();
    }

    public async Task<IEnumerable<Video>> GetVideosBySubtitleLanguageAsync(string languageCode)
    {
        return await _context.SubtitleFiles
            .Where(s => s.LanguageCode == languageCode)
            .Select(s => s.Video!)
            .Distinct()
            .ToListAsync();
    }
}
