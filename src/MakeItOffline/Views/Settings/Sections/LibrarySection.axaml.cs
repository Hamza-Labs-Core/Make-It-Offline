using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.Views.Settings.Sections;

/// <summary>Settings → Library &amp; storage: export and import, the data folder, the search index, backups and storage.</summary>
public partial class LibrarySection : UserControl
{
    public LibrarySection()
    {
        InitializeComponent();
    }

    /// <summary>The Storage group reads the drives when the page is first shown, never at startup.</summary>
    protected override void OnAttachedToVisualTree(global::Avalonia.VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (DataContext is ViewModels.MainWindowViewModel viewModel)
            viewModel.Storage.EnsureDrivesLoaded();
    }

    private void OpenDataFolder_Click(object? sender, RoutedEventArgs e) =>
        FolderOpener.Open(Path.GetDirectoryName(MakeItOfflineDbContext.DatabasePath));
}
