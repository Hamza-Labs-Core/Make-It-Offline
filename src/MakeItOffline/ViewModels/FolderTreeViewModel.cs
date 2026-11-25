using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.ViewModels;

/// <summary>
/// ViewModel for managing the entire folder tree
/// Handles folder hierarchy display and operations
/// </summary>
public partial class FolderTreeViewModel : ViewModelBase
{
    private readonly IFolderRepository _folderRepository;
    private readonly ILoggerService _logger;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFolders))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private ObservableCollection<FolderViewModel> _rootFolders = new();

    /// <summary>
    /// Whether any folders exist in the tree
    /// </summary>
    public bool HasFolders => RootFolders.Count > 0;

    partial void OnRootFoldersChanged(ObservableCollection<FolderViewModel> value) => WatchFolders(value);

    private void WatchFolders(ObservableCollection<FolderViewModel> value)
    {
        value.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasFolders));
            OnPropertyChanged(nameof(IsEmpty));
        };
    }

    /// <summary>
    /// Whether the folder tree is empty (no folders)
    /// </summary>
    public bool IsEmpty => RootFolders.Count == 0 && !IsLoading;

    [ObservableProperty]
    private FolderViewModel? _selectedFolder;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private ObservableCollection<FolderViewModel> _searchResults = new();

    [ObservableProperty]
    private bool _showSearchResults;

    public FolderTreeViewModel() : this(null)
    {
    }

    public FolderTreeViewModel(IFolderRepository? folderRepository)
    {
        _logger = LoggerService.ForContext<FolderTreeViewModel>();
        _folderRepository = folderRepository ?? throw new ArgumentNullException(nameof(folderRepository));

        WatchFolders(RootFolders);
        _ = LoadFoldersAsync();
    }

    /// <summary>
    /// Load the folder tree from database
    /// </summary>
    [RelayCommand]
    private async Task LoadFoldersAsync()
    {
        IsLoading = true;

        try
        {
            var folders = await _folderRepository.GetFolderTreeAsync();

            RootFolders.Clear();

            foreach (var folder in folders)
            {
                var folderVm = new FolderViewModel(folder);
                RootFolders.Add(folderVm);
            }

            _logger.LogInformation("Loaded {Count} root folders", RootFolders.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading folder tree");
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>
    /// Create a new folder
    /// </summary>
    [RelayCommand]
    private async Task CreateFolderAsync(int? parentFolderId = null)
    {
        try
        {
            var newFolder = new Folder
            {
                Name = "New Folder",
                ParentFolderId = parentFolderId,
                Color = "#3B82F6",
                Icon = "Folder"
            };

            newFolder = await _folderRepository.AddAsync(newFolder);

            var newFolderVm = new FolderViewModel(newFolder);

            if (parentFolderId.HasValue)
            {
                var parentVm = FindFolder(parentFolderId.Value);
                if (parentVm != null)
                {
                    parentVm.AddChild(newFolderVm);
                    parentVm.IsExpanded = true;
                }
            }
            else
            {
                RootFolders.Add(newFolderVm);
            }

            SelectedFolder = newFolderVm;

            _logger.LogInformation("Created new folder: {Name}", newFolder.Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating folder");
        }
    }

    /// <summary>
    /// Rename a folder
    /// </summary>
    [RelayCommand]
    private async Task RenameFolderAsync(FolderViewModel? folder = null)
    {
        folder ??= SelectedFolder;
        if (folder == null)
            return;

        try
        {
            var folderModel = folder.ToModel();
            await _folderRepository.UpdateAsync(folderModel);

            _logger.LogInformation("Renamed folder to: {Name}", folder.Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error renaming folder: {FolderId}", folder.Id);
        }
    }

    /// <summary>
    /// Delete a folder
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanDeleteFolder))]
    private async Task DeleteFolderAsync(FolderViewModel? folder = null)
    {
        folder ??= SelectedFolder;
        if (folder == null)
            return;

        try
        {
            await _folderRepository.DeleteAsync(folder.Id, null, false);

            if (folder.Parent != null)
            {
                folder.Parent.RemoveChild(folder);
            }
            else
            {
                RootFolders.Remove(folder);
            }

            SelectedFolder = null;

            _logger.LogInformation("Deleted folder: {Name}", folder.Name);

            // Its subfolders are kept, and move up
            await LoadFoldersAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting folder: {FolderId}", folder.Id);
        }
    }

    private bool CanDeleteFolder(FolderViewModel? folder) => (folder ?? SelectedFolder) != null;

    /// <summary>
    /// Move a folder to a new parent
    /// </summary>
    public async Task MoveFolderAsync(int folderId, int? newParentFolderId)
    {
        try
        {
            var folder = FindFolder(folderId);
            if (folder == null)
                return;

            await _folderRepository.MoveAsync(folderId, newParentFolderId);

            if (folder.Parent != null)
            {
                folder.Parent.RemoveChild(folder);
            }
            else
            {
                RootFolders.Remove(folder);
            }

            if (newParentFolderId.HasValue)
            {
                var newParent = FindFolder(newParentFolderId.Value);
                if (newParent != null)
                {
                    newParent.AddChild(folder);
                    newParent.IsExpanded = true;
                }
            }
            else
            {
                RootFolders.Add(folder);
            }

            _logger.LogInformation("Moved folder {FolderId} to parent {ParentId}", folderId, newParentFolderId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error moving folder: {FolderId}", folderId);
        }
    }

    /// <summary>
    /// Search folders by name
    /// </summary>
    [RelayCommand]
    private async Task SearchFoldersAsync()
    {
        if (string.IsNullOrWhiteSpace(SearchQuery))
        {
            ShowSearchResults = false;
            SearchResults.Clear();
            return;
        }

        try
        {
            var results = await _folderRepository.SearchAsync(SearchQuery);

            SearchResults.Clear();

            foreach (var folder in results)
            {
                var folderVm = new FolderViewModel(folder);
                SearchResults.Add(folderVm);
            }

            ShowSearchResults = true;

            _logger.LogInformation("Search found {Count} folders matching '{Query}'", SearchResults.Count, SearchQuery);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching folders");
        }
    }

    /// <summary>
    /// Update folder statistics (video count and total size)
    /// </summary>
    [RelayCommand]
    private async Task UpdateFolderStatisticsAsync(FolderViewModel? folder = null)
    {
        folder ??= SelectedFolder;
        if (folder == null)
            return;

        try
        {
            var videoCount = await _folderRepository.GetVideoCountAsync(folder.Id, includeSubfolders: true);
            var totalSize = await _folderRepository.GetTotalSizeAsync(folder.Id, includeSubfolders: true);

            folder.VideoCount = videoCount;
            folder.TotalSize = totalSize;

            _logger.LogDebug("Updated statistics for folder {FolderId}: {Count} videos, {Size} bytes",
                folder.Id, videoCount, totalSize);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating folder statistics: {FolderId}", folder.Id);
        }
    }

    /// <summary>
    /// Expand a folder and all its parents
    /// </summary>
    [RelayCommand]
    private void ExpandToFolder(int folderId)
    {
        var folder = FindFolder(folderId);
        if (folder != null)
        {
            folder.ExpandToRoot();
            SelectedFolder = folder;
        }
    }

    /// <summary>
    /// Collapse all folders
    /// </summary>
    [RelayCommand]
    private void CollapseAll()
    {
        foreach (var folder in RootFolders)
        {
            folder.CollapseRecursively();
        }
    }

    /// <summary>
    /// Expand all folders
    /// </summary>
    [RelayCommand]
    private void ExpandAll()
    {
        foreach (var folder in RootFolders)
        {
            folder.ExpandRecursively();
        }
    }

    /// <summary>
    /// Save folder expansion states to database
    /// </summary>
    [RelayCommand]
    private async Task SaveExpansionStatesAsync()
    {
        try
        {
            var allFolders = GetAllFolders();

            foreach (var folderVm in allFolders)
            {
                var folder = folderVm.ToModel();
                folder.IsExpanded = folderVm.IsExpanded;
                await _folderRepository.UpdateAsync(folder);
            }

            _logger.LogInformation("Saved expansion states for {Count} folders", allFolders.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving folder expansion states");
        }
    }

    /// <summary>
    /// Find a folder in the tree by ID
    /// </summary>
    public FolderViewModel? FindFolder(int folderId)
    {
        foreach (var rootFolder in RootFolders)
        {
            var found = rootFolder.FindDescendant(folderId);
            if (found != null)
                return found;
        }

        return null;
    }

    /// <summary>
    /// Get all folders in the tree (flattened)
    /// </summary>
    public List<FolderViewModel> GetAllFolders()
    {
        var allFolders = new List<FolderViewModel>();

        foreach (var rootFolder in RootFolders)
        {
            allFolders.Add(rootFolder);
            allFolders.AddRange(rootFolder.GetAllDescendants());
        }

        return allFolders;
    }

    partial void OnSelectedFolderChanged(FolderViewModel? value)
    {
        DeleteFolderCommand.NotifyCanExecuteChanged();

        if (value != null)
        {
            _ = UpdateFolderStatisticsAsync(value);
        }
    }

    partial void OnSearchQueryChanged(string value)
    {
        _ = SearchFoldersAsync();
    }
}
