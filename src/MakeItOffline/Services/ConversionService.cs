using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FFMpegCore;
using FFMpegCore.Enums;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for video and audio format conversion using FFmpeg
/// </summary>
public class ConversionService : IConversionService
{
    private readonly AppSettings _settings;
    private readonly IVideoRepository _videoRepository;
    private readonly ILoggerService _logger;
    private readonly ConcurrentDictionary<Guid, CancellationTokenSource> _activeConversions;

    public ConversionService(
        AppSettings settings,
        IVideoRepository videoRepository,
        ILoggerService logger)
    {
        _settings = settings;
        _videoRepository = videoRepository;
        _logger = logger;
        _activeConversions = new ConcurrentDictionary<Guid, CancellationTokenSource>();

        // Configure FFMpegCore to use the FFmpeg path from settings
        if (!string.IsNullOrEmpty(_settings.FFmpegPath))
        {
            GlobalFFOptions.Configure(options =>
            {
                options.BinaryFolder = Path.GetDirectoryName(_settings.FFmpegPath) ?? string.Empty;
            });
        }

        _logger.LogInformation("ConversionService initialized successfully: FFmpegPath={FFmpegPath}",
            _settings.FFmpegPath);
    }

    /// <summary>
    /// Convert a video by database ID using a conversion preset
    /// </summary>
    public async Task<string> ConvertVideoAsync(
        int videoId,
        ConversionPreset preset,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        _logger.LogInformation("Converting video by ID: VideoId={VideoId}, Preset={PresetName}",
            videoId, preset.Name);

        // Get video from database
        var video = await _videoRepository.GetByIdAsync(videoId);
        if (video == null)
        {
            _logger.LogError("Video not found: VideoId={VideoId}", videoId);
            throw new ArgumentException($"Video with ID {videoId} not found", nameof(videoId));
        }

        if (string.IsNullOrEmpty(video.FilePath) || !File.Exists(video.FilePath))
        {
            _logger.LogError("Video file not found or not yet downloaded: VideoId={VideoId}, FilePath={FilePath}",
                videoId, video.FilePath ?? "null");
            throw new ArgumentException($"Video with ID {videoId} has not been downloaded yet", nameof(videoId));
        }

        // Generate output path
        var inputPath = video.FilePath;
        var outputDirectory = Path.GetDirectoryName(inputPath) ?? _settings.DownloadFolder;
        var fileNameWithoutExt = Path.GetFileNameWithoutExtension(inputPath);
        var outputPath = Path.Combine(outputDirectory, $"{fileNameWithoutExt}_converted.{preset.OutputFormat}");

        _logger.LogDebug("Generated output path: InputPath={InputPath}, OutputPath={OutputPath}",
            inputPath, outputPath);

        return await ConvertVideoAsync(inputPath, outputPath, preset, progress, cancellationToken);
    }

