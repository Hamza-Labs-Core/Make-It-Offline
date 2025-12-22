using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for calculating file hashes
/// </summary>
public class HashService : IHashService
{
    private readonly ILoggerService _logger;

    public HashService(ILoggerService logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<string?> CalculateSha256Async(string filePath, CancellationToken cancellationToken = default)
    {
        return await CalculateHashAsync(filePath, SHA256.Create(), "SHA256", cancellationToken);
    }

    /// <inheritdoc />
    public async Task<string?> CalculateMd5Async(string filePath, CancellationToken cancellationToken = default)
    {
        return await CalculateHashAsync(filePath, MD5.Create(), "MD5", cancellationToken);
    }

    private async Task<string?> CalculateHashAsync(
        string filePath,
        HashAlgorithm algorithm,
        string algorithmName,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            _logger.LogWarning("Hash calculation requested for null or empty file path");
            return null;
        }

        if (!File.Exists(filePath))
        {
            _logger.LogWarning("Hash calculation requested for non-existent file: {FilePath}", filePath);
            return null;
        }

        try
        {
            _logger.LogDebug("Calculating {Algorithm} hash for file: {FilePath}", algorithmName, filePath);

            using (algorithm)
            using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 4096, useAsync: true))
            {
                var hashBytes = await algorithm.ComputeHashAsync(stream, cancellationToken);
                var hashString = BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();

                _logger.LogDebug("{Algorithm} hash calculated successfully: {Hash}", algorithmName, hashString);
                return hashString;
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Hash calculation cancelled for file: {FilePath}", filePath);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating {Algorithm} hash for file: {FilePath}", algorithmName, filePath);
            return null;
        }
    }
}
