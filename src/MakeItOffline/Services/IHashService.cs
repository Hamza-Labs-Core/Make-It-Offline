using System.Threading;
using System.Threading.Tasks;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for calculating file hashes
/// </summary>
public interface IHashService
{
    /// <summary>
    /// Calculate SHA256 hash of a file asynchronously
    /// </summary>
    /// <param name="filePath">Path to the file</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Hexadecimal hash string, or null if file doesn't exist</returns>
    Task<string?> CalculateSha256Async(string filePath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Calculate MD5 hash of a file asynchronously
    /// </summary>
    /// <param name="filePath">Path to the file</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Hexadecimal hash string, or null if file doesn't exist</returns>
    Task<string?> CalculateMd5Async(string filePath, CancellationToken cancellationToken = default);
}
