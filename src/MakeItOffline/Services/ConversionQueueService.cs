using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Common;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for managing a queue of video conversion jobs with background processing
/// </summary>
public class ConversionQueueService : IConversionQueueService
{
    private readonly IConversionService _conversionService;
    private readonly ILoggerService _logger;
    private readonly List<ConversionJob> _jobs;
    private readonly SemaphoreSlim _queueLock;
    private readonly CancellationTokenSource _processingCts;
    private Task? _processingTask;
    private bool _isProcessing;

    public event EventHandler<ConversionJobEventArgs>? JobStatusChanged;
    public event EventHandler<ConversionJobEventArgs>? JobProgressChanged;

    public ConversionQueueService(
        IConversionService conversionService,
        ILoggerService logger)
    {
        _conversionService = conversionService;
        _logger = logger;
        _jobs = new List<ConversionJob>();
        _queueLock = new SemaphoreSlim(1, 1);
        _processingCts = new CancellationTokenSource();
        _isProcessing = false;

        _logger.LogInformation("ConversionQueueService initialized successfully");
    }

    /// <summary>
    /// Queue a video for conversion by database ID
    /// </summary>
    public async Task<Guid> QueueConversionAsync(int videoId, ConversionPreset preset)
    {
        if (preset == null)
        {
            throw new ArgumentNullException(nameof(preset));
        }

        _logger.LogInformation("Queuing conversion by video ID: VideoId={VideoId}, Preset={PresetName}",
            videoId, preset.Name);

        var job = new ConversionJob
        {
            VideoId = videoId,
            InputPath = string.Empty, // Will be resolved when processing
            OutputPath = string.Empty, // Will be resolved when processing
            Preset = preset
        };

        await _queueLock.WaitAsync();
        try
        {
            _jobs.Add(job);
            _logger.LogDebug("Job added to queue: JobId={JobId}, QueueSize={QueueSize}",
                job.Id, _jobs.Count);
        }
        finally
        {
            _queueLock.Release();
        }

        RaiseJobStatusChanged(job);
        return job.Id;
    }

    /// <summary>
    /// Queue a file for conversion
    /// </summary>
    public async Task<Guid> QueueConversionAsync(string inputPath, string outputPath, ConversionPreset preset)
    {
        if (string.IsNullOrWhiteSpace(inputPath))
        {
            throw new ArgumentException("Input path cannot be null or empty", nameof(inputPath));
        }

        if (string.IsNullOrWhiteSpace(outputPath))
        {
            throw new ArgumentException("Output path cannot be null or empty", nameof(outputPath));
        }

        if (preset == null)
        {
            throw new ArgumentNullException(nameof(preset));
        }

        _logger.LogInformation("Queuing conversion: InputPath={InputPath}, OutputPath={OutputPath}, Preset={PresetName}",
            inputPath, outputPath, preset.Name);

        var job = new ConversionJob
        {
            VideoId = 0,
            InputPath = inputPath,
            OutputPath = outputPath,
            Preset = preset
        };

        await _queueLock.WaitAsync();
        try
        {
            _jobs.Add(job);
            _logger.LogDebug("Job added to queue: JobId={JobId}, QueueSize={QueueSize}",
                job.Id, _jobs.Count);
        }
        finally
        {
            _queueLock.Release();
        }

        RaiseJobStatusChanged(job);
        return job.Id;
    }

    /// <summary>
    /// Get the current status of all conversion jobs
    /// </summary>
    public async Task<List<ConversionJob>> GetQueueStatusAsync()
    {
        await _queueLock.WaitAsync();
        try
        {
            return new List<ConversionJob>(_jobs);
        }
        finally
        {
            _queueLock.Release();
        }
    }

    /// <summary>
    /// Get a specific conversion job by ID
    /// </summary>
    public async Task<ConversionJob?> GetJobAsync(Guid jobId)
    {
        await _queueLock.WaitAsync();
        try
        {
            return _jobs.FirstOrDefault(j => j.Id == jobId);
        }
        finally
        {
            _queueLock.Release();
        }
    }

