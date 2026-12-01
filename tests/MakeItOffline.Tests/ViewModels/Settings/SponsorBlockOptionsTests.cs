using System.Linq;
using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.ViewModels.Settings;
using Xunit;

namespace MakeItOffline.Tests.ViewModels.Settings;

public class SponsorBlockOptionsTests
{
    [Fact]
    public void Defaults_ShouldShowOffWithTheDefaultCategoriesTicked()
    {
        var options = new SponsorBlockOptions(new DownloadSettings());

        options.SelectedMode.Should().Be(SponsorBlockOptions.OffLabel);
        options.IsEnabled.Should().BeFalse();
        options.Categories.Where(c => c.IsChecked).Select(c => c.Label).Should().Equal("Sponsor", "Self-promotion", "Interaction reminder");
        options.Categories.Should().HaveCount(8);
    }

    [Theory]
    [InlineData(SponsorBlockOptions.MarkLabel, SponsorBlockMode.Mark)]
    [InlineData(SponsorBlockOptions.RemoveLabel, SponsorBlockMode.Remove)]
    [InlineData(SponsorBlockOptions.OffLabel, SponsorBlockMode.Off)]
    public void ChoosingAMode_ShouldWriteItIntoTheSettings(string label, SponsorBlockMode mode)
    {
        var settings = new DownloadSettings { SponsorBlockMode = SponsorBlockMode.Mark };
        var options = new SponsorBlockOptions(settings);

        options.SelectedMode = label;

        settings.SponsorBlockMode.Should().Be(mode);
        options.IsEnabled.Should().Be(mode != SponsorBlockMode.Off);
    }

    [Fact]
    public void TickingCategories_ShouldWriteThemInTheirOrder()
    {
        var settings = new DownloadSettings();
        var options = new SponsorBlockOptions(settings);

        options.Categories.Single(c => c.Label == "Self-promotion").IsChecked = false;
        options.Categories.Single(c => c.Label == "Filler").IsChecked = true;
        options.Categories.Single(c => c.Label == "Intro").IsChecked = true;

        settings.SponsorBlockCategories.Should().Equal("sponsor", "interaction", "intro", "filler");
    }
}
