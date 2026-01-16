# Folder and Tag Management UI Architecture

## Document Purpose
This document provides the architectural design for implementing folder tree navigation and tag management UI in Make-It-Offline, planned for Wave 3B implementation.

---

## 1. Existing Foundation Analysis

### 1.1 Database Models (Already Implemented)

**Folder Entity** (`src/MakeItOffline/Models/Data/Folder.cs`)
- Hierarchical structure with `ParentFolderId` self-reference
- Properties: `Id`, `Name`, `Description`, `Color`, `Icon`, `SortOrder`, `IsExpanded`
- Navigation: `ParentFolder`, `ChildFolders`, `Videos`
- Helper methods: `GetFullPath()`, `GetDepth()`, `IsDescendantOf()`

**Tag Entity** (`src/MakeItOffline/Models/Data/Tag.cs`)
- Simple structure: `Id`, `Name`, `Color`, `CreatedAt`
- Many-to-many relationship with Video via `VideoTag` join table
- Unique constraint on `Name`

**Video Entity** (relevant properties)
- `FolderId` / `Folder` - Belongs to one folder
- `Tags` collection - Many-to-many with tags

### 1.2 Existing ViewModels (Already Implemented)

**FolderViewModel** (`src/MakeItOffline/ViewModels/FolderViewModel.cs`)
- Wraps `Folder` entity with observable properties
- Manages `Children` collection recursively
- Tree operations: `FindDescendant()`, `GetAllDescendants()`, `ExpandToRoot()`, `CollapseRecursively()`
- Statistics: `VideoCount`, `TotalSize`

**FolderTreeViewModel** (`src/MakeItOffline/ViewModels/FolderTreeViewModel.cs`)
- Manages `RootFolders` collection
- CRUD operations via `IFolderRepository`
- Search functionality with `SearchQuery` and `SearchResults`
- Commands: `CreateFolderCommand`, `RenameFolderCommand`, `DeleteFolderCommand`, `MoveFolderAsync()`

**FolderManagerViewModel** (`src/MakeItOffline/ViewModels/FolderManagerViewModel.cs`)
- Dialog ViewModel for create/edit folder
- Validation logic for folder names
- Parent folder selection from `AvailableParents`

### 1.3 Repository Layer (Already Implemented)

**IFolderRepository** (`src/MakeItOffline/Data/Repositories/IFolderRepository.cs`)
- Comprehensive interface with tree operations
- Methods: `GetFolderTreeAsync()`, `GetChildFoldersAsync()`, `GetFolderPathAsync()`
- Statistics: `GetVideoCountAsync()`, `GetTotalSizeAsync()`
- Operations: `AddAsync()`, `UpdateAsync()`, `DeleteAsync()`, `MoveAsync()`

### 1.4 Missing Components

- **TagRepository** - No repository exists for tags
- **TagViewModel** - No ViewModel for individual tags
- **TagManagerViewModel** - No ViewModel for tag CRUD operations
- **FolderTreeView** - No XAML view for folder tree
- **TagManagementView** - No XAML view for tag management
- **Integration with LibraryView** - Folder/tag filtering not connected

---

## 2. Component Architecture

### 2.1 New Components Required

```
Views/
├── Controls/
│   ├── FolderTreeControl.axaml      # Reusable folder tree component
│   ├── TagChipControl.axaml         # Individual tag chip display
│   ├── TagInputControl.axaml        # Tag selection/creation control
│   └── ColorPickerControl.axaml     # Color selection for folders/tags
├── Dialogs/
│   ├── FolderDialog.axaml           # Create/Edit folder dialog
│   └── TagDialog.axaml              # Create/Edit tag dialog
└── Panels/
    ├── FolderNavigationPanel.axaml  # Sidebar folder tree + actions
    └── TagFilterPanel.axaml         # Tag filtering UI

ViewModels/
├── TagViewModel.cs                   # Individual tag wrapper
├── TagManagerViewModel.cs            # Tag CRUD operations
├── TagSelectionViewModel.cs          # Multi-tag selection for videos
└── OrganizationViewModel.cs          # Coordinates folder/tag in Library

Data/Repositories/
├── ITagRepository.cs                 # Tag repository interface
└── TagRepository.cs                  # Tag repository implementation
```

### 2.2 Component Hierarchy

