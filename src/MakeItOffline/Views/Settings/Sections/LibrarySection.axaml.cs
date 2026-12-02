using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.Views.Settings.Sections;

/// <summary>Settings → Library &amp; storage: export and import, the data folder, the search index and backups.</summary>
public partial class LibrarySection : UserControl
{
    public LibrarySection()
    {
        InitializeComponent();
    }

    private void OpenDataFolder_Click(object? sender, RoutedEventArgs e) =>
        FolderOpener.Open(Path.GetDirectoryName(MakeItOfflineDbContext.DatabasePath));
}
