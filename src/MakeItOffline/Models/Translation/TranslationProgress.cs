using System;

namespace MakeItOffline.Models.Translation;

/// <summary>
/// Progress information for a translation operation
/// </summary>
public class TranslationProgress
{
    /// <summary>
    /// Progress percentage (0-100)
    /// </summary>
    public double PercentComplete { get; set; }

    /// <summary>
    /// Current status message
    /// </summary>
    public string? Message { get; set; }

    /// <summary>
    /// Current file being processed
    /// </summary>
    public string? CurrentFile { get; set; }

    /// <summary>
    /// Number of entries processed so far
    /// </summary>
    public int EntriesProcessed { get; set; }

    /// <summary>
    /// Total number of entries to process
    /// </summary>
    public int TotalEntries { get; set; }

    /// <summary>
    /// Characters processed so far
    /// </summary>
    public int CharactersProcessed { get; set; }

    /// <summary>
    /// Total characters to process
    /// </summary>
    public int TotalCharacters { get; set; }

    /// <summary>
    /// Characters retrieved from cache
    /// </summary>
    public int CachedCharacters { get; set; }

    /// <summary>
    /// Current translation phase
    /// </summary>
    public TranslationPhase Phase { get; set; }

    /// <summary>
    /// Time elapsed since start
    /// </summary>
    public TimeSpan ElapsedTime { get; set; }

    /// <summary>
    /// Estimated time remaining
    /// </summary>
    public TimeSpan? EstimatedTimeRemaining { get; set; }

    /// <summary>
    /// Cache hit rate percentage
    /// </summary>
    public double CacheHitRate => TotalCharacters > 0
        ? (double)CachedCharacters / TotalCharacters * 100
        : 0;
}

/// <summary>
/// Progress information for batch translation operation
/// </summary>
public class BatchTranslationProgress
{
    /// <summary>
    /// Progress percentage (0-100)
    /// </summary>
    public double PercentComplete { get; set; }

    /// <summary>
    /// Current status message
    /// </summary>
    public string? Message { get; set; }

    /// <summary>
    /// Number of files processed
    /// </summary>
    public int FilesProcessed { get; set; }

    /// <summary>
    /// Total number of files to process
    /// </summary>
    public int TotalFiles { get; set; }

    /// <summary>
    /// Current file being processed
    /// </summary>
    public string? CurrentFile { get; set; }

    /// <summary>
    /// Progress of current file (0-100)
    /// </summary>
    public double CurrentFileProgress { get; set; }
}

/// <summary>
/// Translation phases
/// </summary>
public enum TranslationPhase
{
    /// <summary>
    /// Initial setup
    /// </summary>
    Initializing,

    /// <summary>
    /// Parsing subtitle file
    /// </summary>
    Parsing,

    /// <summary>
    /// Deduplicating texts
    /// </summary>
    Deduplicating,

    /// <summary>
    /// Checking cache for existing translations
    /// </summary>
    CheckingCache,

    /// <summary>
    /// Translating texts via API
    /// </summary>
    Translating,

    /// <summary>
    /// Writing output file
    /// </summary>
    Writing,

    /// <summary>
    /// Translation completed
    /// </summary>
    Completed,

    /// <summary>
    /// Translation failed
    /// </summary>
    Failed
}
