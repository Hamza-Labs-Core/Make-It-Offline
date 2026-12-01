using Avalonia.Controls;

namespace MakeItOffline.Avalonia.Views.Controls;

/// <summary>
/// Chooses subtitle languages in order of preference; its data is a <see cref="ViewModels.Settings.SubtitleLanguageListViewModel"/>.
/// </summary>
public partial class SubtitleLanguagePicker : UserControl
{
    public SubtitleLanguagePicker()
    {
        InitializeComponent();
    }
}
