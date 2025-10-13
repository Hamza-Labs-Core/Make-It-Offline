using System;
using System.Text.Json;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Common;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Exceptions;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Services;

public class ErrorTrackingService : IErrorTrackingService
{
    private readonly IErrorLogRepository _errorLogRepository;
    private readonly ILoggerService _logger;

    public ErrorTrackingService(
        IErrorLogRepository errorLogRepository,
        ILoggerService logger)
    {
        _errorLogRepository = errorLogRepository;
        _logger = logger;
    }

    public async Task<ErrorLog> TrackErrorAsync(
        MakeItOfflineException exception,
        int? videoId = null)
    {
        try
        {
            var errorLog = new ErrorLog
            {
                Timestamp = DateTime.UtcNow,
                ErrorCode = exception.ErrorCode,
                Message = exception.Message,
                UserMessage = exception.UserMessage,
                StackTrace = exception.StackTrace,
                Context = SerializeContext(exception.Context),
                IsRetryable = exception.IsRetryable,
                Severity = DetermineSeverity(exception),
                VideoId = videoId
            };

            // Extract URL if it's a DownloadException
            if (exception is DownloadException downloadEx)
            {
                errorLog.Url = downloadEx.Url;
            }

            var savedError = await _errorLogRepository.AddAsync(errorLog);

            _logger.LogDebug(
                "Error tracked: {ErrorCode} - {Message}",
                errorLog.ErrorCode,
                errorLog.Message);

            return savedError;
        }
        catch (Exception ex)
        {
            // Don't let error tracking failure crash the app
            _logger.LogError(ex, "Failed to track error in database");
            return new ErrorLog
            {
                ErrorCode = exception.ErrorCode,
                Message = exception.Message,
                UserMessage = exception.UserMessage
            };
        }
    }

    public async Task<ErrorLog> TrackGenericErrorAsync(Exception exception, string context)
    {
        var makeItOfflineEx = new GenericException(
            exception.Message,
            "An unexpected error occurred. Please try again.",
            exception);

        makeItOfflineEx.Context = new { Context = context };

        return await TrackErrorAsync(makeItOfflineEx);
    }

    public async Task CleanupOldErrorsAsync(int daysToKeep = 90)
    {
        try
        {
            var cutoffDate = DateTime.UtcNow.AddDays(-daysToKeep);
            await _errorLogRepository.DeleteOldErrorsAsync(cutoffDate);

            _logger.LogInformation(
                "Cleaned up error logs older than {Days} days",
                daysToKeep);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to cleanup old error logs");
        }
    }

    private string? SerializeContext(object? context)
    {
        if (context == null)
            return null;

        try
        {
            return JsonSerializer.Serialize(context);
        }
        catch
        {
            return context.ToString();
        }
    }

    private string DetermineSeverity(MakeItOfflineException exception)
    {
        // Determine severity based on exception type
        return exception switch
        {
            ValidationException => "Warning",
            DownloadException { ErrorType: DownloadErrorType.NetworkError } => "Warning",
            DownloadException { ErrorType: DownloadErrorType.RateLimited } => "Warning",
            DatabaseException { OperationType: DatabaseOperationType.ConnectionFailed } => "Error",
            DatabaseException { OperationType: DatabaseOperationType.MigrationFailed } => "Fatal",
            _ => "Error"
        };
    }
}