```
MainWindow
└── LibraryView (enhanced)
    ├── Grid (3 columns)
    │   ├── FolderNavigationPanel (Column 0, 250px)
    │   │   ├── Header ("Folders")
    │   │   ├── FolderTreeControl
    │   │   │   └── TreeView with FolderViewModel items
    │   │   └── Actions (Create Folder, etc.)
    │   │
    │   ├── Video List (Column 1, *)
    │   │   ├── TagFilterPanel (horizontal tag chips)
    │   │   │   └── Horizontal ScrollViewer with TagChipControls
    │   │   └── Existing video list (virtualized)
    │   │
    │   └── Detail Panel (Column 2, 300px, collapsible)
    │       ├── Video Details
    │       ├── Tag Assignment (TagInputControl)
    │       └── Move to Folder
```

---

## 3. MVVM Structure

### 3.1 TagViewModel

```csharp
public partial class TagViewModel : ViewModelBase
{
    private readonly Tag _tag;
    
    [ObservableProperty] private string _name;
    [ObservableProperty] private string? _color;
    [ObservableProperty] private bool _isSelected;
    [ObservableProperty] private int _videoCount;
    
    public int Id => _tag.Id;
    public DateTime CreatedAt => _tag.CreatedAt;
    
    public TagViewModel(Tag tag) { ... }
    public Tag ToModel() { ... }
}
```

### 3.2 TagManagerViewModel

```csharp
public partial class TagManagerViewModel : ViewModelBase
{
    private readonly ITagRepository _tagRepository;
    
    [ObservableProperty] private ObservableCollection<TagViewModel> _tags = new();
    [ObservableProperty] private TagViewModel? _selectedTag;
    [ObservableProperty] private string _newTagName = string.Empty;
    [ObservableProperty] private string _newTagColor = "#6366F1"; // Indigo default
    [ObservableProperty] private bool _isLoading;
    
    [RelayCommand] private async Task LoadTagsAsync();
    [RelayCommand] private async Task CreateTagAsync();
    [RelayCommand] private async Task UpdateTagAsync(TagViewModel tag);
    [RelayCommand] private async Task DeleteTagAsync(TagViewModel tag);
    [RelayCommand] private async Task SearchTagsAsync(string query);
}
```

### 3.3 TagSelectionViewModel (for video tagging)

```csharp
public partial class TagSelectionViewModel : ViewModelBase
{
    [ObservableProperty] private ObservableCollection<TagViewModel> _availableTags = new();
    [ObservableProperty] private ObservableCollection<TagViewModel> _selectedTags = new();
    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private ObservableCollection<TagViewModel> _filteredTags = new();
    
    [RelayCommand] private void ToggleTag(TagViewModel tag);
    [RelayCommand] private async Task CreateAndSelectTagAsync(string name);
    public async Task ApplyTagsAsync(int videoId);
    public async Task LoadTagsForVideoAsync(int videoId);
}
```

### 3.4 Enhanced LibraryViewModel

Add folder/tag filtering capabilities:

```csharp
public partial class LibraryViewModel : ViewModelBase
{
    // Existing properties...
    
    // New folder/tag integration
    [ObservableProperty] private FolderTreeViewModel _folderTree;
    [ObservableProperty] private FolderViewModel? _selectedFolder;
    [ObservableProperty] private ObservableCollection<TagViewModel> _selectedFilterTags = new();
    [ObservableProperty] private TagSelectionViewModel _tagSelection;
    
    // Filter videos by folder and tags
    partial void OnSelectedFolderChanged(FolderViewModel? value)
    {
        _ = ApplyFiltersAsync();
    }
    
    [RelayCommand] private void ToggleFilterTag(TagViewModel tag);
    [RelayCommand] private async Task MoveVideoToFolderAsync(Video video, FolderViewModel folder);
}
```

---

## 4. Repository Layer

### 4.1 ITagRepository Interface

```csharp
public interface ITagRepository
{
    Task<Tag?> GetByIdAsync(int id);
    Task<Tag?> GetByNameAsync(string name);
    Task<IEnumerable<Tag>> GetAllAsync();
    Task<IEnumerable<Tag>> SearchAsync(string query);
    
    Task<Tag> AddAsync(Tag tag);
    Task<Tag> UpdateAsync(Tag tag);
    Task DeleteAsync(int id);
    
    Task<bool> ExistsAsync(int id);
    Task<bool> NameExistsAsync(string name, int? excludeId = null);
    
    // Video-tag operations
    Task<IEnumerable<Tag>> GetTagsForVideoAsync(int videoId);
    Task AddTagToVideoAsync(int videoId, int tagId);
    Task RemoveTagFromVideoAsync(int videoId, int tagId);
    Task SetVideoTagsAsync(int videoId, IEnumerable<int> tagIds);
    
    // Statistics
    Task<int> GetVideoCountAsync(int tagId);
    Task<Dictionary<int, int>> GetVideoCountsAsync();
}
```

