using System;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Exceptions;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.Common;

/// <summary>
/// Retry policy with exponential backoff
/// </summary>
public class RetryPolicy
{
    private readonly int _maxRetries;
    private readonly TimeSpan _initialDelay;
    private readonly double _backoffMultiplier;
    private readonly ILoggerService? _logger;

    public RetryPolicy(
        int maxRetries = 3,
        TimeSpan? initialDelay = null,
        double backoffMultiplier = 2.0,
        ILoggerService? logger = null)
    {
        _maxRetries = maxRetries;
        _initialDelay = initialDelay ?? TimeSpan.FromSeconds(1);
        _backoffMultiplier = backoffMultiplier;
        _logger = logger;
    }

    /// <summary>
    /// Execute an action with retry logic
    /// </summary>
    public async Task<T> ExecuteAsync<T>(Func<Task<T>> action)
    {
        int attemptCount = 0;
        TimeSpan delay = _initialDelay;

        while (true)
        {
            try
            {
                attemptCount++;
                return await action();
            }
            catch (MakeItOfflineException ex) when (ex.IsRetryable && attemptCount < _maxRetries)
            {
                _logger?.LogWarning(
                    "Operation failed (attempt {Attempt}/{MaxRetries}). Retrying in {Delay}ms. Error: {Error}",
                    attemptCount,
                    _maxRetries,
                    delay.TotalMilliseconds,
                    ex.Message);

                await Task.Delay(delay);
                delay = TimeSpan.FromMilliseconds(delay.TotalMilliseconds * _backoffMultiplier);
            }
            catch (Exception ex) when (attemptCount < _maxRetries && IsTransientException(ex))
            {
                _logger?.LogWarning(
                    "Operation failed with transient error (attempt {Attempt}/{MaxRetries}). Retrying in {Delay}ms. Error: {Error}",
                    attemptCount,
                    _maxRetries,
                    delay.TotalMilliseconds,
                    ex.Message);

                await Task.Delay(delay);
                delay = TimeSpan.FromMilliseconds(delay.TotalMilliseconds * _backoffMultiplier);
            }
        }
    }

    /// <summary>
    /// Execute an action with retry logic (Result pattern)
    /// </summary>
    public async Task<Result<T>> ExecuteWithResultAsync<T>(Func<Task<Result<T>>> action)
    {
        int attemptCount = 0;
        TimeSpan delay = _initialDelay;

        while (true)
        {
            try
            {
                attemptCount++;
                var result = await action();

                if (result.IsSuccess)
                    return result;

                // Check if error is retryable
                if (result.Error?.IsRetryable == true && attemptCount < _maxRetries)
                {
                    _logger?.LogWarning(
                        "Operation failed (attempt {Attempt}/{MaxRetries}). Retrying in {Delay}ms. Error: {Error}",
                        attemptCount,
                        _maxRetries,
                        delay.TotalMilliseconds,
                        result.Error.Message);

                    await Task.Delay(delay);
                    delay = TimeSpan.FromMilliseconds(delay.TotalMilliseconds * _backoffMultiplier);
                    continue;
                }

                // Not retryable or max retries reached
                return result;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Unexpected exception during retry execution");

                if (attemptCount < _maxRetries && IsTransientException(ex))
                {
                    await Task.Delay(delay);
                    delay = TimeSpan.FromMilliseconds(delay.TotalMilliseconds * _backoffMultiplier);
                    continue;
                }

                return Result<T>.Failure(new GenericException(
                    ex.Message,
                    "Operation failed after multiple retries.",
                    ex));
            }
        }
    }

    /// <summary>
    /// Execute an action without a return value
    /// </summary>
    public async Task ExecuteAsync(Func<Task> action)
    {
        await ExecuteAsync(async () =>
        {
            await action();
            return true;
        });
    }

    private static bool IsTransientException(Exception ex)
    {
        // Check for transient exceptions that should be retried
        var typeName = ex.GetType().Name;
        return typeName.Contains("Timeout") ||
               typeName.Contains("Network") ||
               typeName.Contains("Socket") ||
               typeName.Contains("Http");
    }
}
