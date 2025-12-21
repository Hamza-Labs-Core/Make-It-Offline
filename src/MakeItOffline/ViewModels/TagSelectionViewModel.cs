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
/// ViewModel for selecting and assigning tags to videos
/// Supports autocomplete search and multi-select functionality
/// </summary>
public partial class TagSelectionViewModel : ViewModelBase
{
    private readonly ITagRepository _tagRepository;
    private readonly IVideoRepository _videoRepository;
    private readonly ILoggerService _logger;

    [ObservableProperty]
    private ObservableCollection<TagViewModel> _availableTags = new();

    [ObservableProperty]
    private ObservableCollection<TagViewModel> _selectedTags = new();

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    private ObservableCollection<TagViewModel> _allTags = new();
    private int? _videoId;
    private List<int>? _videoIds;

    public TagSelectionViewModel() : this(null, null)
    {
    }

    public TagSelectionViewModel(ITagRepository? tagRepository, IVideoRepository? videoRepository)
    {
        _logger = LoggerService.ForContext<TagSelectionViewModel>();
        _tagRepository = tagRepository ?? throw new ArgumentNullException(nameof(tagRepository));
        _videoRepository = videoRepository ?? throw new ArgumentNullException(nameof(videoRepository));
    }

    /// <summary>
    /// Initialize for a single video
    /// </summary>
    public async Task InitializeForVideoAsync(int videoId)
    {
        _videoId = videoId;
        _videoIds = null;

        await LoadTagsAsync();
        await LoadVideoTagsAsync(videoId);
    }

    /// <summary>
    /// Initialize for multiple videos (batch tagging)
    /// </summary>
    public async Task InitializeForVideosAsync(IEnumerable<int> videoIds)
    {
        _videoId = null;
        _videoIds = videoIds.ToList();

        await LoadTagsAsync();
        await LoadCommonTagsAsync(_videoIds);
    }

