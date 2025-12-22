using System;

namespace MakeItOffline.Avalonia.Models;

/// <summary>
/// Progress information for batch operations
/// Reports progress as operations are performed on multiple items
/// </summary>
public class BatchOperationProgress
{
    /// <summary>
    /// Total number of items to process
    /// </summary>
    public int TotalItems { get; set; }

    /// <summary>
    /// Number of items completed so far
    /// </summary>
    public int CompletedItems { get; set; }

    /// <summary>
    /// Current item being processed (e.g., video title)
    /// </summary>
    public string? CurrentItem { get; set; }

    /// <summary>
    /// Status message (e.g., "Deleting videos...", "Adding tags...")
    /// </summary>
    public string? Status { get; set; }

    /// <summary>
    /// Percentage completed (0-100)
    /// </summary>
    public double PercentageComplete => TotalItems > 0 ? (CompletedItems * 100.0 / TotalItems) : 0;

    /// <summary>
    /// Whether the operation is complete
    /// </summary>
    public bool IsComplete => CompletedItems >= TotalItems;

    /// <summary>
    /// Number of items remaining
    /// </summary>
    public int RemainingItems => Math.Max(0, TotalItems - CompletedItems);
}