---

## 5. View Designs

### 5.1 FolderTreeControl.axaml

```xml
<UserControl x:Class="MakeItOffline.Avalonia.Views.Controls.FolderTreeControl"
             x:DataType="vm:FolderTreeViewModel">
    <Grid RowDefinitions="Auto,*,Auto">
        <!-- Search Box -->
        <TextBox Grid.Row="0" 
                 Text="{Binding SearchQuery}"
                 Watermark="Search folders..."
                 Margin="0,0,0,8" />
        
        <!-- Tree View -->
        <TreeView Grid.Row="1"
                  ItemsSource="{Binding RootFolders}"
                  SelectedItem="{Binding SelectedFolder}">
            <TreeView.ItemTemplate>
                <TreeDataTemplate ItemsSource="{Binding Children}">
                    <Grid ColumnDefinitions="Auto,*,Auto">
                        <!-- Folder Icon with Color -->
                        <Border Width="20" Height="20"
                                Background="{Binding Color}"
                                CornerRadius="3"
                                Margin="0,0,8,0">
                            <PathIcon Data="{StaticResource FolderIcon}"
                                      Width="12" Height="12"
                                      Foreground="White" />
                        </Border>
                        
                        <!-- Folder Name -->
                        <TextBlock Grid.Column="1" 
                                   Text="{Binding Name}"
                                   VerticalAlignment="Center" />
                        
                        <!-- Video Count Badge -->
                        <Border Grid.Column="2"
                                Background="#3A3A3A"
                                CornerRadius="10"
                                Padding="6,2"
                                IsVisible="{Binding VideoCount, Converter={x:Static cv:GreaterThanZeroConverter}}">
                            <TextBlock Text="{Binding VideoCount}"
                                       FontSize="11"
                                       Foreground="#888" />
                        </Border>
                    </Grid>
                </TreeDataTemplate>
            </TreeView.ItemTemplate>
        </TreeView>
        
        <!-- Actions -->
        <StackPanel Grid.Row="2" Orientation="Horizontal" Spacing="4" Margin="0,8,0,0">
            <Button Content="+ Folder" Command="{Binding CreateFolderCommand}" />
            <Button Content="Collapse All" Command="{Binding CollapseAllCommand}" />
        </StackPanel>
    </Grid>
</UserControl>
```

### 5.2 TagChipControl.axaml

```xml
<UserControl x:Class="MakeItOffline.Avalonia.Views.Controls.TagChipControl"
             x:DataType="vm:TagViewModel">
    <Border Background="{Binding Color, Converter={StaticResource ColorWithOpacityConverter}}"
            BorderBrush="{Binding Color}"
            BorderThickness="1"
            CornerRadius="12"
            Padding="8,4"
            Cursor="Hand">
        <Grid ColumnDefinitions="*,Auto">
            <TextBlock Text="{Binding Name}"
                       FontSize="12"
                       Foreground="{Binding Color, Converter={StaticResource ContrastForegroundConverter}}" />
            
            <!-- Remove button (optional) -->
            <Button Grid.Column="1"
                    Content="x"
                    Background="Transparent"
                    BorderThickness="0"
                    Padding="4,0"
                    Margin="4,0,0,0"
                    FontSize="10"
                    IsVisible="{Binding $parent[UserControl].ShowRemove}"
                    Command="{Binding $parent[UserControl].RemoveCommand}"
                    CommandParameter="{Binding}" />
        </Grid>
    </Border>
</UserControl>
```

### 5.3 TagInputControl.axaml

```xml
<UserControl x:Class="MakeItOffline.Avalonia.Views.Controls.TagInputControl"
             x:DataType="vm:TagSelectionViewModel">
    <Grid RowDefinitions="Auto,Auto,Auto">
        <!-- Selected Tags -->
        <ItemsControl Grid.Row="0" ItemsSource="{Binding SelectedTags}">
            <ItemsControl.ItemsPanel>
                <ItemsPanelTemplate>
                    <WrapPanel />
                </ItemsPanelTemplate>
            </ItemsControl.ItemsPanel>
            <ItemsControl.ItemTemplate>
                <DataTemplate DataType="vm:TagViewModel">
                    <views:TagChipControl ShowRemove="True"
                                          RemoveCommand="{Binding $parent[UserControl].((vm:TagSelectionViewModel)DataContext).ToggleTagCommand}" />
                </DataTemplate>
            </ItemsControl.ItemTemplate>
        </ItemsControl>
        
        <!-- Search/Add Input -->
        <TextBox Grid.Row="1"
                 Text="{Binding SearchQuery}"
                 Watermark="Add tag..."
                 Margin="0,8,0,0" />
        
        <!-- Suggestions Dropdown -->
        <Border Grid.Row="2"
                Background="#2A2A2A"
                CornerRadius="4"
                IsVisible="{Binding FilteredTags.Count}"
                MaxHeight="200">
            <ScrollViewer>
                <ItemsControl ItemsSource="{Binding FilteredTags}">
                    <ItemsControl.ItemTemplate>
                        <DataTemplate DataType="vm:TagViewModel">
                            <Button Content="{Binding Name}"
                                    Background="Transparent"
                                    HorizontalContentAlignment="Left"
                                    Command="{Binding $parent[UserControl].((vm:TagSelectionViewModel)DataContext).ToggleTagCommand}"
                                    CommandParameter="{Binding}" />
                        </DataTemplate>
                    </ItemsControl.ItemTemplate>
                </ItemsControl>
            </ScrollViewer>
        </Border>
    </Grid>
</UserControl>
```

