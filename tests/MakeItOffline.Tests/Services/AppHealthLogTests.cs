using System;
using System.IO;
using System.Linq;
using FluentAssertions;
using MakeItOffline.Avalonia.Services;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Display;
using Serilog.Parsing;
using Xunit;

namespace MakeItOffline.Tests.Services;

/// <summary>
/// The app log keeps what explains how the app runs (steps, timings, counts, errors and where they happened) and hides
/// what belongs to the person: addresses, titles, names and paths.
/// </summary>
public sealed class AppHealthLogTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "AppHealthLog-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, true);
        }
        catch (IOException)
        {
            // Cleaned up with the temp folder later
        }
    }

    private static LogEvent Event(string template, Exception? exception = null, params (string Name, object? Value)[] properties) =>
        new(DateTimeOffset.Now, LogEventLevel.Information, exception, new MessageTemplateParser().Parse(template),
            properties.Select(p => new LogEventProperty(p.Name, new ScalarValue(p.Value))));

    private static string Render(LogEvent logEvent)
    {
        // As the log file writes it
        var writer = new StringWriter();
        new MessageTemplateTextFormatter("{Message:lj}{NewLine}{Exception}").Format(AppHealthLog.Mask(logEvent), writer);
        return writer.ToString().TrimEnd();
    }

    [Fact]
    public void Text_ShouldBeHidden_ButNumbersAndTheWordingKept()
    {
        var text = Render(Event("Downloaded {Title} from {Url} to {FilePath}: {Bytes} bytes in {Elapsed} ms", null,
            ("Title", "My holiday video"), ("Url", "https://youtube.com/watch?v=abc"), ("FilePath", @"C:\Users\someone\Videos\a.mp4"),
            ("Bytes", 1234L), ("Elapsed", 56)));

        text.Should().Be("Downloaded ‹hidden› from ‹hidden› to ‹hidden›: 1234 bytes in 56 ms");
    }

    [Fact]
    public void StepsAndStates_ShouldStayReadable()
    {
        Render(Event("Initialization step {Current}/{Total}: {Step}", null, ("Current", 3), ("Total", 10), ("Step", "Initializing database...")))
            .Should().Be("Initialization step 3/10: Initializing database...");
        Render(Event("Freeze while: {Activity}; healthy: {Ok}", null, ("Activity", "Running"), ("Ok", true)))
            .Should().Be("Freeze while: Running; healthy: true");
    }

    [Fact]
    public void Errors_ShouldKeepTheirTypeAndCode_ButHideAddressesAndPaths()
    {
        Exception error;
        try
        {
            throw new InvalidOperationException(@"Could not open C:\Users\someone\Videos\My holiday.mp4 from https://example.com/v?id=1 named 'Secret title'");
        }
        catch (Exception ex)
        {
            error = ex;
        }

        var text = Render(Event("Download failed: {Message}", error, ("Message", error.Message)));

        text.Should().StartWith("Download failed: ‹hidden›");
        text.Should().Contain("System.InvalidOperationException").And.Contain(nameof(Errors_ShouldKeepTheirTypeAndCode_ButHideAddressesAndPaths));
        text.Should().NotContain("someone").And.NotContain("holiday").And.NotContain("example.com").And.NotContain("Secret title");
    }

    [Theory]
    [InlineData(@"Access to the path 'O:\Shows\Name\file.mkv' is denied.", "Access to the path ‹hidden› is denied.")]
    // Nothing tells where a path with spaces ends, so the rest of the line is hidden
    [InlineData(@"Folder C:\Users\me\My Videos\Some Channel does not exist", "Folder ‹hidden›")]
    [InlineData(@"\\server\share\videos is offline", "‹hidden› is offline")]
    [InlineData("No such file: /home/me/Videos/x.mp4", "No such file: ‹hidden›")]
    [InlineData("database is locked", "database is locked")]
    public void Details_ShouldBeHiddenInText(string text, string expected) =>
        AppHealthLog.HideDetails(text).Should().Be(expected);

    [Fact]
    public void File_ShouldHoldTheMaskedEvents()
    {
        using (var log = new LoggerConfiguration().WriteTo.Sink(new AppHealthLog(_folder, "{Message:lj}{NewLine}{Exception}")).CreateLogger())
        {
            log.Information("Added {Url} with {Count} videos", "https://youtube.com/@someone", 12);
        }

        var file = Directory.GetFiles(_folder, "app-*.log").Single();
        File.ReadAllText(file).Should().Contain("Added ‹hidden› with 12 videos").And.NotContain("someone");
    }
}
