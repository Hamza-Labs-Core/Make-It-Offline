using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for video and audio format conversion using FFmpeg
/// </summary>
public interface IConversionService
{
    /// <summary>
    /// Convert a video by database ID using a conversion preset
    /// </summary>
    /// <param name="videoId">Video database ID</param>
    /// <param name="preset">Conversion preset to use</param>
    /// <param name="progress">Progress reporter (0-100)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Path to the converted file</returns>
    Task<string> ConvertVideoAsync(
        int videoId,
        ConversionPreset preset,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Convert a video file using a conversion preset
    /// </summary>
    /// <param name="inputPath">Input file path</param>
    /// <param name="outputPath">Output file path</param>
    /// <param name="preset">Conversion preset to use</param>
    /// <param name="progress">Progress reporter (0-100)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Path to the converted file</returns>
    Task<string> ConvertVideoAsync(
        string inputPath,
        string outputPath,
        ConversionPreset preset,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get supported video and audio formats from FFmpeg
    /// </summary>
    /// <returns>Dictionary of format names and descriptions</returns>
    Task<Dictionary<string, string>> GetSupportedFormatsAsync();

    /// <summary>
    /// Get video file information (duration, resolution, codecs)
    /// </summary>
    /// <param name="filePath">Path to video file</param>
    /// <returns>Video file information</returns>
    Task<VideoFileInfo> GetVideoInfoAsync(string filePath);

    /// <summary>
    /// Estimate the output file size for a conversion
    /// </summary>
    /// <param name="inputPath">Input file path</param>
    /// <param name="preset">Conversion preset</param>
    /// <returns>Estimated output size in bytes</returns>
    Task<long> EstimateOutputSizeAsync(string inputPath, ConversionPreset preset);

    /// <summary>
    /// Cancel an ongoing conversion by job ID
    /// </summary>
    /// <param name="conversionId">Conversion job ID</param>
    /// <returns>True if cancellation was successful</returns>
    Task<bool> CancelConversionAsync(Guid conversionId);

    /// <summary>
    /// Check if FFmpeg is available and properly configured
    /// </summary>
    /// <returns>True if FFmpeg is available</returns>
    Task<bool> IsFFmpegAvailableAsync();
}

/// <summary>
/// Information about a video file
/// </summary>
public class VideoFileInfo
{
    /// <summary>
    /// Duration of the video
    /// </summary>
    public TimeSpan Duration { get; set; }

    /// <summary>
    /// Video width in pixels
    /// </summary>
    public int Width { get; set; }

    /// <summary>
    /// Video height in pixels
    /// </summary>
    public int Height { get; set; }

    /// <summary>
    /// Video codec name
    /// </summary>
    public string? VideoCodec { get; set; }

    /// <summary>
    /// Audio codec name
    /// </summary>
    public string? AudioCodec { get; set; }

    /// <summary>
    /// Container format
    /// </summary>
    public string? Format { get; set; }

    /// <summary>
    /// Total bitrate in bits per second
    /// </summary>
    public long Bitrate { get; set; }

    /// <summary>
    /// File size in bytes
    /// </summary>
    public long FileSize { get; set; }

    /// <summary>
    /// Frame rate (frames per second)
    /// </summary>
    public double FrameRate { get; set; }
}