---

## 6. Integration with LibraryView

### 6.1 Enhanced LibraryView Layout

The existing `LibraryView.axaml` will be modified to include a left sidebar for folder navigation:

```xml
<Grid ColumnDefinitions="250,*">
    <!-- Left Sidebar: Folder Navigation -->
    <Border Grid.Column="0" Background="#1A1A1A" BorderBrush="#2D2D2D" BorderThickness="0,0,1,0">
        <Grid RowDefinitions="Auto,*">
            <TextBlock Grid.Row="0" Text="Folders" FontWeight="Bold" Margin="16,16,16,8" />
            <views:FolderTreeControl Grid.Row="1" DataContext="{Binding FolderTree}" Margin="8" />
        </Grid>
    </Border>
    
    <!-- Main Content Area -->
    <Grid Grid.Column="1" RowDefinitions="Auto,Auto,*,Auto">
        <!-- Existing header with search and filters -->
        
        <!-- NEW: Tag Filter Bar -->
        <ScrollViewer Grid.Row="1" 
                      HorizontalScrollBarVisibility="Auto"
                      VerticalScrollBarVisibility="Disabled"
                      Margin="20,0,20,10"
                      IsVisible="{Binding SelectedFilterTags.Count}">
            <ItemsControl ItemsSource="{Binding SelectedFilterTags}">
                <ItemsControl.ItemsPanel>
                    <ItemsPanelTemplate>
                        <StackPanel Orientation="Horizontal" Spacing="8" />
                    </ItemsPanelTemplate>
                </ItemsControl.ItemsPanel>
                <!-- Tag chips... -->
            </ItemsControl>
        </ScrollViewer>
        
        <!-- Existing video list... -->
    </Grid>
</Grid>
```

---

## 7. Key User Interactions

### 7.1 Folder Navigation

| Action | Trigger | Behavior |
|--------|---------|----------|
| Select folder | Click folder in tree | Filter videos to selected folder (and subfolders optionally) |
| Expand/Collapse | Click arrow or double-click | Toggle folder expansion, persist state |
| Create folder | "+" button or right-click menu | Open FolderDialog, add under selected parent |
| Rename folder | F2 or right-click menu | Inline editing or dialog |
| Delete folder | Delete key or right-click menu | Confirmation dialog, option to move videos |
| Drag folder | Drag to new parent | Move folder in hierarchy |
| Drag video | Drag video to folder | Move video to target folder |

### 7.2 Tag Management

| Action | Trigger | Behavior |
|--------|---------|----------|
| Filter by tag | Click tag in filter bar | Add/remove tag from active filters |
| Add tag to video | Tag input in detail panel | Search/create and assign tag |
| Remove tag from video | Click "x" on tag chip | Remove tag association |
| Create new tag | Type new name + Enter | Create tag with default color |
| Edit tag | Right-click tag | Open TagDialog for name/color |
| Delete tag | Right-click > Delete | Confirmation, remove from all videos |
| Bulk tag | Select multiple videos | Apply tags to selection |

### 7.3 Combined Filtering

```
Selected Folder + Selected Tags = Filtered Video List

- Videos must be in selected folder (or subfolder if "include subfolders" is on)
- Videos must have ALL selected tags (AND logic)
- Additional filters (search, status) still apply on top
```

---

## 8. Implementation Steps for Wave 3B

### Phase 1: Repository Layer (1-2 days)

1. Create `ITagRepository` interface
2. Implement `TagRepository` with EF Core
3. Add repository to DI container
4. Write unit tests for tag repository

### Phase 2: Tag ViewModels (1 day)

