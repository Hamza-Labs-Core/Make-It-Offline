using System.Linq;
using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;
using Xunit;

namespace MakeItOffline.Tests.Models;

/// <summary>
/// A download keeps its own tool output so the details dialog can show it after the terminal is reused.
/// </summary>
public sealed class DownloadItemOutputTests
{
    [Fact]
    public void AppendOutput_ShouldKeepTheLast400LinesInOrder()
    {
        var item = new DownloadItem();
        foreach (var number in Enumerable.Range(1, 450))
            item.AppendOutput($"line {number}");

        var lines = item.GetOutput().Split(System.Environment.NewLine);

        lines.Should().HaveCount(400);
        lines.First().Should().Be("line 51");
        lines.Last().Should().Be("line 450");
    }

    [Fact]
    public void TerminalMirror_ShouldCopyEveryLineToTheDownload()
    {
        var item = new DownloadItem();
        var terminal = new TerminalInstance { Mirror = item.AppendOutput };

        terminal.AppendLine("ERROR: [youtube] Sign in to confirm you're not a bot");

        item.GetOutput().Should().Be("ERROR: [youtube] Sign in to confirm you're not a bot");
    }
}
