using System.Collections.Generic;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository interface for Playlist entity operations
/// </summary>
public interface IPlaylistRepository
{
    Task<Playlist?> GetByIdAsync(int id);
    Task<Playlist?> GetByUrlAsync(string url);
    Task<IEnumerable<Playlist>> GetAllAsync();
    Task<IEnumerable<Playlist>> GetSubscribedAsync();
    Task<Playlist> AddAsync(Playlist playlist);
    Task<Playlist> UpdateAsync(Playlist playlist);
    Task DeleteAsync(int id);
    Task<bool> ExistsAsync(string url);
}