    /// <summary>
    /// Cancel a queued or in-progress conversion
    /// </summary>
    public async Task<bool> CancelConversionAsync(Guid jobId)
    {
        _logger.LogInformation("Cancelling conversion job: JobId={JobId}", jobId);

        await _queueLock.WaitAsync();
        try
        {
            var job = _jobs.FirstOrDefault(j => j.Id == jobId);
            if (job == null)
            {
                _logger.LogWarning("Job not found for cancellation: JobId={JobId}", jobId);
                return false;
            }

            if (job.Status == ConversionStatus.Completed ||
                job.Status == ConversionStatus.Failed ||
                job.Status == ConversionStatus.Cancelled)
            {
                _logger.LogWarning("Cannot cancel job that is already finished: JobId={JobId}, Status={Status}",
                    jobId, job.Status);
                return false;
            }

            job.MarkCancelled();

            // If the job is currently converting, cancel it through the conversion service
            if (job.Status == ConversionStatus.Converting)
            {
                await _conversionService.CancelConversionAsync(job.Id);
            }

            _logger.LogInformation("Job cancelled successfully: JobId={JobId}", jobId);
            RaiseJobStatusChanged(job);
            return true;
        }
        finally
        {
            _queueLock.Release();
        }
    }

    /// <summary>
    /// Remove a completed, failed, or cancelled job from the queue
    /// </summary>
    public async Task<bool> RemoveJobAsync(Guid jobId)
    {
        _logger.LogDebug("Removing job from queue: JobId={JobId}", jobId);

        await _queueLock.WaitAsync();
        try
        {
            var job = _jobs.FirstOrDefault(j => j.Id == jobId);
            if (job == null)
            {
                return false;
            }

            // Don't allow removing active jobs
            if (job.Status == ConversionStatus.Queued || job.Status == ConversionStatus.Converting)
            {
                _logger.LogWarning("Cannot remove active job: JobId={JobId}, Status={Status}",
                    jobId, job.Status);
                return false;
            }

            _jobs.Remove(job);
            _logger.LogInformation("Job removed from queue: JobId={JobId}, QueueSize={QueueSize}",
                jobId, _jobs.Count);
            return true;
        }
        finally
        {
            _queueLock.Release();
        }
    }

    /// <summary>
    /// Clear all completed jobs from the queue
    /// </summary>
    public async Task<int> ClearCompletedJobsAsync()
    {
        _logger.LogInformation("Clearing completed jobs from queue");

        await _queueLock.WaitAsync();
        try
        {
            var completedJobs = _jobs.Where(j =>
                j.Status == ConversionStatus.Completed ||
                j.Status == ConversionStatus.Failed ||
                j.Status == ConversionStatus.Cancelled).ToList();

            foreach (var job in completedJobs)
            {
                _jobs.Remove(job);
            }

            _logger.LogInformation("Cleared {Count} completed jobs, QueueSize={QueueSize}",
                completedJobs.Count, _jobs.Count);

            return completedJobs.Count;
        }
        finally
        {
            _queueLock.Release();
        }
    }

    /// <summary>
    /// Start processing the conversion queue (background processing)
    /// </summary>
    public async Task StartProcessingAsync()
    {
        if (_isProcessing)
        {
            _logger.LogWarning("Processing is already running");
            return;
        }

        _logger.LogInformation("Starting conversion queue processing");
        _isProcessing = true;

        _processingTask = Task.Run(async () =>
        {
            while (!_processingCts.Token.IsCancellationRequested)
            {
                try
                {
                    // Get next queued job
                    ConversionJob? nextJob = null;

                    await _queueLock.WaitAsync(_processingCts.Token);
                    try
                    {
                        nextJob = _jobs.FirstOrDefault(j => j.Status == ConversionStatus.Queued);
                    }
                    finally
                    {
                        _queueLock.Release();
                    }

                    if (nextJob != null)
                    {
                        await ProcessJobAsync(nextJob);
                    }
                    else
                    {
                        // No jobs in queue, wait a bit
                        await Task.Delay(1000, _processingCts.Token);
                    }
                }
                catch (OperationCanceledException)
                {
                    // Normal cancellation
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in queue processing loop: ErrorType={ErrorType}, Message={Message}",
                        ex.GetType().Name, ex.Message);

                    // Wait before retrying
                    await Task.Delay(5000, _processingCts.Token);
                }
            }

            _logger.LogInformation("Conversion queue processing stopped");
        }, _processingCts.Token);

