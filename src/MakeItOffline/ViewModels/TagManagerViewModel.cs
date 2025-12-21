using System;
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
/// ViewModel for the Tag Manager Dialog
/// Handles creating, editing, and deleting tags
/// </summary>
public partial class TagManagerViewModel : ViewModelBase
{
    private readonly ITagRepository _tagRepository;
    private readonly ILoggerService _logger;

    [ObservableProperty]
    private ObservableCollection<TagViewModel> _tags = new();

    [ObservableProperty]
    private TagViewModel? _selectedTag;

    [ObservableProperty]
    private string _tagName = string.Empty;

    [ObservableProperty]
    private string _color = "#94A3B8";

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private bool _isEditMode;

    [ObservableProperty]
    private int? _editingTagId;

    [ObservableProperty]
    private string _validationMessage = string.Empty;

    [ObservableProperty]
    private bool _hasValidationError;

    private ObservableCollection<TagViewModel> _allTags = new();

    public TagManagerViewModel() : this(null)
    {
    }

    public TagManagerViewModel(ITagRepository? tagRepository)
    {
        _logger = LoggerService.ForContext<TagManagerViewModel>();
        _tagRepository = tagRepository ?? throw new ArgumentNullException(nameof(tagRepository));
    }

    /// <summary>
    /// Initialize and load all tags
    /// </summary>
    public async Task InitializeAsync()
    {
        await LoadTagsAsync();
    }

    /// <summary>
    /// Load all tags from the repository
    /// </summary>
    [RelayCommand]
    private async Task LoadTagsAsync()
    {
        try
        {
            var tags = await _tagRepository.GetAllAsync();

            _allTags.Clear();
            foreach (var tag in tags.OrderBy(t => t.Name))
            {
                _allTags.Add(new TagViewModel(tag));
            }

            ApplySearchFilter();
            _logger.LogDebug("Loaded {Count} tags", _allTags.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading tags");
        }
    }

    /// <summary>
    /// Initialize for creating a new tag
    /// </summary>
    [RelayCommand]
    private void InitializeForCreate()
    {
        IsEditMode = false;
        EditingTagId = null;

        TagName = string.Empty;
        Color = "#94A3B8";
        SelectedTag = null;

        ClearValidation();
    }

    /// <summary>
    /// Initialize for editing an existing tag
    /// </summary>
    [RelayCommand]
    private async Task InitializeForEditAsync(TagViewModel? tag)
    {
        if (tag == null)
            return;

        IsEditMode = true;
        EditingTagId = tag.Id;

        var tagModel = await _tagRepository.GetByIdAsync(tag.Id);
        if (tagModel == null)
        {
            _logger.LogError("Tag not found: {TagId}", tag.Id);
            return;
        }

        TagName = tagModel.Name;
        Color = tagModel.Color ?? "#94A3B8";
        SelectedTag = tag;

        ClearValidation();
    }

    /// <summary>
    /// Save the tag (create or update)
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task<bool> SaveAsync()
    {
        if (!Validate())
            return false;

        try
        {
            if (IsEditMode && EditingTagId.HasValue)
            {
                var tag = await _tagRepository.GetByIdAsync(EditingTagId.Value);
                if (tag == null)
                {
                    ValidationMessage = "Tag not found";
                    HasValidationError = true;
                    return false;
                }

                tag.Name = TagName;
                tag.Color = Color;

                await _tagRepository.UpdateAsync(tag);
                _logger.LogInformation("Updated tag: {Name}", tag.Name);
            }
            else
            {
                var nameExists = await _tagRepository.NameExistsAsync(TagName);

                if (nameExists)
                {
                    ValidationMessage = "A tag with this name already exists";
                    HasValidationError = true;
                    return false;
                }

                var newTag = new Tag
                {
                    Name = TagName,
                    Color = Color,
                    CreatedAt = DateTime.UtcNow
                };

                await _tagRepository.AddAsync(newTag);
                _logger.LogInformation("Created new tag: {Name}", newTag.Name);
            }

            await LoadTagsAsync();
            InitializeForCreate();

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving tag");
            ValidationMessage = $"Error saving tag: {ex.Message}";
            HasValidationError = true;
            return false;
        }
    }

    /// <summary>
    /// Delete the selected tag
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanDelete))]
    private async Task<bool> DeleteAsync()
    {
        if (!EditingTagId.HasValue)
            return false;

        try
        {
            await _tagRepository.DeleteAsync(EditingTagId.Value);

            _logger.LogInformation("Deleted tag: {TagId}", EditingTagId.Value);

            await LoadTagsAsync();
            InitializeForCreate();

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting tag: {TagId}", EditingTagId.Value);
            ValidationMessage = $"Error deleting tag: {ex.Message}";
            HasValidationError = true;
            return false;
        }
    }

    /// <summary>
    /// Delete a specific tag
    /// </summary>
    [RelayCommand]
    private async Task DeleteTagAsync(TagViewModel tag)
    {
        await InitializeForEditAsync(tag);
        await DeleteAsync();
    }

    private bool CanSave() => !string.IsNullOrWhiteSpace(TagName);

    private bool CanDelete() => IsEditMode && EditingTagId.HasValue;

    private bool Validate()
    {
        ClearValidation();

        if (string.IsNullOrWhiteSpace(TagName))
        {
            ValidationMessage = "Tag name is required";
            HasValidationError = true;
            return false;
        }

        if (TagName.Length > 100)
        {
            ValidationMessage = "Tag name must be 100 characters or less";
            HasValidationError = true;
            return false;
        }

        return true;
    }

    private void ClearValidation()
    {
        ValidationMessage = string.Empty;
        HasValidationError = false;
    }

    /// <summary>
    /// Apply search filter to tags collection
    /// </summary>
    private void ApplySearchFilter()
    {
        Tags.Clear();

        var filtered = string.IsNullOrWhiteSpace(SearchQuery)
            ? _allTags
            : _allTags.Where(t => t.Name.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase));

        foreach (var tag in filtered)
        {
            Tags.Add(tag);
        }
    }

    partial void OnTagNameChanged(string value)
    {
        SaveCommand.NotifyCanExecuteChanged();
        Validate();
    }

    partial void OnSearchQueryChanged(string value)
    {
        ApplySearchFilter();
    }
}
