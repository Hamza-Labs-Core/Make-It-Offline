namespace MakeItOffline.Avalonia.Models;

/// <summary>
/// The pages of Settings, in the order the navigation list shows them: the ones people need most first.
/// docs/settings.md says which settings belong on which page.
/// </summary>
public enum SettingsSection
{
    General,
    Downloads,
    Quality,
    Subtitles,
    Subscriptions,
    Network,
    Library,
    Tools,
    Advanced
}
