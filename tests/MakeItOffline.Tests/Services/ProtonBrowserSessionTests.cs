using FluentAssertions;
using MakeItOffline.Avalonia.Services.Proton;
using Xunit;

namespace MakeItOffline.Tests.Services;

public sealed class ProtonBrowserSessionTests
{
    [Theory]
    [InlineData("opera.exe", true)]
    [InlineData("msedge.exe", true)]
    [InlineData("chrome.exe", true)]
    [InlineData("brave.exe", true)]
    [InlineData("vivaldi.exe", true)]
    [InlineData("firefox.exe", false)]
    public void IsSupportedBrowser_ShouldRequireChromiumAutomation(string path, bool expected)
    {
        ProtonBrowserSession.IsSupportedBrowser(path).Should().Be(expected);
    }

    [Fact]
    public void OrderBrowserCandidates_ShouldSkipUnsupportedDefaultAndFallBackToInstalled()
    {
        var ordered = ProtonBrowserSession.OrderBrowserCandidates(
            null,
            @"C:\Program Files\Mozilla Firefox\firefox.exe",
            [@"C:\Edge\msedge.exe", @"C:\Chrome\chrome.exe"]);

        ordered.Should().Equal(@"C:\Edge\msedge.exe", @"C:\Chrome\chrome.exe");
    }

    [Fact]
    public void OrderBrowserCandidates_ShouldPutBraveFirstInAutomaticOrder()
    {
        var ordered = ProtonBrowserSession.OrderBrowserCandidates(
            null,
            @"C:\Edge\msedge.exe",
            [@"C:\Edge\msedge.exe", @"C:\Chrome\chrome.exe", @"C:\Brave\brave.exe"]);

        ordered.Should().Equal(@"C:\Brave\brave.exe", @"C:\Edge\msedge.exe", @"C:\Chrome\chrome.exe");
    }

    [Fact]
    public void OrderBrowserCandidates_ShouldPutTheChosenBrowserFirstWithoutDuplicates()
    {
        var ordered = ProtonBrowserSession.OrderBrowserCandidates(
            @"C:\Chrome\chrome.exe",
            @"C:\Brave\brave.exe",
            [@"C:\Edge\msedge.exe", @"c:\brave\BRAVE.exe", @"c:\chrome\chrome.exe"]);

        ordered.Should().Equal(@"C:\Chrome\chrome.exe", @"C:\Brave\brave.exe", @"C:\Edge\msedge.exe");
    }

    [Fact]
    public void OrderBrowserCandidates_ShouldReturnEmptyWhenNoChromiumBrowserExists()
    {
        ProtonBrowserSession.OrderBrowserCandidates(null, @"C:\Firefox\firefox.exe", [@"C:\Firefox\firefox.exe"])
            .Should().BeEmpty();
    }

    [Fact]
    public void MergeBrowserList_ShouldUseWindowsNamesPutBraveFirstAndMarkUnsupportedBrowsers()
    {
        var browsers = ProtonBrowserSession.MergeBrowserList(
            [
                ("Firefox", @"C:\Mozilla Firefox\firefox.exe"),
                ("Google Chrome", @"C:\Chrome\chrome.exe"),
                ("Opera Stable", @"C:\Opera\opera.exe"),
                ("Brave", @"C:\Brave\brave.exe")
            ],
            @"C:\Mozilla Firefox\firefox.exe",
            [@"C:\Edge\msedge.exe", @"c:\chrome\CHROME.exe"]);

        browsers.Should().Equal(
            new InstalledBrowser("Brave", @"C:\Brave\brave.exe", true),
            new InstalledBrowser("Google Chrome", @"C:\Chrome\chrome.exe", true),
            new InstalledBrowser("Opera Stable", @"C:\Opera\opera.exe", true),
            new InstalledBrowser("Microsoft Edge", @"C:\Edge\msedge.exe", true),
            new InstalledBrowser("Firefox", @"C:\Mozilla Firefox\firefox.exe", false));
    }

    [Fact]
    public void MergeBrowserList_WithNothingRegistered_ShouldStillListBrowsersFoundOnDisk()
    {
        ProtonBrowserSession.MergeBrowserList([], null, [@"C:\Edge\msedge.exe"])
            .Should().Equal(new InstalledBrowser("Microsoft Edge", @"C:\Edge\msedge.exe", true));
    }

    [Theory]
    [InlineData(@"C:\x\msedge.exe", "Microsoft Edge")]
    [InlineData(@"C:\x\brave.exe", "Brave")]
    [InlineData("/Applications/Brave Browser.app/Contents/MacOS/Brave Browser", "Brave")]
    [InlineData("/usr/bin/google-chrome", "Google Chrome")]
    public void GetBrowserDisplayName_ShouldReturnFriendlyName(string path, string expected)
    {
        ProtonBrowserSession.GetBrowserDisplayName(path).Should().Be(expected);
    }

    [Theory]
    [InlineData("""[{"name":"Session-Id","value":"s"},{"name":"AUTH-abc123","value":"token"}]""", "abc123")]
    [InlineData("""[{"name":"AUTH-abc123","value":"token"},{"name":"x-pm-uid","value":"uid-from-cookie"}]""", "uid-from-cookie")]
    [InlineData("""[{"name":"Session-Id","value":"s"}]""", null)]
    [InlineData("""[{"name":"AUTH-","value":"token"}]""", null)]
    public void ReadUid_ShouldFindTheProtonSessionId(string cookiesJson, string? expected)
    {
        using var cookies = System.Text.Json.JsonDocument.Parse(cookiesJson);

        ProtonBrowserSession.ReadUid(cookies.RootElement).Should().Be(expected);
    }

    [Fact]
    public void TryExtractExecutable_ShouldReadQuotedWindowsCommand()
    {
        ProtonBrowserSession.TryExtractExecutable(
            @"""C:\Program Files\Opera\opera.exe"" --single-argument %1")
            .Should().Be(@"C:\Program Files\Opera\opera.exe");
    }

    [Fact]
    public void TryExtractExecutable_ShouldReadUnquotedPathWithSpaces()
    {
        ProtonBrowserSession.TryExtractExecutable(
            @"C:\Program Files\Google\Chrome\Application\chrome.exe %1")
            .Should().Be(@"C:\Program Files\Google\Chrome\Application\chrome.exe");
    }
}
