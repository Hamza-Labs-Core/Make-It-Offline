using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.ViewModels;

/// <summary>
/// A channel or playlist shown in the library folder tree, under the folder it is grouped in.
/// </summary>
public sealed class LibraryFolderSourceViewModel : ViewModelBase
{
    public LibraryFolderSourceViewModel(LibraryFolderSource source, FolderViewModel folder)
    {
        Source = source;
        Folder = folder;
    }

    public LibraryFolderSource Source { get; }

    /// <summary>The library folder it is in.</summary>
    public FolderViewModel Folder { get; }

    public int Id => Source.Id;

    public string Name => Source.Name;

    public bool IsChannel => Source.Kind == LibraryFolderSourceKind.Channel;

    /// <summary>"Channel" or "Playlist", for the tooltip and the result text.</summary>
    public string KindName => IsChannel ? "Channel" : "Playlist";

    /// <summary>A channel or playlist has nothing inside it in the tree; kept for the tree's item style.</summary>
    public bool IsExpanded { get; set; }

    public string ToolTip => $"{KindName} \"{Name}\": all of its videos are in this library folder, also ones downloaded later.";
}
