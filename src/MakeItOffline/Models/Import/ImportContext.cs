using System;
using System.Collections.Generic;
using MakeItOffline.Avalonia.Services.Import;

namespace MakeItOffline.Avalonia.Models.Import;

/// <summary>
/// Context for tracking import operations with correlation ID
/// Enables correlation of all log entries for a single import operation in Splunk
/// </summary>
public class ImportContext
{
    /// <summary>
    /// Unique identifier for this import operation (correlation ID for Splunk)
    /// </summary>
    public Guid ImportId { get; }

    /// <summary>
    /// Source file path being imported
    /// </summary>
    public string SourceFilePath { get; }

    /// <summary>
    /// When the import started
    /// </summary>
    public DateTime StartTime { get; }

    /// <summary>
    /// Current phase of the import
    /// </summary>
    public ImportPhase CurrentPhase { get; set; }

    /// <summary>
    /// User who initiated the import (optional)
    /// </summary>
    public string? User { get; }

    public ImportContext(string sourceFilePath, string? user = null)
    {
        ImportId = Guid.NewGuid();
        SourceFilePath = sourceFilePath;
        StartTime = DateTime.UtcNow;
        CurrentPhase = ImportPhase.NotStarted;
        User = user ?? Environment.UserName;
    }

    /// <summary>
    /// Create a log scope with import context properties
    /// Usage: using var scope = context.CreateLogScope(logger);
    /// </summary>
    public IDisposable CreateLogScope(Microsoft.Extensions.Logging.ILogger logger)
    {
        return logger.BeginScope(new Dictionary<string, object>
        {
            ["ImportId"] = ImportId,
            ["ImportSource"] = SourceFilePath,
            ["ImportUser"] = User ?? "Unknown"
        });
    }
}