        await Task.CompletedTask;
    }

    /// <summary>
    /// Stop processing the conversion queue
    /// </summary>
    public async Task StopProcessingAsync()
    {
        if (!_isProcessing)
        {
            return;
        }

        _logger.LogInformation("Stopping conversion queue processing");
        _isProcessing = false;

        _processingCts.Cancel();

        if (_processingTask != null)
        {
            try
            {
                await _processingTask;
            }
            catch (OperationCanceledException)
            {
                // Expected
            }
        }

        _logger.LogInformation("Conversion queue processing stopped successfully");
    }

    /// <summary>
    /// Process a single conversion job
    /// </summary>
    private async Task ProcessJobAsync(ConversionJob job)
    {
        using var activity = new LibraryActivity();
        var stopwatch = Stopwatch.StartNew();
        _logger.LogInformation("Processing conversion job: JobId={JobId}, Preset={PresetName}",
            job.Id, job.Preset.Name);

        job.MarkStarted();
        RaiseJobStatusChanged(job);

        try
        {
            // Set up progress reporter
            using var progress = new OperationProgress<double>(p =>
            {
                job.UpdateProgress(p);
                RaiseJobProgressChanged(job);
            });

            // Execute conversion
            string outputPath;
            if (job.VideoId > 0)
            {
                outputPath = await _conversionService.ConvertVideoAsync(
                    job.VideoId,
                    job.Preset,
                    progress,
                    _processingCts.Token);
            }
            else
            {
                outputPath = await _conversionService.ConvertVideoAsync(
                    job.InputPath,
                    job.OutputPath,
                    job.Preset,
                    progress,
                    _processingCts.Token);
            }

            stopwatch.Stop();

            job.MarkCompleted();

            _logger.LogPerformance("ProcessConversionJob", stopwatch.Elapsed, new
            {
                JobId = job.Id,
                VideoId = job.VideoId,
                PresetName = job.Preset.Name,
                OutputPath = outputPath
            });

            _logger.LogInformation("Conversion job completed successfully: JobId={JobId}, Duration={Duration}s",
                job.Id, stopwatch.Elapsed.TotalSeconds);

            RaiseJobStatusChanged(job);
        }
        catch (OperationCanceledException)
        {
            stopwatch.Stop();
            job.MarkCancelled();

            _logger.LogWarning("Conversion job cancelled: JobId={JobId}, Duration={Duration}s",
                job.Id, stopwatch.Elapsed.TotalSeconds);

            RaiseJobStatusChanged(job);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            job.MarkFailed(ex.Message);

            _logger.LogError(ex, "Conversion job failed: JobId={JobId}, Duration={Duration}s, ErrorType={ErrorType}, Message={Message}",
                job.Id, stopwatch.Elapsed.TotalSeconds, ex.GetType().Name, ex.Message);

            RaiseJobStatusChanged(job);
        }
    }

    /// <summary>
    /// Raise the JobStatusChanged event
    /// </summary>
    private void RaiseJobStatusChanged(ConversionJob job)
    {
        try
        {
            JobStatusChanged?.Invoke(this, new ConversionJobEventArgs { Job = job });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error raising JobStatusChanged event: JobId={JobId}, ErrorType={ErrorType}",
                job.Id, ex.GetType().Name);
        }
    }

    /// <summary>
    /// Raise the JobProgressChanged event
    /// </summary>
    private void RaiseJobProgressChanged(ConversionJob job)
    {
        try
        {
            JobProgressChanged?.Invoke(this, new ConversionJobEventArgs { Job = job });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error raising JobProgressChanged event: JobId={JobId}, ErrorType={ErrorType}",
                job.Id, ex.GetType().Name);
        }
    }
}
