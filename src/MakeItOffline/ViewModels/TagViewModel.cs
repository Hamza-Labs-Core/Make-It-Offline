using CommunityToolkit.Mvvm.ComponentModel;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.ViewModels;

/// <summary>
/// ViewModel for a single tag
/// Wraps the Tag entity with observable properties for UI binding
/// </summary>
public partial class TagViewModel : ViewModelBase
{
    private readonly Tag _tag;

    [ObservableProperty]
    private string _name;

    [ObservableProperty]
    private string? _color;

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private int _videoCount;

    public int Id => _tag.Id;

    public TagViewModel(Tag tag)
    {
        _tag = tag;
        _name = tag.Name;
        _color = tag.Color;
        _videoCount = tag.Videos?.Count ?? 0;
    }

    /// <summary>
    /// Update tag data from model
    /// </summary>
    public void UpdateFromModel(Tag tag)
    {
        Name = tag.Name;
        Color = tag.Color;
        VideoCount = tag.Videos?.Count ?? 0;
    }

    /// <summary>
    /// Convert ViewModel back to Model
    /// </summary>
    public Tag ToModel()
    {
        _tag.Name = Name;
        _tag.Color = Color;

        return _tag;
    }

    /// <summary>
    /// Get display text for the tag (name with optional video count)
    /// </summary>
    public string GetDisplayText(bool includeCount = true)
    {
        if (includeCount && VideoCount > 0)
            return $"{Name} ({VideoCount})";

        return Name;
    }

    /// <summary>
    /// Get the color value or default color if not set
    /// </summary>
    public string GetColorOrDefault()
    {
        return Color ?? "#94A3B8"; // Default slate-400 color
    }
}
