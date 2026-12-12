using System.IO;
using Avalonia.Platform.Storage;
using MakeItOffline.Avalonia.ViewModels.Settings;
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
        {
            viewModel.Storage.EnsureDrivesLoaded();
            viewModel.SettingsScreen.Databases?.Refresh();
        }
    }

    private static readonly FilePickerFileType DatabaseFile = new("SQLite database") { Patterns = ["*.db", "*.sqlite", "*.sqlite3"] };

    private async void BrowseDatabase_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: DatabaseProfilesViewModel vm } || TopLevel.GetTopLevel(this) is not { } top) return;
        var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Choose a new database location", DefaultExtension = "db", FileTypeChoices = [DatabaseFile]
        });
        if (file?.TryGetLocalPath() is { } path) vm.Location = path;
    }

    private async void AddDatabase_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: DatabaseProfilesViewModel vm } || TopLevel.GetTopLevel(this) is not { } top) return;
        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Add an existing database", FileTypeFilter = [DatabaseFile], AllowMultiple = false
        });
        if (files.Count > 0 && files[0].TryGetLocalPath() is { } path) await vm.AddAsync(path);
    }

    private void OpenDataFolder_Click(object? sender, RoutedEventArgs e) =>
        FolderOpener.Open(Path.GetDirectoryName(MakeItOfflineDbContext.DatabasePath));
}
