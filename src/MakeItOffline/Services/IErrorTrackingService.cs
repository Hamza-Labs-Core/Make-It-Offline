using System;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Exceptions;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Services;

public interface IErrorTrackingService
{
    Task<ErrorLog> TrackErrorAsync(MakeItOfflineException exception, int? videoId = null);
    Task<ErrorLog> TrackGenericErrorAsync(Exception exception, string context);
    Task CleanupOldErrorsAsync(int daysToKeep = 90);
}
