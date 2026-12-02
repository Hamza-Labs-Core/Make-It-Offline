using FluentAssertions;
using MakeItOffline.Avalonia.Models.Data;
using Microsoft.EntityFrameworkCore;

namespace MakeItOffline.Cli.Tests;

/// <summary>Subscriptions → Rules: rules that skip or download what a check finds (issue plan 02, stories 8 and 9).</summary>
[Collection(AppCollection.Name)]
public sealed class RuleTests(AppFixture app) : IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        await app.RunAsync("home");
        await app.RunAsync("open", "subscriptions");
        await app.RunAsync("clear", "textbox:Search channels and playlists...");
        await app.RunAsync("click", "tab:Rules");
        await app.RunAsync("vm", "run", "DownloadRules.CloseEditor");
        await app.RunAsync("vm", "run", "DownloadRules.CancelDelete");
        await app.RunAsync("vm", "run", "DownloadRules.CloseTestResult");
    }

    public async Task DisposeAsync()
    {
        // Tests here open Queue → Operations; the other tests expect the Downloads tab and its toolbar
        await app.RunAsync("open", "queue");
        await app.RunAsync("click", "tab:Downloads");
        await app.RunAsync("open", "subscriptions");
        await app.RunAsync("click", "tab:Channels");
    }

    [Fact]
    public async Task SeededRule_ShouldBeListedSwitchedOff()
    {
        await app.RunAsync("wait", $"row:{AppFixture.SeededRule}");
        var row = await app.RunAsync("text", $"row:{AppFixture.SeededRule}");
        row.Should().Contain("Download").And.Contain("title contains 'only the seeded rule'").And.Contain("All channels and playlists");
        (await app.RunAsync("get", $"row:{AppFixture.SeededRule} >> Rule on")).Should().Be("off");
    }

    [Fact]
    public async Task Test_ShouldListTheMatchingLibraryVideosWithoutSavingAnything()
    {
        await app.RunAsync("click", "+ Add rule");
        await app.RunAsync("type", "Rule name", "Video 1x");
        await app.RunAsync("type", "Condition text", "seeded video 1");
        await app.RunAsync("click", "button:Test this rule");
        await app.RunAsync("wait", "button:Close test result");
        var result = await app.RunAsync("text");
        result.Should().Contain("A seeded video 10").And.Contain("A seeded video 19").And.Contain("would skip");
        await app.RunAsync("click", "button:Cancel rule");

        await using var context = app.OpenDatabase();
        (await context.DownloadRules.CountAsync(r => r.Name == "Video 1x")).Should().Be(0);
    }

    [Fact]
    public async Task SkipRule_ShouldLeaveTheVideoOutOfTheNextCheck()
    {
        await app.RunAsync("click", "tab:Channels");
        await app.RunAsync("set", "Toggle List/Grid view", "off");
        await app.RunAsync("click", "+ Add");
        await app.RunAsync("type", "textbox:URL", "https://www.youtube.com/@ruletest");
        await app.RunAsync("click", "button:Add Subscription");
        await app.RunAsync("wait", "row:Fake ruletest", "--timeout", "30");
        try
        {
            // A skip rule for one of its three videos, only for this channel
            await app.RunAsync("click", "tab:Rules");
            await app.RunAsync("click", "+ Add rule");
            await app.RunAsync("type", "Rule name", "Skip ruletest1");
            await app.RunAsync("set", "Rule effect", "Skip: do not offer it for download");
            await app.RunAsync("type", "Condition text", "ruletest1");
            await app.RunAsync("check", "Only Channel: Fake ruletest");
            await app.RunAsync("click", "button:Save rule");
            await app.RunAsync("wait", "row:Skip ruletest1", "--value", "Only Fake ruletest");

            await app.RunAsync("click", "tab:Channels");
            await app.RunAsync("click", "row:Fake ruletest >> Check for new videos");
            await app.RunAsync("open", "queue");
            await app.RunAsync("click", "tab:Operations");
            await app.RunAsync("wait", "row:Check Fake ruletest", "--value", "Found 2 new video(s) - click Download All to queue (1 skipped, 0 queued by rules)", "--timeout", "60");

            await using (var context = app.OpenDatabase())
            {
                var rule = await context.DownloadRules.SingleAsync(r => r.Name == "Skip ruletest1");
                rule.MatchCount.Should().Be(1);
                rule.GetActions().Effect.Should().Be(RuleEffect.Skip);
            }

            // The match is shown on the rule
            await app.RunAsync("open", "subscriptions");
            await app.RunAsync("click", "tab:Rules");
            await app.RunAsync("click", "button:Refresh rules");
            await app.RunAsync("wait", "row:Skip ruletest1", "--value", "1 match");
        }
        finally
        {
            await app.RunAsync("open", "subscriptions");
            await app.RunAsync("click", "tab:Rules");
            await app.TryRunAsync("click", "row:Skip ruletest1 >> Delete rule");
            await app.TryRunAsync("click", "button:Confirm delete rule");
            await app.ForgetChannelsAtAsync("@ruletest");
        }
    }
}
