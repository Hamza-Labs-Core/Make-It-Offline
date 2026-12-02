using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.ViewModels.Settings;

/// <summary>One page of Settings in the navigation list.</summary>
public partial class SettingsCategory : ObservableObject
{
    public SettingsCategory(SettingsSection section, string title, string description, string iconPath)
    {
        Section = section;
        Title = title;
        Description = description;
        Icon = StreamGeometry.Parse(iconPath);
    }

    public SettingsSection Section { get; }

    public string Title { get; }

    /// <summary>What the page is for, in a few words, shown under its title.</summary>
    public string Description { get; }

    public Geometry Icon { get; }

    /// <summary>How many settings on the page match the search; -1 when nothing is searched for.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MatchText))]
    [NotifyPropertyChangedFor(nameof(HasNoMatches))]
    private int _matchCount = -1;

    public string MatchText => MatchCount > 0 ? MatchCount.ToString(System.Globalization.CultureInfo.CurrentCulture) : string.Empty;

    /// <summary>True while searching, when nothing on the page matches.</summary>
    public bool HasNoMatches => MatchCount == 0;

    public override string ToString() => Title;
}
