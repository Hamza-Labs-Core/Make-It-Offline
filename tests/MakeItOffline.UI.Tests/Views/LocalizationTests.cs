using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Media;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.Views;
using MakeItOffline.Avalonia.Views.Settings;
using MakeItOffline.Avalonia.Views.Settings.Sections;

namespace MakeItOffline.UI.Tests.Views;

public class LocalizationTests
{
    [AvaloniaFact]
    public void LanguageSwitchUpdatesOpenWindowAndGeneralLabels()
    {
        var settings = new AppSettings();
        var localization = new LocalizationService(settings, new LoggerService());
        var resources = Application.Current!.Resources.MergedDictionaries;
        resources.Add(localization.Resources);
        var window = new MainWindow();
        try
        {
            var general = new GeneralSection();
            window.Content = general;
            window.Show();

            var row = general.GetLogicalDescendants().OfType<SettingRow>().Single(r => r.Title == "Interface language");
            localization.SetLanguage("ar");
            Assert.Equal("ar", settings.Language);
            Assert.Equal("لغة الواجهة", row.Title);
            Assert.Equal(FlowDirection.RightToLeft, window.FlowDirection);

            localization.SetLanguage("en");
            Assert.Equal("Interface language", row.Title);
            Assert.Equal(FlowDirection.LeftToRight, window.FlowDirection);
        }
        finally
        {
            window.Close();
            resources.Remove(localization.Resources);
        }
    }
}