    /// <summary>
    /// Convert a video file using a conversion preset
    /// </summary>
    public async Task<string> ConvertVideoAsync(
        string inputPath,
        string outputPath,
        ConversionPreset preset,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var conversionId = Guid.NewGuid();
        var stopwatch = Stopwatch.StartNew();

        _logger.LogInformation("Conversion started: ConversionId={ConversionId}, InputPath={InputPath}, OutputPath={OutputPath}, Preset={PresetName}",
            conversionId, inputPath, outputPath, preset.Name);

        // Validate inputs
        if (string.IsNullOrWhiteSpace(inputPath))
        {
            throw new ArgumentException("Input path cannot be null or empty", nameof(inputPath));
        }

        if (string.IsNullOrWhiteSpace(outputPath))
        {
            throw new ArgumentException("Output path cannot be null or empty", nameof(outputPath));
        }

        if (!File.Exists(inputPath))
        {
            _logger.LogError("Input file not found: InputPath={InputPath}", inputPath);
            throw new FileNotFoundException("Input file not found", inputPath);
        }

        if (!preset.IsValid())
        {
            _logger.LogError("Invalid conversion preset: PresetName={PresetName}", preset.Name);
            throw new ArgumentException("Invalid conversion preset", nameof(preset));
        }

        // Check cancellation before starting
        cancellationToken.ThrowIfCancellationRequested();

        // Create cancellation token source for this conversion
        var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _activeConversions.TryAdd(conversionId, cts);

        try
        {
            // Get input media info
            var mediaInfo = await FFProbe.AnalyseAsync(inputPath, null, cts.Token);
            var duration = mediaInfo.Duration;

            _logger.LogDebug("Input media analyzed: Duration={Duration}s, Width={Width}, Height={Height}, VideoCodec={VideoCodec}",
                duration.TotalSeconds,
                mediaInfo.PrimaryVideoStream?.Width ?? 0,
                mediaInfo.PrimaryVideoStream?.Height ?? 0,
                mediaInfo.PrimaryVideoStream?.CodecName ?? "none");

            // Build FFmpeg arguments based on preset
            var processor = FFMpegArguments
                .FromFileInput(inputPath, true, options => options.WithCustomArgument("-hide_banner"))
                .OutputToFile(outputPath, true, options =>
                {
                    // Video codec
                    if (!string.IsNullOrEmpty(preset.VideoCodec))
                    {
                        options.WithVideoCodec(preset.VideoCodec);
                    }
                    else
                    {
                        // Audio-only conversion - remove video stream
                        options.WithCustomArgument("-vn");
                    }

                    // Audio codec
                    if (!string.IsNullOrEmpty(preset.AudioCodec))
                    {
                        options.WithAudioCodec(preset.AudioCodec);
                    }

                    // Video bitrate
                    if (!string.IsNullOrEmpty(preset.VideoBitrate))
                    {
                        options.WithCustomArgument($"-b:v {preset.VideoBitrate}");
                    }

                    // Audio bitrate
                    if (!string.IsNullOrEmpty(preset.AudioBitrate))
                    {
                        options.WithCustomArgument($"-b:a {preset.AudioBitrate}");
                    }

                    // Resolution
                    if (!string.IsNullOrEmpty(preset.Resolution))
                    {
                        var parts = preset.Resolution.Split('x');
                        if (parts.Length == 2 && int.TryParse(parts[0], out var width) && int.TryParse(parts[1], out var height))
                        {
                            options.WithVideoFilters(filter => filter.Scale(width, height));
                        }
                    }

                    // CRF (Constant Rate Factor)
                    if (preset.CRF.HasValue)
                    {
                        options.WithCustomArgument($"-crf {preset.CRF.Value}");
                    }

                    // Additional arguments
                    if (!string.IsNullOrEmpty(preset.AdditionalArgs))
                    {
                        options.WithCustomArgument(preset.AdditionalArgs);
                    }
                });

            // Set up progress tracking
            var lastProgress = 0.0;
            var lastLogTime = DateTime.UtcNow;

            processor.NotifyOnProgress(progressTime =>
            {
                if (duration.TotalSeconds > 0)
                {
                    var currentProgress = (progressTime.TotalSeconds / duration.TotalSeconds) * 100.0;
                    if (currentProgress > 100) currentProgress = 100;

                    progress?.Report(currentProgress);

                    // Log progress every 10% or every 10 seconds
                    var now = DateTime.UtcNow;
                    if (currentProgress - lastProgress >= 10 || (now - lastLogTime).TotalSeconds >= 10)
                    {
                        _logger.LogDebug("Conversion progress: ConversionId={ConversionId}, Progress={Progress}%",
                            conversionId, currentProgress);
                        lastProgress = currentProgress;
                        lastLogTime = now;
                    }
                }
            });

            // Execute conversion
            _logger.LogInformation("Starting FFmpeg conversion: ConversionId={ConversionId}", conversionId);

            var success = await processor.ProcessAsynchronously(throwOnError: true);

            stopwatch.Stop();

            if (success)
            {
                var outputFileInfo = new FileInfo(outputPath);

                _logger.LogPerformance("ConvertVideo", stopwatch.Elapsed, new
                {
                    ConversionId = conversionId,
                    InputPath = inputPath,
                    OutputPath = outputPath,
                    PresetName = preset.Name,
                    InputSize = new FileInfo(inputPath).Length,
                    OutputSize = outputFileInfo.Length,
                    Duration = duration.TotalSeconds
                });

                _logger.LogInformation("Conversion completed successfully: ConversionId={ConversionId}, OutputPath={OutputPath}, OutputSize={OutputSize}MB, ConversionTime={ConversionTime}s",
                    conversionId, outputPath, outputFileInfo.Length / 1024.0 / 1024.0, stopwatch.Elapsed.TotalSeconds);

                progress?.Report(100);
                return outputPath;
            }
            else
            {
                stopwatch.Stop();
                _logger.LogError("Conversion failed: ConversionId={ConversionId}, Duration={Duration}s",
                    conversionId, stopwatch.Elapsed.TotalSeconds);

                throw new InvalidOperationException("FFmpeg conversion failed");
            }
        }
        catch (OperationCanceledException)
        {
            stopwatch.Stop();
            _logger.LogWarning("Conversion cancelled: ConversionId={ConversionId}, Duration={Duration}s",
                conversionId, stopwatch.Elapsed.TotalSeconds);
            throw;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Conversion exception: ConversionId={ConversionId}, Duration={Duration}s, ErrorType={ErrorType}, Message={Message}",
                conversionId, stopwatch.Elapsed.TotalSeconds, ex.GetType().Name, ex.Message);
            throw;
        }
        finally
        {
            _activeConversions.TryRemove(conversionId, out _);
            cts.Dispose();
        }
    }

    /// <summary>
    /// Get supported video and audio formats from FFmpeg
    /// </summary>
    public async Task<Dictionary<string, string>> GetSupportedFormatsAsync()
    {
        _logger.LogDebug("Getting supported FFmpeg formats");

        await Task.CompletedTask;

        // Return common formats (FFMpegCore doesn't expose a direct API for this)
        var formats = new Dictionary<string, string>
        {
            { "mp4", "MPEG-4 Part 14 (widely compatible)" },
            { "mkv", "Matroska (open format, supports multiple tracks)" },
            { "webm", "WebM (web-optimized format)" },
            { "avi", "Audio Video Interleave (legacy format)" },
            { "mov", "QuickTime File Format" },
            { "wmv", "Windows Media Video" },
            { "flv", "Flash Video" },
            { "mp3", "MPEG Audio Layer III (audio only)" },
            { "m4a", "MPEG-4 Audio (audio only)" },
            { "aac", "Advanced Audio Coding (audio only)" },
            { "opus", "Opus Audio (audio only)" },
            { "flac", "Free Lossless Audio Codec (audio only)" },
            { "wav", "Waveform Audio File Format (audio only)" },
            { "ogg", "Ogg Vorbis (audio only)" }
        };

        _logger.LogDebug("Returned {Count} supported formats", formats.Count);
        return formats;
    }

    /// <summary>
    /// Get video file information (duration, resolution, codecs)
    /// </summary>
    public async Task<VideoFileInfo> GetVideoInfoAsync(string filePath)
    {
        _logger.LogDebug("Getting video info: FilePath={FilePath}", filePath);

        if (!File.Exists(filePath))
        {
            _logger.LogError("File not found: FilePath={FilePath}", filePath);
            throw new FileNotFoundException("File not found", filePath);
        }

        try
        {
            var mediaInfo = await FFProbe.AnalyseAsync(filePath);

            var videoStream = mediaInfo.PrimaryVideoStream;
            var audioStream = mediaInfo.PrimaryAudioStream;

            var info = new VideoFileInfo
            {
                Duration = mediaInfo.Duration,
                Width = videoStream?.Width ?? 0,
                Height = videoStream?.Height ?? 0,
                VideoCodec = videoStream?.CodecName,
                AudioCodec = audioStream?.CodecName,
                Format = mediaInfo.Format.FormatName,
                Bitrate = (long)mediaInfo.Format.BitRate,
                FileSize = new FileInfo(filePath).Length,
                FrameRate = videoStream?.FrameRate ?? 0
            };

            _logger.LogInformation("Video info retrieved: FilePath={FilePath}, Duration={Duration}s, Resolution={Width}x{Height}, VideoCodec={VideoCodec}, AudioCodec={AudioCodec}",
                filePath, info.Duration.TotalSeconds, info.Width, info.Height, info.VideoCodec, info.AudioCodec);

            return info;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get video info: FilePath={FilePath}, ErrorType={ErrorType}, Message={Message}",
                filePath, ex.GetType().Name, ex.Message);
            throw;
        }
    }

    /// <summary>
    /// Estimate the output file size for a conversion
    /// </summary>
    public async Task<long> EstimateOutputSizeAsync(string inputPath, ConversionPreset preset)
    {
        _logger.LogDebug("Estimating output size: InputPath={InputPath}, Preset={PresetName}",
            inputPath, preset.Name);

        if (!File.Exists(inputPath))
        {
            _logger.LogError("File not found: InputPath={InputPath}", inputPath);
            throw new FileNotFoundException("Input file not found", inputPath);
        }

        try
        {
            var mediaInfo = await FFProbe.AnalyseAsync(inputPath);
            var duration = mediaInfo.Duration.TotalSeconds;

            // Estimate based on bitrate
            long estimatedBitrate = 0;

            // Parse video bitrate if specified
            if (!string.IsNullOrEmpty(preset.VideoBitrate))
            {
                estimatedBitrate += ParseBitrate(preset.VideoBitrate);
            }
            else if (preset.CRF.HasValue && !string.IsNullOrEmpty(preset.VideoCodec))
            {
                // Estimate bitrate based on CRF
                // This is a rough approximation
                estimatedBitrate += EstimateBitrateFromCRF(preset.CRF.Value, mediaInfo.PrimaryVideoStream?.Width ?? 1920);
            }

            // Parse audio bitrate if specified
            if (!string.IsNullOrEmpty(preset.AudioBitrate))
            {
                estimatedBitrate += ParseBitrate(preset.AudioBitrate);
            }
            else if (!string.IsNullOrEmpty(preset.AudioCodec))
            {
                // Default audio bitrate estimate
                estimatedBitrate += 192_000; // 192 kbps
            }

            // Calculate estimated file size in bytes
            var estimatedSize = (long)((double)estimatedBitrate * duration / 8.0);

            _logger.LogInformation("Estimated output size: InputPath={InputPath}, EstimatedSize={EstimatedSize}MB, Bitrate={Bitrate}kbps",
                inputPath, estimatedSize / 1024.0 / 1024.0, estimatedBitrate / 1000);

            return estimatedSize;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to estimate output size: InputPath={InputPath}, ErrorType={ErrorType}, Message={Message}",
                inputPath, ex.GetType().Name, ex.Message);
            throw;
        }
    }

    /// <summary>
    /// Cancel an ongoing conversion by job ID
    /// </summary>
    public async Task<bool> CancelConversionAsync(Guid conversionId)
    {
        _logger.LogInformation("Cancelling conversion: ConversionId={ConversionId}", conversionId);

        if (_activeConversions.TryGetValue(conversionId, out var cts))
        {
            cts.Cancel();
            _logger.LogInformation("Conversion cancelled successfully: ConversionId={ConversionId}", conversionId);
            await Task.CompletedTask;
            return true;
        }

        _logger.LogWarning("Conversion not found for cancellation: ConversionId={ConversionId}", conversionId);
        await Task.CompletedTask;
        return false;
    }

    /// <summary>
    /// Check if FFmpeg is available and properly configured
    /// </summary>
    public async Task<bool> IsFFmpegAvailableAsync()
    {
        var stopwatch = Stopwatch.StartNew();
        _logger.LogDebug("Checking FFmpeg availability: FFmpegPath={FFmpegPath}", _settings.FFmpegPath);

        try
        {
            // Try to probe a simple operation to check if FFmpeg is available
            await Task.Run(() =>
            {
                try
                {
                    // Simple test - check if we can access FFMpeg
                    GlobalFFOptions.GetFFMpegBinaryPath();
                }
                catch
                {
                    throw new InvalidOperationException("FFmpeg not found");
                }
            });

            stopwatch.Stop();
            _logger.LogInformation("FFmpeg is available: CheckDuration={Duration}ms",
                stopwatch.ElapsedMilliseconds);
            return true;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "FFmpeg is NOT available: FFmpegPath={FFmpegPath}, CheckDuration={Duration}ms, ErrorType={ErrorType}, Message={Message}",
                _settings.FFmpegPath, stopwatch.ElapsedMilliseconds, ex.GetType().Name, ex.Message);
            return false;
        }
    }

    /// <summary>
    /// Parse bitrate string to bits per second
    /// </summary>
    private long ParseBitrate(string bitrate)
    {
        var trimmed = bitrate.Trim().ToLower();

        if (trimmed.EndsWith("m"))
        {
            if (double.TryParse(trimmed.TrimEnd('m'), out var megabits))
            {
                return (long)(megabits * 1_000_000);
            }
        }
        else if (trimmed.EndsWith("k"))
        {
            if (double.TryParse(trimmed.TrimEnd('k'), out var kilobits))
            {
                return (long)(kilobits * 1_000);
            }
        }
        else if (long.TryParse(trimmed, out var bits))
        {
            return bits;
        }

        // Default fallback
        return 2_000_000; // 2 Mbps
    }

    /// <summary>
    /// Estimate bitrate from CRF value
    /// </summary>
    private long EstimateBitrateFromCRF(int crf, int width)
    {
        // This is a rough estimation
        // Lower CRF = higher bitrate
        // Larger resolution = higher bitrate

        var baseBitrate = width switch
        {
            >= 3840 => 20_000_000, // 4K
            >= 1920 => 5_000_000,  // 1080p
            >= 1280 => 2_500_000,  // 720p
            _ => 1_000_000         // SD
        };

        // Adjust based on CRF (18-28 range is typical)
        var crfFactor = (51 - crf) / 51.0;
        return (long)(baseBitrate * crfFactor);
    }
}
