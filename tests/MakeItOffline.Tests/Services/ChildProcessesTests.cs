using System;
using System.Diagnostics;
using FluentAssertions;
using MakeItOffline.Avalonia.Services;
using Xunit;

namespace MakeItOffline.Tests.Services;

public class ChildProcessesTests
{
    [Theory]
    [InlineData("yt-dlp -f best https://example.com/v1", true)]
    [InlineData("yt-dlp \"https://example.com/v1\" -f best", true)]
    [InlineData("yt-dlp https://example.com/v12 https://example.com/v1", true)]
    [InlineData("yt-dlp https://example.com/v12", false)]
    [InlineData("yt-dlp --version", false)]
    [InlineData("", false)]
    public void HasArgument_ShouldOnlyFindWholeArguments(string commandLine, bool expected)
    {
        ChildProcesses.HasArgument(commandLine, "https://example.com/v1").Should().Be(expected);
    }

    [Fact]
    public void Kill_ShouldEndOnlyTheMatchingChild()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var wanted = Start("127.0.0.11");
        using var other = Start("127.0.0.12");
        try
        {
            ChildProcesses.Kill("ping.exe", "127.0.0.99").Should().Be(0);
            ChildProcesses.Kill("ping.exe", "127.0.0.11").Should().Be(1);

            wanted.WaitForExit(TimeSpan.FromSeconds(5)).Should().BeTrue();
            other.HasExited.Should().BeFalse();
        }
        finally
        {
            other.Kill();
        }

        static Process Start(string address) => Process.Start(
            new ProcessStartInfo("ping.exe", $"-n 60 {address}") { UseShellExecute = false, CreateNoWindow = true })!;
    }
}
