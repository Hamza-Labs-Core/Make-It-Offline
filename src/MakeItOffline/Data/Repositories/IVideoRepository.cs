using System.Collections.Generic;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository interface for Video entity operations
/// </summary>
public interface IVideoRepository
{
    Task<Video?> GetByIdAsync(int id);
    Task<Video?> GetByUrlAsync(string url);
    Task<IEnumerable<Video>> GetAllAsync();
    Task<IEnumerable<Video>> GetByStatusAsync(DownloadStatus status);
    Task<IEnumerable<Video>> GetByChannelIdAsync(int channelId);
    Task<Video> AddAsync(Video video);
    Task<Video> UpdateAsync(Video video);
    Task DeleteAsync(int id);
    Task<bool> ExistsAsync(string url);
}
