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
