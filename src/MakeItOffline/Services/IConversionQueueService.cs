using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for managing a queue of video conversion jobs
/// </summary>
public interface IConversionQueueService
{
    /// <summary>
    /// Queue a video for conversion
    /// </summary>
    /// <param name="videoId">Video database ID</param>
    /// <param name="preset">Conversion preset to use</param>
    /// <returns>Conversion job ID</returns>
    Task<Guid> QueueConversionAsync(int videoId, ConversionPreset preset);

    /// <summary>
    /// Queue a file for conversion
    /// </summary>
    /// <param name="inputPath">Input file path</param>
    /// <param name="outputPath">Output file path</param>
    /// <param name="preset">Conversion preset to use</param>
    /// <returns>Conversion job ID</returns>
    Task<Guid> QueueConversionAsync(string inputPath, string outputPath, ConversionPreset preset);

    /// <summary>
    /// Get the current status of all conversion jobs
    /// </summary>
    /// <returns>List of all conversion jobs</returns>
    Task<List<ConversionJob>> GetQueueStatusAsync();

    /// <summary>
    /// Get a specific conversion job by ID
    /// </summary>
    /// <param name="jobId">Job ID</param>
    /// <returns>Conversion job or null if not found</returns>
    Task<ConversionJob?> GetJobAsync(Guid jobId);

    /// <summary>
    /// Cancel a queued or in-progress conversion
    /// </summary>
    /// <param name="jobId">Job ID</param>
    /// <returns>True if cancellation was successful</returns>
    Task<bool> CancelConversionAsync(Guid jobId);

    /// <summary>
    /// Remove a completed, failed, or cancelled job from the queue
    /// </summary>
    /// <param name="jobId">Job ID</param>
    /// <returns>True if removal was successful</returns>
    Task<bool> RemoveJobAsync(Guid jobId);

    /// <summary>
    /// Clear all completed jobs from the queue
    /// </summary>
    /// <returns>Number of jobs cleared</returns>
    Task<int> ClearCompletedJobsAsync();

    /// <summary>
    /// Start processing the conversion queue (background processing)
    /// </summary>
    Task StartProcessingAsync();

    /// <summary>
    /// Stop processing the conversion queue
    /// </summary>
    Task StopProcessingAsync();

    /// <summary>
    /// Event raised when a job's status changes
    /// </summary>
    event EventHandler<ConversionJobEventArgs>? JobStatusChanged;

    /// <summary>
    /// Event raised when a job's progress updates
    /// </summary>
    event EventHandler<ConversionJobEventArgs>? JobProgressChanged;
}

/// <summary>
/// Event arguments for conversion job events
/// </summary>
public class ConversionJobEventArgs : EventArgs
{
    /// <summary>
    /// The conversion job that triggered the event
    /// </summary>
    public required ConversionJob Job { get; init; }
}
