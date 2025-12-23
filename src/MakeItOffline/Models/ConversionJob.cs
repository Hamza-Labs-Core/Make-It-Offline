using System;

namespace MakeItOffline.Avalonia.Models;

/// <summary>
/// Represents a video conversion job with status tracking
/// </summary>
public class ConversionJob
{
    /// <summary>
    /// Unique identifier for this conversion job
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// ID of the video being converted (from database)
    /// </summary>
    public int VideoId { get; set; }

    /// <summary>
    /// Input file path
    /// </summary>
    public required string InputPath { get; set; }

    /// <summary>
    /// Output file path
    /// </summary>
    public required string OutputPath { get; set; }

    /// <summary>
    /// Conversion preset to use
    /// </summary>
    public required ConversionPreset Preset { get; set; }

    /// <summary>
    /// Current status of the conversion
    /// </summary>
    public ConversionStatus Status { get; set; }

    /// <summary>
    /// Progress percentage (0-100)
    /// </summary>
    public double Progress { get; set; }

    /// <summary>
    /// When the conversion was queued
    /// </summary>
    public DateTime? QueuedAt { get; set; }

    /// <summary>
    /// When the conversion started
    /// </summary>
    public DateTime? StartedAt { get; set; }

    /// <summary>
    /// When the conversion completed (success or failure)
    /// </summary>
    public DateTime? CompletedAt { get; set; }

    /// <summary>
    /// Error message if conversion failed
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Duration of the conversion operation
    /// </summary>
    public TimeSpan? Duration => CompletedAt.HasValue && StartedAt.HasValue
        ? CompletedAt.Value - StartedAt.Value
        : null;

    /// <summary>
    /// Creates a new conversion job
    /// </summary>
    public ConversionJob()
    {
        Id = Guid.NewGuid();
        Status = ConversionStatus.Queued;
        Progress = 0;
        QueuedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Marks the job as started
    /// </summary>
    public void MarkStarted()
    {
        Status = ConversionStatus.Converting;
        StartedAt = DateTime.UtcNow;
        Progress = 0;
    }

    /// <summary>
    /// Marks the job as completed successfully
    /// </summary>
    public void MarkCompleted()
    {
        Status = ConversionStatus.Completed;
        CompletedAt = DateTime.UtcNow;
        Progress = 100;
    }

    /// <summary>
    /// Marks the job as failed with an error message
    /// </summary>
    public void MarkFailed(string errorMessage)
    {
        Status = ConversionStatus.Failed;
        CompletedAt = DateTime.UtcNow;
        ErrorMessage = errorMessage;
    }

    /// <summary>
    /// Marks the job as cancelled
    /// </summary>
    public void MarkCancelled()
    {
        Status = ConversionStatus.Cancelled;
        CompletedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Updates the conversion progress
    /// </summary>
    /// <param name="progress">Progress percentage (0-100)</param>
    public void UpdateProgress(double progress)
    {
        if (progress < 0) progress = 0;
        if (progress > 100) progress = 100;
        Progress = progress;
    }
}

/// <summary>
/// Status of a conversion job
/// </summary>
public enum ConversionStatus
{
    /// <summary>
    /// Job is waiting in queue
    /// </summary>
    Queued,

    /// <summary>
    /// Conversion is in progress
    /// </summary>
    Converting,

    /// <summary>
    /// Conversion completed successfully
    /// </summary>
    Completed,

    /// <summary>
    /// Conversion failed with an error
    /// </summary>
    Failed,

    /// <summary>
    /// Conversion was cancelled by user
    /// </summary>
    Cancelled
}
