namespace MakeItOffline.Avalonia.Models;

/// <summary>Whether a library folder holds a channel or a playlist.</summary>
public enum LibraryFolderSourceKind
{
    Channel,
    Playlist
}

/// <summary>
/// A channel or playlist grouped in a library folder. The folder shows all of its videos, including those downloaded later.
/// Library folders exist inside the app only; nothing on disk is moved.
/// </summary>
public sealed record LibraryFolderSource(LibraryFolderSourceKind Kind, int Id, string Name, int FolderId);
