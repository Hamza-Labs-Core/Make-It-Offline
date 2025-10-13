using System;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Interface for application logging service
/// </summary>
public interface ILoggerService
{
    /// <summary>
    /// Log informational message
    /// </summary>
    void LogInformation(string message, params object[] args);

    /// <summary>
    /// Log warning message
    /// </summary>
    void LogWarning(string message, params object[] args);

    /// <summary>
    /// Log error with exception
    /// </summary>
    void LogError(Exception ex, string message, params object[] args);

    /// <summary>
    /// Log error without exception
    /// </summary>
    void LogError(string message, params object[] args);

    /// <summary>
    /// Log debug message (only in debug builds)
    /// </summary>
    void LogDebug(string message, params object[] args);

    /// <summary>
    /// Log verbose/trace message
    /// </summary>
    void LogVerbose(string message, params object[] args);

    /// <summary>
    /// Log fatal error (application-terminating)
    /// </summary>
    void LogFatal(Exception ex, string message, params object[] args);

    /// <summary>
    /// Log performance metric for an operation
    /// </summary>
    /// <param name="operation">Name of the operation</param>
    /// <param name="duration">Duration of the operation</param>
    /// <param name="additionalData">Additional context data</param>
    void LogPerformance(string operation, TimeSpan duration, object? additionalData = null);

    /// <summary>
    /// Log with custom context data
    /// </summary>
    void LogWithContext(string message, object context, params object[] args);
}
