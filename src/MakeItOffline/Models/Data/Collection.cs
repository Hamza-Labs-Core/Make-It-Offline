using System;
using System.Collections.Generic;

namespace MakeItOffline.Avalonia.Models.Data;

/// <summary>
/// Entity representing a custom collection/playlist of videos
/// Allows users to organize videos into custom groups beyond channels and playlists
/// </summary>
public class Collection
{
    /// <summary>
    /// Primary key
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Collection name (required)
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Optional description of the collection
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Optional color for UI display (hex format: #RRGGBB)
    /// </summary>
    public string? Color { get; set; }

    /// <summary>
    /// When the collection was created
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// When the collection was last updated
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Many-to-many relationship with videos
    /// A collection can contain multiple videos, and a video can belong to multiple collections
    /// </summary>
    public ICollection<Video> Videos { get; set; } = new List<Video>();
}
