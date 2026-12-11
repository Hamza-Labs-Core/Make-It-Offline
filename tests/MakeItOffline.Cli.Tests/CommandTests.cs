using FluentAssertions;
using MakeItOffline.Avalonia.Automation;

namespace MakeItOffline.Cli.Tests;

/// <summary>
/// The commands themselves.
/// </summary>
[Collection(AppCollection.Name)]
public sealed class CommandTests(AppFixture app) : IAsyncLifetime
{
    public async Task InitializeAsync() => await app.RunAsync("home");

    public Task DisposeAsync() => Task.CompletedTask;

    [Theory]
    [InlineData("click Save", new[] { "click", "Save" })]
    [InlineData("type \"textbox:URL\" \"two words\"", new[] { "type", "textbox:URL", "two words" })]
    [InlineData("type a \"say \"\"hi\"\"\"", new[] { "type", "a", "say \"hi\"" })]
    [InlineData("clear \"\"", new[] { "clear", "" })]
    [InlineData("click #Name", new[] { "click", "#Name" })]
    [InlineData("# a comment", new string[0])]
    [InlineData("   ", new string[0])]
    public void CommandLine_ShouldSplitIntoWords(string line, string[] words)
    {
        CommandLine.Split(line).Should().Equal(words);
    }

    [Fact]
    public void Channel_ShouldDependOnTheData()
    {
        AutomationChannel.GetName("a").Should().Be(AutomationChannel.GetName("a")).And.NotBe(AutomationChannel.GetName("b"));
    }

    [Fact]
    public async Task Help_ShouldExplainEveryCommand()
    {
        var help = await app.RunAsync("help");
        var names = help.Split("Selectors:")[0].Split('\n').Skip(1).Select(l => l.Trim().Split(' ')[0]).Where(n => n.Length > 0).ToList();
        names.Should().HaveCountGreaterThan(25);

        foreach (var name in names)
        {
            (await app.RunAsync("help", name)).Should().StartWith(name);
        }
    }

    [Fact]
    public async Task Refusals_ShouldSayWhy()
    {
        await app.RunAsync("open", "library");
        (await app.FailAsync("jump")).Should().Contain("no command 'jump'");
        (await app.FailAsync("open", "nowhere")).Should().Contain("library");
        (await app.FailAsync("click")).Should().Contain("Missing");
        (await app.FailAsync("click", "No such thing")).Should().Contain("Nothing visible matches");
        (await app.FailAsync("click", "Toggle favorite")).Should().Contain("Pick one");
        (await app.FailAsync("click", "row:9999")).Should().Contain("There is no row");
        (await app.FailAsync("set", "Show", "Nonsense")).Should().Contain("Favorites");
        (await app.FailAsync("press", "NoKey")).Should().Contain("is not a key");
        (await app.FailAsync("wait", "No such thing", "--timeout", "0.3")).Should().Contain("in vain");
        await app.RunAsync("vm", "set", "MainWindow.Settings.Window.CloseToTray", "false");
        try
        {
            (await app.FailAsync("close")).Should().Contain("main window");
        }
        finally
        {
            await app.RunAsync("vm", "set", "MainWindow.Settings.Window.CloseToTray", "true");
        }
        (await app.FailAsync("get", "e9999")).Should().NotBeEmpty();
        (await app.FailAsync("scroll", "down")).Should().Contain("not a number");
        (await app.FailAsync("vm", "run", "Nothing.Do")).Should().Contain("no view model");
        (await app.FailAsync("vm", "run", "Library.Nothing")).Should().Contain("no command");
    }

    [Fact]
    public async Task References_ShouldWorkUntilTheControlIsGone()
    {
        await app.RunAsync("open", "queue");
        var line = (await app.RunAsync("tree")).Split('\n').First(l => l.Contains("\"Add URL\""));
        var reference = line.Trim().Split(' ')[0];
        (await app.RunAsync("get", reference, "label")).Should().Be("Add URL");
        (await app.RunAsync("get", reference, "kind")).Should().Be("button");
        (await app.RunAsync("get", reference, "tooltip")).Should().Be("Add URL");

        await app.RunAsync("open", "library");
        (await app.FailAsync("click", reference)).Should().Contain("is gone");
    }

    [Fact]
    public async Task Script_ShouldRunUntilACommandFails()
    {
        var script = Path.Combine(app.Root, "script.mio");
        await File.WriteAllLinesAsync(script, ["# go to the queue", "open queue", "", "get \"Add URL\" label", "click Nowhere", "open library"]);

        var (code, output, error) = await app.TryRunAsync("run", script);

        code.Should().Be(1);
        output.Should().Contain("Add URL").And.NotContain("Opened library");
        error.Should().Contain("Stopped at line 5");
        (await app.FailAsync("run", "missing.mio")).Should().Contain("no file");
    }

    [Fact]
    public async Task WindowsAndKeys_ShouldBeControllable()
    {
        await app.RunAsync("open", "library");
        await app.RunAsync("resize", "1200", "760");
        (await app.RunAsync("windows")).Should().Contain("1200x760");
        await app.RunAsync("resize", "1360", "820");

        await app.RunAsync("focus", "Search videos...");
        await app.RunAsync("type", "Search videos...", "abc");
        await app.RunAsync("press", "Ctrl+A");
        await app.RunAsync("press", "Delete");
        (await app.RunAsync("get", "Search videos...")).Should().BeEmpty();

        await app.RunAsync("scroll", "5", "#VideoListBox");
        await app.RunAsync("scroll", "-5", "#VideoListBox");
        await app.RunAsync("doubleclick", "#VideoListBox");
        await app.RunAsync("sleep", "0.1");
        (await app.RunAsync("options", "Show")).Should().Contain("Favorites");
        (await app.RunAsync("status")).Should().StartWith("ready");
    }

    [Fact]
    public async Task OtherData_ShouldBeAnotherApplication()
    {
        var other = Path.Combine(app.Root, "other-data");
        var (code, _, error) = await app.TryRunAsync("--data", other, "status");
        code.Should().Be(2);
        error.Should().Contain("mio start");
    }

    [Fact]
    public async Task AbandonedChannel_ShouldNotBeWaitedFor()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var data = Path.Combine(app.Root, "crashed");
        var channel = AutomationChannel.GetName(Path.Combine(data, "Local"));
        var leftover = AutomationChannel.GetSocketPath(channel);
        await File.WriteAllTextAsync(leftover, string.Empty);
        try
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            (await app.TryRunAsync("--data", data, "status")).Code.Should().Be(2);
            watch.Elapsed.Should().BeGreaterThan(TimeSpan.FromMilliseconds(400), "the channel was tried")
                .And.BeLessThan(TimeSpan.FromSeconds(10));
        }
        finally
        {
            File.Delete(leftover);
        }
    }

    [Fact]
    public async Task Drag_OntoSomethingThatIsNotThere_ShouldSayWhy()
    {
        await app.RunAsync("open", "library");

        (await app.FailAsync("drag", "#VideoListBox >> row:1", "treeitem:No such folder")).Should().Contain("Nothing visible matches");
        (await app.RunAsync("help", "drag")).Should().Contain("<target>");
    }
}
