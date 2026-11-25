using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using FluentAssertions;
using Xunit;

namespace MakeItOffline.Tests.Services;

/// <summary>
/// Guards the visibility of the UI: every brush must exist, text must be readable and layers must be distinguishable.
/// </summary>
public class ThemeResourceTests
{
    private const double MinimumTextContrast = 4.5;
    private const double HighContrastTextContrast = 7.0;
    private const double MinimumIconContrast = 3.0;

    // Perceptual lightness (L*, 0-100) difference at which two large areas are clearly different layers
    private const double MinimumLayerStep = 4.0;

    private static readonly string AppFolder = Path.GetFullPath(
        Path.Combine(Path.GetDirectoryName(ThisFile())!, "..", "..", "..", "src", "MakeItOffline"));

    public static TheoryData<string> Themes => ToTheoryData(ThemeNames());

    public static TheoryData<string> LayeredDarkThemes =>
        ToTheoryData(ThemeNames().Where(t => t != "LightModern"));

    [Fact]
    public void Views_ShouldOnlyUseResourcesTheAppDefines()
    {
        var files = Directory.GetFiles(AppFolder, "*.axaml", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                     && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .ToDictionary(f => f, File.ReadAllText);

        var defined = files.Values
            .SelectMany(text => Regex.Matches(text, @"x:Key=""(\w+)""").Select(m => m.Groups[1].Value))
            .ToHashSet();

        var missing = files
            .SelectMany(f => Regex.Matches(f.Value, @"\{(?:Dynamic|Static)Resource (\w+)\}")
                .Select(m => $"{Path.GetFileName(f.Key)}: {m.Groups[1].Value}"))
            .Where(use => !defined.Contains(use.Split(": ")[1]))
            .Distinct();

        missing.Should().BeEmpty("a missing brush silently renders as transparent, or as black text");
    }

    [Fact]
    public void Themes_ShouldAllDefineTheSameKeys()
    {
        var keys = ThemeNames().ToDictionary(t => t, t => LoadTheme(t).Keys.ToHashSet());
        var all = keys.Values.SelectMany(k => k).ToHashSet();

        foreach (var (theme, themeKeys) in keys)
        {
            all.Except(themeKeys).Should().BeEmpty($"{theme} must define every color");
        }
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public void Text_ShouldBeReadableOnEveryLayer(string theme)
    {
        var colors = LoadTheme(theme);
        var minimum = theme == "HighContrast" ? HighContrastTextContrast : MinimumTextContrast;
        string[] texts = ["TextPrimaryColor", "TextSecondaryColor", "TextTertiaryColor"];
        string[] layers =
        [
            "PrimaryBackgroundColor", "SecondaryBackgroundColor", "SurfaceColor", "SurfaceRaisedColor",
            "HoverStateColor", "InputColor", "ControlColor"
        ];

        foreach (var text in texts)
        {
            foreach (var layer in layers)
            {
                Contrast(colors[text], colors[layer]).Should()
                    .BeGreaterThanOrEqualTo(minimum, $"{text} on {layer} in {theme}");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public void AccentAndStatusColors_ShouldStandOut(string theme)
    {
        var colors = LoadTheme(theme);
        string[] fills = ["PrimaryAccentColor", "AccentHoverColor", "AccentPressedColor", "SuccessColor", "ErrorColor", "WarningColor"];

        foreach (var fill in fills)
        {
            Contrast(colors["OnAccentColor"], colors[fill]).Should()
                .BeGreaterThanOrEqualTo(MinimumTextContrast, $"text on a {fill} button or badge in {theme}");
        }

        string[] indicators =
        [
            "PrimaryAccentColor", "SuccessColor", "ErrorColor", "WarningColor", "InfoColor", "StatusQueuedColor",
            "StatusDownloadingColor", "StatusCompleteColor", "StatusFailedColor", "StatusPausedColor"
        ];

        foreach (var indicator in indicators)
        {
            Contrast(colors[indicator], colors["SurfaceColor"]).Should()
                .BeGreaterThanOrEqualTo(MinimumIconContrast, $"{indicator} on a card in {theme}");
        }
    }

    [Theory]
    [MemberData(nameof(LayeredDarkThemes))]
    public void DarkThemes_ShouldHaveDistinctLayers(string theme)
    {
        var colors = LoadTheme(theme);
        string[] ladder = ["PrimaryBackgroundColor", "SecondaryBackgroundColor", "SurfaceColor", "HoverStateColor"];

        foreach (var (lower, upper) in ladder.Zip(ladder.Skip(1)))
        {
            (Lightness(colors[upper]) - Lightness(colors[lower])).Should()
                .BeGreaterThanOrEqualTo(MinimumLayerStep, $"{upper} must sit visibly above {lower} in {theme}");
        }

        Lightness(colors["PrimaryBackgroundColor"]).Should().BeInRange(10, 20, $"{theme} must be dark, but not black");
        Contrast(colors["BorderStrongColor"], colors["SecondaryBackgroundColor"]).Should()
            .BeGreaterThanOrEqualTo(1.8, $"control outlines must be visible in {theme}");
    }

    private static string ThisFile([CallerFilePath] string path = "") => path;

    private static IEnumerable<string> ThemeNames() =>
        Directory.GetFiles(Path.Combine(AppFolder, "Themes"), "*Theme.axaml")
            .Select(f => Path.GetFileName(f).Replace("Theme.axaml", string.Empty))
            .Where(t => t != "Base");

    private static TheoryData<string> ToTheoryData(IEnumerable<string> values)
    {
        var data = new TheoryData<string>();
        foreach (var value in values)
        {
            data.Add(value);
        }

        return data;
    }

    private static Dictionary<string, (double R, double G, double B)> LoadTheme(string theme)
    {
        var text = File.ReadAllText(Path.Combine(AppFolder, "Themes", $"{theme}Theme.axaml"));
        return Regex.Matches(text, @"<Color x:Key=""(\w+)"">#([0-9A-Fa-f]{6,8})</Color>")
            .ToDictionary(m => m.Groups[1].Value, m => Parse(m.Groups[2].Value));
    }

    private static (double R, double G, double B) Parse(string hex)
    {
        var rgb = hex[^6..];
        double Channel(int i) => int.Parse(rgb.AsSpan(i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255d;
        return (Channel(0), Channel(2), Channel(4));
    }

    private static double Luminance((double R, double G, double B) c)
    {
        static double Linear(double v) => v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        return (0.2126 * Linear(c.R)) + (0.7152 * Linear(c.G)) + (0.0722 * Linear(c.B));
    }

    private static double Contrast((double R, double G, double B) a, (double R, double G, double B) b)
    {
        var (la, lb) = (Luminance(a), Luminance(b));
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    private static double Lightness((double R, double G, double B) c)
    {
        var y = Luminance(c);
        return y <= 0.008856 ? y * 903.3 : (116 * Math.Cbrt(y)) - 16;
    }
}
