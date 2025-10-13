using System;
using Serilog;
using Serilog.Context;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Serilog-based logging service implementation
/// Thread-safe and optimized for high-performance async logging
/// </summary>
public class LoggerService : ILoggerService
{
    private readonly ILogger _logger;

    /// <summary>
    /// Create a new logger service (uses global Serilog.Log.Logger)
    /// </summary>
    public LoggerService()
    {
        _logger = Log.Logger;
    }

    /// <summary>
    /// Create a new logger service with a specific context
    /// </summary>
    /// <param name="contextName">Context name (e.g., class name)</param>
    public LoggerService(string contextName)
    {
        _logger = Log.ForContext("Context", contextName);
    }

    /// <inheritdoc />
    public void LogInformation(string message, params object[] args)
    {
        if (args.Length > 0)
            _logger.Information(message, args);
        else
            _logger.Information(message);
    }

    /// <inheritdoc />
    public void LogWarning(string message, params object[] args)
    {
        if (args.Length > 0)
            _logger.Warning(message, args);
        else
            _logger.Warning(message);
    }

    /// <inheritdoc />
    public void LogError(Exception ex, string message, params object[] args)
    {
        if (args.Length > 0)
            _logger.Error(ex, message, args);
        else
            _logger.Error(ex, message);
    }

    /// <inheritdoc />
    public void LogError(string message, params object[] args)
    {
        if (args.Length > 0)
            _logger.Error(message, args);
        else
            _logger.Error(message);
    }

    /// <inheritdoc />
    public void LogDebug(string message, params object[] args)
    {
        if (args.Length > 0)
            _logger.Debug(message, args);
        else
            _logger.Debug(message);
    }

    /// <inheritdoc />
    public void LogVerbose(string message, params object[] args)
    {
        if (args.Length > 0)
            _logger.Verbose(message, args);
        else
            _logger.Verbose(message);
    }

    /// <inheritdoc />
    public void LogFatal(Exception ex, string message, params object[] args)
    {
        if (args.Length > 0)
            _logger.Fatal(ex, message, args);
        else
            _logger.Fatal(ex, message);
    }

    /// <inheritdoc />
    public void LogPerformance(string operation, TimeSpan duration, object? additionalData = null)
    {
        if (additionalData != null)
        {
            _logger.Information(
                "Performance: {Operation} completed in {Duration}ms. Data: {@AdditionalData}",
                operation,
                duration.TotalMilliseconds,
                additionalData);
        }
        else
        {
            _logger.Information(
                "Performance: {Operation} completed in {Duration}ms",
                operation,
                duration.TotalMilliseconds);
        }
    }

    /// <inheritdoc />
    public void LogWithContext(string message, object context, params object[] args)
    {
        using (LogContext.PushProperty("Context", context, destructureObjects: true))
        {
            if (args.Length > 0)
                _logger.Information(message, args);
            else
                _logger.Information(message);
        }
    }

    /// <summary>
    /// Create a logger for a specific type
    /// </summary>
    public static ILoggerService ForContext<T>()
    {
        return new LoggerService(typeof(T).Name);
    }

    /// <summary>
    /// Create a logger for a specific context name
    /// </summary>
    public static ILoggerService ForContext(string contextName)
    {
        return new LoggerService(contextName);
    }
}
