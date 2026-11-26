using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using FluentAssertions;
using MakeItOffline.Avalonia.Views.Controls;

namespace MakeItOffline.UI.Tests.Views;

public class FailureLabelTests
{
    [AvaloniaFact]
    public void Label_UsesDistinctThemeBrushesAndClearsWhenTheErrorResolves()
    {
        var label = new FailureLabel { SourceUrl = "https://www.youtube.com/watch?v=example" };
        var window = new Window { Content = label, RequestedThemeVariant = ThemeVariant.Dark };
        window.Show();
        try
        {
            Check("This video has been deleted", "Video unavailable", "ErrorBrush");
            Check("Connection timed out", "Network error", "InfoBrush");
            Check("HTTP Error 403: Forbidden", "Access blocked", "WarningBrush");
            Check("Unable to download video data: HTTP Error 503", "YouTube download error", "ProviderErrorBrush");
            window.RequestedThemeVariant = ThemeVariant.Light;
            Check("Unable to download video data: HTTP Error 503", "YouTube download error", "ProviderErrorBrush");

            label.Message = null;
            label.IsVisible.Should().BeFalse();
        }
        finally
        {
            window.Close();
        }

        void Check(string message, string text, string resource)
        {
            label.Message = message;
            Dispatcher.UIThread.RunJobs();
            label.Text.Should().Be(text);
            label.TryFindResource(resource, label.ActualThemeVariant, out var brush).Should().BeTrue();
            label.Foreground.Should().BeOfType<SolidColorBrush>().Which.Color
                .Should().Be(((ISolidColorBrush)brush!).Color);
        }
    }
}
