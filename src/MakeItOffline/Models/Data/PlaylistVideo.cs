using System;

namespace MakeItOffline.Avalonia.Models.Data;

/// <summary>
/// Join table for many-to-many relationship between Playlists and Videos
/// </summary>
public class PlaylistVideo
{
    public int PlaylistId { get; set; }
    public required Playlist Playlist { get; set; }

    public int VideoId { get; set; }
    public required Video Video { get; set; }

    public int Position { get; set; }
    public DateTime AddedAt { get; set; }
}
