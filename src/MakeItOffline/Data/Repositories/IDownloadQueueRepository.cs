using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository interface for managing download queue persistence
/// </summary>
public interface IDownloadQueueRepository
{
    Task<DownloadQueueItem> AddAsync(DownloadQueueItem item);
    Task<DownloadQueueItem> UpdateAsync(DownloadQueueItem item);
    Task DeleteAsync(int id);
    Task<DownloadQueueItem?> GetByIdAsync(int id);
    Task<DownloadQueueItem?> GetByQueueIdAsync(Guid queueId);
    Task<List<DownloadQueueItem>> GetAllAsync();
    Task<List<DownloadQueueItem>> GetByStatusAsync(DownloadStatus status);
    Task<List<DownloadQueueItem>> GetQueuedItemsAsync();
    Task<List<DownloadQueueItem>> GetActiveItemsAsync();
    Task<List<DownloadQueueItem>> GetFailedItemsAsync();
    Task<int> GetCountByStatusAsync(DownloadStatus status);
    Task UpdateQueuePositionsAsync(List<DownloadQueueItem> items);
    Task<int> GetNextQueuePositionAsync();
}
