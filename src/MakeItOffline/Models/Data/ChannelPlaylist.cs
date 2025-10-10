namespace MakeItOffline.Avalonia.Models.Data;

/// <summary>
/// Join table for many-to-many relationship between Channels and Playlists
/// </summary>
public class ChannelPlaylist
{
    public int ChannelId { get; set; }
    public required Channel Channel { get; set; }

    public int PlaylistId { get; set; }
    public required Playlist Playlist { get; set; }
}
