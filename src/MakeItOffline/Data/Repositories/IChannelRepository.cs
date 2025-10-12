using System.Collections.Generic;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository interface for Channel entity operations
/// </summary>
public interface IChannelRepository
{
    Task<Channel?> GetByIdAsync(int id);
    Task<Channel?> GetByUrlAsync(string url);
    Task<IEnumerable<Channel>> GetAllAsync();
    Task<IEnumerable<Channel>> GetSubscribedAsync();
    Task<Channel> AddAsync(Channel channel);
    Task<Channel> UpdateAsync(Channel channel);
    Task DeleteAsync(int id);
    Task<bool> ExistsAsync(string url);
}
