using System.Collections.Generic;
using System.Threading.Tasks;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service interface for batch importing URLs from files
/// </summary>
public interface IBatchImportService
{
    /// <summary>
    /// Parses URLs from a file (supports .txt and .csv formats)
    /// </summary>
    /// <param name="filePath">Path to the file containing URLs</param>
    /// <returns>List of valid, unique URLs</returns>
    /// <exception cref="System.IO.FileNotFoundException">Thrown when the file does not exist</exception>
    /// <exception cref="System.ArgumentNullException">Thrown when filePath is null</exception>
    Task<List<string>> ParseUrlFileAsync(string filePath);

    /// <summary>
    /// Parses URLs from raw text input (one URL per line)
    /// </summary>
    /// <param name="text">Text containing URLs, one per line</param>
    /// <returns>List of valid, unique URLs</returns>
    /// <exception cref="System.ArgumentNullException">Thrown when text is null</exception>
    Task<List<string>> ParseUrlTextAsync(string text);

    /// <summary>
    /// Validates if a string is a valid HTTP/HTTPS URL
    /// </summary>
    /// <param name="url">URL to validate</param>
    /// <returns>True if the URL is valid, false otherwise</returns>
    bool IsValidUrl(string url);
}