1. Create `TagViewModel` class
2. Create `TagManagerViewModel` class
3. Create `TagSelectionViewModel` class
4. Write unit tests for tag ViewModels

### Phase 3: Folder Tree View (2 days)

1. Create `FolderTreeControl.axaml` and code-behind
2. Implement TreeView with data templates
3. Add context menu for folder operations
4. Implement drag-and-drop for folder reorganization
5. Style folder tree to match application theme

### Phase 4: Tag UI Components (1-2 days)

1. Create `TagChipControl.axaml`
2. Create `TagInputControl.axaml` with autocomplete
3. Create `TagDialog.axaml` for create/edit
4. Create color picker component

### Phase 5: LibraryView Integration (2-3 days)

1. Add folder sidebar to LibraryView
2. Integrate FolderTreeViewModel with LibraryViewModel
3. Add tag filter bar to LibraryView
4. Modify video query to filter by folder and tags
5. Add video detail panel with tag assignment
6. Implement video drag-and-drop to folders

### Phase 6: Polish and Testing (1-2 days)

1. Performance testing with 100k+ videos
2. Keyboard navigation support
3. Accessibility review
4. Edge case handling (empty states, long names, etc.)
5. Integration tests for folder/tag operations

---

## 9. Performance Considerations

### 9.1 Folder Tree

- Lazy load child counts (only load when expanded)
- Virtualize tree if depth > 50 levels
- Cache folder statistics, update on video changes
- Use async loading with loading indicators

### 9.2 Tag System

- Index `VideoTag` join table for fast lookups
- Cache tag video counts
- Use debounced search for tag autocomplete
- Limit tag suggestions to top 10 matches

### 9.3 Filtering

- Combine folder + tag filters in single database query
- Use EF Core Include() efficiently
- Maintain pagination with filters
- Consider denormalized count caches

---

## 10. Success Criteria

1. **Folder tree loads in < 100ms** for 1000 folders
2. **Tag autocomplete responds in < 50ms** for 500 tags
3. **Video filtering updates in < 200ms** when changing folder/tags
4. **Zero memory leaks** when navigating between folders
5. **All operations are undoable** (future consideration)
6. **Keyboard accessible** for all operations
7. **100% test coverage** for repository and ViewModel layers

---

## 11. Dependencies

- **Avalonia.Controls.TreeView** - For folder hierarchy display
- **CommunityToolkit.Mvvm** - For MVVM implementation (already used)
- **EntityFrameworkCore** - For data access (already used)
- No new NuGet packages required

---

## 12. Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Drag-and-drop complexity | High | Use Avalonia's built-in DnD, fallback to button-based move |
| Performance with deep nesting | Medium | Limit nesting depth to 10 levels, virtualize if needed |
| Tag name conflicts | Low | Enforce unique names, suggest similar tags |
| Migration from no-folder state | Medium | Provide "Unsorted" virtual folder for unassigned videos |

---

## Appendix: File Locations

**Existing Files (modify)**
- `src/MakeItOffline/Views/LibraryView.axaml`
- `src/MakeItOffline/ViewModels/LibraryViewModel.cs`
- `src/MakeItOffline/Data/MakeItOfflineDbContext.cs` (register TagRepository)

**New Files (create)**
- `src/MakeItOffline/Data/Repositories/ITagRepository.cs`
- `src/MakeItOffline/Data/Repositories/TagRepository.cs`
- `src/MakeItOffline/ViewModels/TagViewModel.cs`
- `src/MakeItOffline/ViewModels/TagManagerViewModel.cs`
- `src/MakeItOffline/ViewModels/TagSelectionViewModel.cs`
- `src/MakeItOffline/Views/Controls/FolderTreeControl.axaml`
- `src/MakeItOffline/Views/Controls/FolderTreeControl.axaml.cs`
- `src/MakeItOffline/Views/Controls/TagChipControl.axaml`
- `src/MakeItOffline/Views/Controls/TagChipControl.axaml.cs`
- `src/MakeItOffline/Views/Controls/TagInputControl.axaml`
- `src/MakeItOffline/Views/Controls/TagInputControl.axaml.cs`
- `src/MakeItOffline/Views/Dialogs/FolderDialog.axaml`
- `src/MakeItOffline/Views/Dialogs/FolderDialog.axaml.cs`
- `src/MakeItOffline/Views/Dialogs/TagDialog.axaml`
- `src/MakeItOffline/Views/Dialogs/TagDialog.axaml.cs`
- `tests/MakeItOffline.Tests/Data/TagRepositoryTests.cs`
- `tests/MakeItOffline.Tests/ViewModels/TagViewModelTests.cs`
