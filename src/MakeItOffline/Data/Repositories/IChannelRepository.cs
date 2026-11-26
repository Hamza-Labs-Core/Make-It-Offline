using System;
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
    Task<Channel?> GetByChannelIdAsync(string channelId);
    Task<IEnumerable<Channel>> GetAllAsync();
    Task<IEnumerable<Channel>> GetSubscribedAsync();
    Task<IEnumerable<Channel>> GetDueForCheckAsync(int maxIntervalMinutes);
    Task<Channel> AddAsync(Channel channel);
    Task<Channel> UpdateAsync(Channel channel);
    Task RecordCheckAsync(int id, DateTime checkedAt, string? error);
    Task DeleteAsync(int id);
    Task<bool> ExistsAsync(string url);
    Task<int> GetTotalCountAsync();
    Task<int> GetSubscribedCountAsync();

    /// <summary>
    /// Number of videos per channel ID. Channels without videos are left out.
    /// </summary>
    Task<IReadOnlyDictionary<int, int>> GetVideoCountsAsync();
}
