using System.Threading.Tasks;
using MakeItOffline.Models.Translation;

namespace MakeItOffline.Services.Translation;

/// <summary>
/// Interface for parsing and writing subtitle files in various formats
/// </summary>
public interface ISubtitleParser
{
    /// <summary>
    /// Check if parser supports the specified format
    /// </summary>
    /// <param name="format">File format extension (srt, vtt, ass, etc.)</param>
    /// <returns>True if format is supported</returns>
    bool SupportsFormat(string format);

    /// <summary>
    /// Parse subtitle file into structured document
    /// </summary>
    /// <param name="filePath">Path to subtitle file</param>
    /// <returns>Parsed subtitle document with entries and metadata</returns>
    Task<SubtitleDocument> ParseAsync(string filePath);

    /// <summary>
    /// Write subtitle document back to file preserving format and timing
    /// </summary>
    /// <param name="document">Subtitle document to write</param>
    /// <param name="filePath">Output file path</param>
    Task WriteAsync(SubtitleDocument document, string filePath);
}