    /// <summary>
    /// Load all available tags
    /// </summary>
    [RelayCommand]
    private async Task LoadTagsAsync()
    {
        try
        {
            IsLoading = true;

            var tags = await _tagRepository.GetAllAsync();

            _allTags.Clear();
            foreach (var tag in tags.OrderBy(t => t.Name))
            {
                _allTags.Add(new TagViewModel(tag));
            }

            ApplySearchFilter();
            _logger.LogDebug("Loaded {Count} available tags", _allTags.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading tags");
            StatusMessage = "Error loading tags";
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>
    /// Load tags for a specific video
    /// </summary>
    private async Task LoadVideoTagsAsync(int videoId)
    {
        try
        {
            var video = await _videoRepository.GetByIdAsync(videoId);
            if (video == null)
            {
                _logger.LogError("Video not found: {VideoId}", videoId);
                return;
            }

            SelectedTags.Clear();

            if (video.Tags != null && video.Tags.Count > 0)
            {
                foreach (var tag in video.Tags)
                {
                    var tagVm = _allTags.FirstOrDefault(t => t.Id == tag.Id);
                    if (tagVm != null)
                    {
                        tagVm.IsSelected = true;
                        SelectedTags.Add(tagVm);
                    }
                }
            }

            _logger.LogDebug("Loaded {Count} tags for video {VideoId}", SelectedTags.Count, videoId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading video tags for video {VideoId}", videoId);
        }
    }

    /// <summary>
    /// Load common tags for multiple videos (tags that all videos share)
    /// </summary>
    private async Task LoadCommonTagsAsync(List<int> videoIds)
    {
        try
        {
            if (videoIds.Count == 0)
                return;

            var videos = await _videoRepository.GetByIdsAsync(videoIds);
            var videosList = videos.ToList();

            if (videosList.Count == 0)
            {
                _logger.LogError("No videos found for IDs: {VideoIds}", string.Join(", ", videoIds));
                return;
            }

            SelectedTags.Clear();

            // Find tags common to all videos
            var firstVideoTags = videosList.First().Tags?.ToList() ?? new List<Tag>();

            foreach (var tag in firstVideoTags)
            {
                // Check if all videos have this tag
                if (videosList.All(v => v.Tags?.Any(t => t.Id == tag.Id) ?? false))
                {
                    var tagVm = _allTags.FirstOrDefault(t => t.Id == tag.Id);
                    if (tagVm != null)
                    {
                        tagVm.IsSelected = true;
                        SelectedTags.Add(tagVm);
                    }
                }
            }

            _logger.LogDebug("Loaded {Count} common tags for {VideoCount} videos", SelectedTags.Count, videoIds.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading common tags for videos");
        }
    }

    /// <summary>
    /// Toggle tag selection
    /// </summary>
    [RelayCommand]
    private void ToggleTag(TagViewModel tag)
    {
        if (tag.IsSelected)
        {
            tag.IsSelected = false;
            SelectedTags.Remove(tag);
        }
        else
        {
            tag.IsSelected = true;
            SelectedTags.Add(tag);
        }

        _logger.LogDebug("Toggled tag: {TagName} (Selected: {IsSelected})", tag.Name, tag.IsSelected);
    }

    /// <summary>
    /// Add a tag to selection
    /// </summary>
    [RelayCommand]
    private void AddTag(TagViewModel tag)
    {
        if (!tag.IsSelected && !SelectedTags.Contains(tag))
        {
            tag.IsSelected = true;
            SelectedTags.Add(tag);
            _logger.LogDebug("Added tag: {TagName}", tag.Name);
        }
    }

    /// <summary>
    /// Remove a tag from selection
    /// </summary>
    [RelayCommand]
    private void RemoveTag(TagViewModel tag)
    {
        if (tag.IsSelected && SelectedTags.Contains(tag))
        {
            tag.IsSelected = false;
            SelectedTags.Remove(tag);
            _logger.LogDebug("Removed tag: {TagName}", tag.Name);
        }
    }

    /// <summary>
    /// Clear all selected tags
    /// </summary>
    [RelayCommand]
    private void ClearSelection()
    {
        foreach (var tag in SelectedTags.ToList())
        {
            tag.IsSelected = false;
        }

        SelectedTags.Clear();
        _logger.LogDebug("Cleared all tag selections");
    }

    /// <summary>
    /// Save tag assignments to video(s)
    /// </summary>
    [RelayCommand]
    private async Task<bool> SaveAsync()
    {
        try
        {
            IsLoading = true;
            StatusMessage = "Saving tags...";

            var selectedTagIds = SelectedTags.Select(t => t.Id).ToList();

            if (_videoId.HasValue)
            {
                await _videoRepository.UpdateTagsAsync(_videoId.Value, selectedTagIds);
                _logger.LogInformation("Updated tags for video {VideoId}: {TagCount} tags", _videoId.Value, selectedTagIds.Count);
            }
            else if (_videoIds != null && _videoIds.Count > 0)
            {
                foreach (var videoId in _videoIds)
                {
                    await _videoRepository.UpdateTagsAsync(videoId, selectedTagIds);
                }

                _logger.LogInformation("Updated tags for {VideoCount} videos: {TagCount} tags", _videoIds.Count, selectedTagIds.Count);
            }

            StatusMessage = "Tags saved successfully";
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving tags");
            StatusMessage = $"Error saving tags: {ex.Message}";
            return false;
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>
    /// Create a new tag and add it to selection
    /// </summary>
    [RelayCommand]
    private async Task CreateAndAddTagAsync(string tagName)
    {
        if (string.IsNullOrWhiteSpace(tagName))
            return;

        try
        {
            IsLoading = true;
            StatusMessage = $"Creating tag '{tagName}'...";

            // Check if tag already exists
            var existingTag = _allTags.FirstOrDefault(t =>
                t.Name.Equals(tagName.Trim(), StringComparison.OrdinalIgnoreCase));

            if (existingTag != null)
            {
                // Tag exists, just select it
                if (!existingTag.IsSelected)
                {
                    AddTag(existingTag);
                }

                StatusMessage = $"Tag '{tagName}' already exists and was selected";
                return;
            }

            // Create new tag
            var newTag = new Tag
            {
                Name = tagName.Trim(),
                Color = "#94A3B8",
                CreatedAt = DateTime.UtcNow
            };

            var createdTag = await _tagRepository.AddAsync(newTag);
            var tagVm = new TagViewModel(createdTag);

            _allTags.Add(tagVm);
            AddTag(tagVm);

            ApplySearchFilter();

            _logger.LogInformation("Created and added new tag: {TagName}", tagName);
            StatusMessage = $"Created tag '{tagName}'";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating tag: {TagName}", tagName);
            StatusMessage = $"Error creating tag: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>
    /// Apply search filter to available tags with autocomplete
    /// </summary>
    private void ApplySearchFilter()
    {
        AvailableTags.Clear();

        var filtered = string.IsNullOrWhiteSpace(SearchQuery)
            ? _allTags
            : _allTags.Where(t => t.Name.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase));

        // Sort: selected tags first, then alphabetically
        var sorted = filtered.OrderByDescending(t => t.IsSelected).ThenBy(t => t.Name);

        foreach (var tag in sorted)
        {
            AvailableTags.Add(tag);
        }
    }

    /// <summary>
    /// Get autocomplete suggestions based on search query
    /// </summary>
    public IEnumerable<TagViewModel> GetAutocompleteSuggestions(int maxResults = 10)
    {
        if (string.IsNullOrWhiteSpace(SearchQuery))
            return Enumerable.Empty<TagViewModel>();

        return _allTags
            .Where(t => t.Name.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase))
            .OrderBy(t => t.Name.StartsWith(SearchQuery, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .ThenBy(t => t.Name)
            .Take(maxResults);
    }

    partial void OnSearchQueryChanged(string value)
    {
        ApplySearchFilter();
    }
}
