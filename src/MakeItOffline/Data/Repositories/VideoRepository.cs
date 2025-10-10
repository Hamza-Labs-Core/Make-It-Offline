using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository implementation for Video entity operations
/// </summary>
public class VideoRepository : IVideoRepository
{
    private readonly MakeItOfflineDbContext _context;

    public VideoRepository(MakeItOfflineDbContext context)
    {
        _context = context;
    }

    public async Task<Video?> GetByIdAsync(int id)
    {
        return await _context.Videos
            .Include(v => v.Channel)
            .Include(v => v.Tags)
            .FirstOrDefaultAsync(v => v.Id == id);
    }

    public async Task<Video?> GetByUrlAsync(string url)
    {
        return await _context.Videos
            .Include(v => v.Channel)
            .Include(v => v.Tags)
            .FirstOrDefaultAsync(v => v.Url == url);
    }

    public async Task<IEnumerable<Video>> GetAllAsync()
    {
        return await _context.Videos
            .Include(v => v.Channel)
            .Include(v => v.Tags)
            .OrderByDescending(v => v.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Video>> GetByStatusAsync(DownloadStatus status)
    {
        return await _context.Videos
            .Include(v => v.Channel)
            .Include(v => v.Tags)
            .Where(v => v.Status == status)
            .OrderByDescending(v => v.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Video>> GetByChannelIdAsync(int channelId)
    {
        return await _context.Videos
            .Include(v => v.Channel)
            .Include(v => v.Tags)
            .Where(v => v.ChannelId == channelId)
            .OrderByDescending(v => v.CreatedAt)
            .ToListAsync();
    }

    public async Task<Video> AddAsync(Video video)
    {
        _context.Videos.Add(video);
        await _context.SaveChangesAsync();
        return video;
    }

    public async Task<Video> UpdateAsync(Video video)
    {
        _context.Videos.Update(video);
        await _context.SaveChangesAsync();
        return video;
    }

    public async Task DeleteAsync(int id)
    {
        var video = await _context.Videos.FindAsync(id);
        if (video != null)
        {
            _context.Videos.Remove(video);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<bool> ExistsAsync(string url)
    {
        return await _context.Videos.AnyAsync(v => v.Url == url);
    }
}
