using System;
using System.IO;
using System.Linq;
using FluentAssertions;
using MakeItOffline.Avalonia.Services;
using Moq;
using Xunit;

namespace MakeItOffline.Tests.Services;

public sealed class BrowserDetectorTests : IDisposable
{
    private readonly string _home = Path.Combine(Path.GetTempPath(), "MakeItOfflineTests", $"browsers-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_home))
            Directory.Delete(_home, recursive: true);
    }

    private BrowserDetector Detector(BrowserPlatform platform) =>
        new(BrowserLocations.UnderHome(platform, _home), Mock.Of<ILoggerService>());

    private string Make(params string[] parts)
    {
        var path = Path.Combine([_home, .. parts]);
        Directory.CreateDirectory(path);
        return path;
    }

    private void Write(string content, params string[] parts)
    {
        var path = Path.Combine([_home, .. parts]);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    [Fact]
    public void NothingInstalled_ShouldFindNothing()
    {
        Detector(BrowserPlatform.Windows).Detect().Should().BeEmpty();
        Detector(BrowserPlatform.Linux).Detect().Should().BeEmpty();
        Detector(BrowserPlatform.MacOS).Detect().Should().BeEmpty();
    }

    [Fact]
    public void Chrome_ShouldListTheProfilesWithTheNamesTheBrowserShows()
    {
        var userData = Make("AppData", "Local", "Google", "Chrome", "User Data");
        Make("AppData", "Local", "Google", "Chrome", "User Data", "Default");
        Make("AppData", "Local", "Google", "Chrome", "User Data", "Profile 1");
        // "Profile 9" is in Local State but its folder is gone
        File.WriteAllText(Path.Combine(userData, "Local State"),
            """{"profile":{"info_cache":{"Profile 1":{"name":"Work"},"Default":{"name":"Me"},"Profile 9":{"name":"Old"}}}}""");

        var chrome = Detector(BrowserPlatform.Windows).Detect().Single();

        chrome.Id.Should().Be("chrome");
        chrome.IsChromiumBased.Should().BeTrue();
        chrome.Profiles.Should().Equal(new BrowserProfileInfo("Default", "Me"), new BrowserProfileInfo("Profile 1", "Work"));
    }

    [Fact]
    public void Edge_WithoutLocalState_ShouldListTheProfileFolders()
    {
        Make("AppData", "Local", "Microsoft", "Edge", "User Data", "Default");
        Make("AppData", "Local", "Microsoft", "Edge", "User Data", "Profile 2");
        Make("AppData", "Local", "Microsoft", "Edge", "User Data", "Crashpad");

        var edge = Detector(BrowserPlatform.Windows).Detect().Single();

        edge.Id.Should().Be("edge");
        edge.Profiles.Select(p => p.Id).Should().Equal("Default", "Profile 2");
    }

    [Fact]
    public void UnreadableLocalState_ShouldNotHideOtherBrowsers()
    {
        Make("AppData", "Local", "Google", "Chrome", "User Data", "Default");
        Write("{ not json", "AppData", "Local", "Google", "Chrome", "User Data", "Local State");
        Make("AppData", "Local", "BraveSoftware", "Brave-Browser", "User Data", "Default");

        Detector(BrowserPlatform.Windows).Detect().Select(b => b.Id).Should().Equal("brave");
    }

    [Fact]
    public void Opera_ShouldBeFoundOnlyWithItsCookies()
    {
        Make("AppData", "Roaming", "Opera Software", "Opera Stable");
        Detector(BrowserPlatform.Windows).Detect().Should().BeEmpty();

        Write("", "AppData", "Roaming", "Opera Software", "Opera Stable", "Network", "Cookies");
        var opera = Detector(BrowserPlatform.Windows).Detect().Single();
        opera.Id.Should().Be("opera");
        opera.Profiles.Should().BeEmpty();
    }

    [Fact]
    public void Firefox_ShouldListItsProfilesWithTheOneItOpensFirst()
    {
        var release = Make("AppData", "Roaming", "Mozilla", "Firefox", "Profiles", "abc.default-release");
        var old = Make("AppData", "Roaming", "Mozilla", "Firefox", "Profiles", "xyz.default");
        Write("""
              [Install308046B0AF4A39CB]
              Default=Profiles/abc.default-release
              Locked=1

              [Profile1]
              Name=default
              IsRelative=1
              Path=Profiles/xyz.default
              Default=1

              [Profile0]
              Name=default-release
              IsRelative=1
              Path=Profiles/abc.default-release

              [Profile2]
              Name=gone
              IsRelative=1
              Path=Profiles/gone
              """, "AppData", "Roaming", "Mozilla", "Firefox", "profiles.ini");

        var firefox = Detector(BrowserPlatform.Windows).Detect().Single();

        firefox.Id.Should().Be("firefox");
        firefox.IsChromiumBased.Should().BeFalse();
        firefox.Profiles.Should().Equal(new BrowserProfileInfo(release, "default-release"), new BrowserProfileInfo(old, "default"));
    }

    [Fact]
    public void Firefox_OnLinux_ShouldAlsoBeFoundInSnap()
    {
        var profile = Make("snap", "firefox", "common", ".mozilla", "firefox", "p1.default");
        Write("[Profile0]\nName=default\nIsRelative=1\nPath=p1.default\nDefault=1\n",
            "snap", "firefox", "common", ".mozilla", "firefox", "profiles.ini");

        var firefox = Detector(BrowserPlatform.Linux).Detect().Single();

        firefox.Profiles.Should().Equal(new BrowserProfileInfo(profile, "default"));
    }

    [Fact]
    public void Firefox_WithAnAbsoluteProfilePath_ShouldUseIt()
    {
        var elsewhere = Make("elsewhere", "profile");
        Write($"[Profile0]\nName=portable\nIsRelative=0\nPath={elsewhere}\n", ".mozilla", "firefox", "profiles.ini");

        Detector(BrowserPlatform.Linux).Detect().Single().Profiles.Should().Equal(new BrowserProfileInfo(elsewhere, "portable"));
    }

    [Fact]
    public void ChromeOnLinuxAndMac_ShouldBeFoundInTheirFolders()
    {
        Make(".config", "google-chrome", "Default");
        Detector(BrowserPlatform.Linux).Detect().Select(b => b.Id).Should().Equal("chrome");

        Make("Library", "Application Support", "Microsoft Edge", "Default");
        Detector(BrowserPlatform.MacOS).Detect().Select(b => b.Id).Should().Equal("edge");
    }

    [Fact]
    public void Safari_ShouldBeFoundOnlyOnMac()
    {
        Write("", "Library", "Containers", "com.apple.Safari", "Data", "Library", "Cookies", "Cookies.binarycookies");

        Detector(BrowserPlatform.MacOS).Detect().Select(b => b.Id).Should().Equal("safari");
        Detector(BrowserPlatform.Linux).Detect().Should().BeEmpty();
    }

    [Fact]
    public void Supported_ShouldAllPassTheDownloadSettingsCheck()
    {
        foreach (var (id, _) in BrowserDetector.Supported)
            new MakeItOffline.Avalonia.Models.DownloadSettings { CookiesFromBrowser = id }.Validate().Should().BeTrue(id);
    }

    [Fact]
    public void HomeOverride_ShouldPutEveryFolderUnderIt()
    {
        var previous = Environment.GetEnvironmentVariable(BrowserLocations.HomeOverrideVariable);
        try
        {
            Environment.SetEnvironmentVariable(BrowserLocations.HomeOverrideVariable, _home);
            var locations = BrowserLocations.FromEnvironment();
            locations.Home.Should().Be(_home);
            locations.LocalAppData.Should().StartWith(_home);
            locations.RoamingAppData.Should().StartWith(_home);
            locations.ConfigHome.Should().StartWith(_home);
        }
        finally
        {
            Environment.SetEnvironmentVariable(BrowserLocations.HomeOverrideVariable, previous);
        }
    }
}
