namespace MakeItOffline.Cli.Tests;

/// <summary>
/// Visits every screen in every state, and looks at what is there.
/// </summary>
internal sealed class Tour(AppFixture app)
{
    private const string Items = "#QueueItemsControl";

    public async Task RunAsync()
    {
        await LibraryAsync();
        await QueueAsync();
        await SubscriptionsAsync();
        await DialogsAsync();
        await SettingsAsync();
        await HiddenScreensAsync();
        await app.RunAsync("home");
    }

    private async Task DoAsync(params string[] args) => await app.RunAsync(args);

    private async Task LookAsync() => await app.RunAsync("tree");

    private async Task LookAtMenuAsync(string selector)
    {
        await DoAsync("menu", selector);
        await LookAsync();
    }

    private async Task LibraryAsync()
    {
        await DoAsync("home");
        await DoAsync("set", "Show", "All Videos");
        await DoAsync("clear", "Search videos...");
        await LookAsync();
        await DoAsync("click", "More options");
        await LookAsync();
        await DoAsync("press", "Escape");

        await DoAsync("click", "item:Seeded channel");
        await DoAsync("wait", "button:All Videos");
        await LookAsync();
        await DoAsync("click", "button:All Videos");

        await LibraryFoldersAsync();

        await DoAsync("click", "toggle:Select");
        await LookAsync();
        await FileAndMarkAsync();
        await DoAsync("click", "toggle:Cancel");

        await DoAsync("click", "Toggle between list and gallery view");
        await LookAsync();
        await DoAsync("click", "Toggle between list and gallery view");

        await DoAsync("contextmenu", "#VideoListBox >> row:1");
        await LookAsync();
        await DoAsync("press", "Escape");

        await DoAsync("click", "#VideoListBox >> row:1 >> Remove from library");
        await LookAsync();
        await DoAsync("click", "button:Cancel");

        await DoAsync("click", "#VideoListBox >> row:1 >> Video info");
        await LookAsync();
        await DoAsync("click", "button:Close");

        // Removing a channel from the library: its menu, then the confirmation (cancelled)
        await DoAsync("contextmenu", "item:Seeded channel");
        await LookAsync();
        await DoAsync("click", "menuitem:Remove from library…");
        await LookAsync();
        await DoAsync("click", "button:Cancel");

        await DoAsync("open", "job");
        await DoAsync("vm", "set", "StatusBar.IsExpanded", "true");
        await LookAsync();
        await DoAsync("vm", "run", "StatusBar.CancelAll");
        await DoAsync("wait", "button:Clear Completed");
        await LookAsync();
        await DoAsync("vm", "set", "StatusBar.IsExpanded", "false");

        await DoAsync("open", "notification");
        await LookAsync();
        await DoAsync("click", "button:Do it");
    }

    /// <summary>
    /// The Library folders section: its name dialog (with a refused name), the tree's menu and the delete question.
    /// </summary>
    private async Task LibraryFoldersAsync()
    {
        await DoAsync("click", "expander:Library folders");
        await LookAsync();
        await DoAsync("click", "expander:Library folders");

        await DoAsync("click", "button:New library folder");
        await DoAsync("click", "#LibraryFolderDialog >> button:Save");
        await LookAsync();
        await DoAsync("type", "Library folder name", "Tour folder");
        await DoAsync("click", "#LibraryFolderDialog >> button:Save");
        await DoAsync("wait", "treeitem:Tour folder");

        await DoAsync("contextmenu", "treeitem:Tour folder");
        await LookAsync();
        await DoAsync("press", "Escape");
        await DoAsync("menu", "treeitem:Tour folder", "New subfolder…");
        await DoAsync("type", "Library folder name", "Tour subfolder");
        await DoAsync("click", "#LibraryFolderDialog >> button:Save");
        await DoAsync("wait", "treeitem:Tour subfolder");
        await DoAsync("menu", "treeitem:Tour subfolder", "Delete…");
        await LookAsync();
        await DoAsync("click", "#DeleteLibraryFolderDialog >> button:Cancel");
        await DoAsync("click", "button:Collapse All");

        await DoAsync("menu", "treeitem:Tour folder", "Rename…");
        await LookAsync();
        await DoAsync("click", "#LibraryFolderDialog >> button:Cancel");

        await DoAsync("click", "treeitem:Tour folder");
        await DoAsync("set", "Include subfolders", "off");
        await LookAsync();
        await DoAsync("set", "Include subfolders", "on");
        await DoAsync("click", "button:All Videos");
    }

    /// <summary>
    /// With a video selected: the library folder picker, the result of an action, and watched marks.
    /// </summary>
    private async Task FileAndMarkAsync()
    {
        await DoAsync("click", "#VideoListBox >> row:1 >> checkbox:*");
        await DoAsync("click", "button:Add to library folder…");
        await LookAsync();
        await DoAsync("click", "#LibraryFolderPicker >> button:New library folder…");
        await LookAsync();
        await DoAsync("click", "#LibraryFolderDialog >> button:Cancel");
        await DoAsync("click", "#LibraryFolderPicker >> treeitem:Tour folder");
        await DoAsync("click", "#LibraryFolderPicker >> button:Add");
        await DoAsync("wait", "button:Dismiss");
        await LookAsync();
        await DoAsync("click", "button:Dismiss");

        await DoAsync("click", "#VideoListBox >> row:1 >> checkbox:*");
        await DoAsync("click", "button:Mark as watched");
        await DoAsync("wait", "button:Dismiss");
        await DoAsync("contextmenu", "#VideoListBox >> row:1");
        await LookAsync();
        await DoAsync("press", "Escape");
        await DoAsync("menu", "#VideoListBox >> row:1", "Mark as unwatched");
        await DoAsync("menu", "#VideoListBox >> row:1", "Remove from library folder");
        await DoAsync("click", "#VideoListBox >> row:1 >> checkbox:*");
        await DoAsync("click", "button:Mark as unwatched");
        await DoAsync("click", "button:Dismiss");

        // Deleting the folders leaves the videos as they were
        await DoAsync("menu", "treeitem:Tour folder", "Delete…");
        await DoAsync("click", "button:Delete library folder");
        await DoAsync("wait", "treeitem:Tour subfolder");
        await DoAsync("menu", "treeitem:Tour subfolder", "Delete…");
        await DoAsync("click", "button:Delete library folder");
        await DoAsync("wait", "treeitem:Tour subfolder", "--gone");
    }

    private async Task QueueAsync()
    {
        await DoAsync("open", "queue");
        await DoAsync("click", "tab:Downloads");
        await DoAsync("vm", "run", "Queue.ClearAll");
        await LookAsync();

        await AddAsync("slow0000091", "fail0000091");
        await DoAsync("wait", $"{Items} >> row:slow0000091 >> Pause", "--timeout", "30");
        await LookAsync();
        await DoAsync("click", $"{Items} >> row:slow0000091 >> Pause");
        await DoAsync("wait", $"{Items} >> row:slow0000091 >> Resume", "--timeout", "30");
        await DoAsync("wait", $"{Items} >> row:fail0000091 >> Retry", "--timeout", "90");
        await LookAsync();

        // Details of a failed download, and its page in the browser
        await DoAsync("click", $"{Items} >> row:fail0000091 >> Download details");
        await LookAsync();
        await DoAsync("click", "button:Open in browser");
        await DoAsync("click", "button:Close");

        // A finished download can be played, shown in its folder and shown in the library
        await AddAsync("tour0000091");
        await DoAsync("wait", $"{Items} >> row:tour0000091 >> Show in library", "--timeout", "60");
        await LookAsync();
        await DoAsync("click", $"{Items} >> row:tour0000091 >> Show in folder");
        await DoAsync("click", $"{Items} >> row:tour0000091 >> Show in library");
        await DoAsync("open", "queue");
        await DoAsync("click", "tab:Downloads");

        await DoAsync("click", "Clear entire queue");
        await LookAsync();
        await DoAsync("click", "button:Cancel");
        await DoAsync("click", "Add multiple URLs");
        await LookAsync();
        await DoAsync("click", "button:Cancel");
        await DoAsync("click", "#AddUrlButton");
        await LookAsync();
        await DoAsync("type", "textbox:URL", "https://www.youtube.com/playlist?list=tourlist");
        await DoAsync("click", "button:Add");
        await DoAsync("wait", "text:Playlist Detected");
        await LookAsync();
        await DoAsync("click", "button:← Back");
        await DoAsync("click", "button:Cancel");

        await DoAsync("click", "tab:Terminal");
        await LookAsync();

        await DoAsync("open", "subscriptions");
        await DoAsync("click", "tab:Channels");
        await DoAsync("click", "row:Seeded channel >> Check for new videos");
        await DoAsync("open", "queue");
        await DoAsync("click", "tab:Operations");
        await DoAsync("wait", "button:Download All", "--timeout", "30");
        await LookAsync();
        await DoAsync("click", "tab:Downloads");

        // The menu of an item, entry by entry
        await DoAsync("contextmenu", $"{Items} >> row:1");
        await LookAsync();
        await DoAsync("click", "menuitem:Set Priority");
        await LookAsync();
        await DoAsync("press", "Escape");
        await DoAsync("home");
        await DoAsync("vm", "run", "Queue.ClearAll");
    }

    private async Task AddAsync(params string[] ids)
    {
        await DoAsync("click", "Add multiple URLs");
        await DoAsync("type", "textbox:URLs", string.Join('\n', ids.Select(i => $"https://www.youtube.com/watch?v={i}")));
        await DoAsync("click", "button:Add All");
        await DoAsync("click", "Start queue");
    }

    private async Task SubscriptionsAsync()
    {
        await DoAsync("open", "subscriptions");
        await DoAsync("click", "tab:Channels");
        await DoAsync("set", "Toggle List/Grid view", "off");
        await LookAsync();
        await DoAsync("click", "+ Add");
        await LookAsync();
        await DoAsync("type", "textbox:URL", "https://www.youtube.com/playlist?list=tourplay");
        await DoAsync("click", "button:Add Subscription");
        await DoAsync("click", "tab:Playlists");
        await DoAsync("wait", "row:Fake tourplay", "--timeout", "30");
        await LookAsync();
        await DoAsync("click", "Toggle List/Grid view");
        await LookAsync();
        await DoAsync("click", "row:Fake tourplay >> Remove Fake tourplay from library");
        await LookAsync();
        await DoAsync("click", "button:Cancel");
        await DoAsync("click", "row:Fake tourplay >> Unsubscribe");
        await DoAsync("click", "tab:Channels");
        await LookAsync();
        await DoAsync("click", "Toggle List/Grid view");
        await DoAsync("click", "row:Seeded channel >> View channel details");
        await LookAsync();
        await DoAsync("click", "button:Close");
        await DoAsync("click", "row:Seeded channel >> Edit channel URLs");
        await LookAsync();
        await DoAsync("click", "button:Cancel");

        // Moving videos downloaded into the app's folder into their channel's folder: asked, then done
        await app.SeedMisplacedVideoAsync("Tour misplaced");
        await DoAsync("vm", "run", "Subscriptions.Refresh");
        await DoAsync("wait", "row:Tour misplaced", "--timeout", "30");
        await DoAsync("click", "row:Tour misplaced >> Move videos of Tour misplaced into its folder");
        await DoAsync("wait", "button:Move");
        await LookAsync();
        await DoAsync("click", "button:Cancel");
        await DoAsync("click", "row:Tour misplaced >> Move videos of Tour misplaced into its folder");
        await DoAsync("click", "button:Move");
        await DoAsync("wait", "button:Close", "--timeout", "30");
        await LookAsync();
        await DoAsync("click", "button:Close");
        await app.ForgetChannelAsync("Tour misplaced");
    }

    private async Task DialogsAsync()
    {
        await DoAsync("home");
        await DoAsync("open", "add-download");
        await LookAsync();
        await DoAsync("click", "button:Cancel");

        foreach (var screen in new[] { "about", "welcome", "error", "scanner" })
        {
            await DoAsync("open", screen);
            await LookAsync();

            if (screen == "welcome")
            {
                await DoAsync("vm", "set", "Welcome.CanMigrateFromTartube", "true");
                await LookAsync();
            }
            else if (screen == "error")
            {
                await DoAsync("click", "expander:Technical Details");
                await LookAsync();
            }

            await DoAsync("close");
        }

        await DoAsync("open", "scanner");
        await DoAsync("vm", "set", "FileScanner.IsScanning", "true");
        await LookAsync();
        await DoAsync("vm", "set", "FileScanner.IsScanning", "false");
        await DoAsync("vm", "set", "FileScanner.ScanComplete", "true");
        await DoAsync("vm", "set", "FileScanner.ScanSuccessful", "true");
        await LookAsync();
        await DoAsync("close");

        await ImportAsync();

        await DoAsync("vm", "set", "MainWindow.IsClipboardNotificationVisible", "true");
        await DoAsync("vm", "set", "ClipboardNotification.IsVisible", "true");
        await DoAsync("vm", "set", "ClipboardNotification.ShowSubscribeButton", "true");
        await LookAsync();
        await DoAsync("vm", "set", "ClipboardNotification.IsVisible", "false");
        await DoAsync("vm", "set", "MainWindow.IsClipboardNotificationVisible", "false");
    }

    private async Task ImportAsync()
    {
        await DoAsync("open", "import");
        await DoAsync("vm", "set", "ImportWizard.ErrorMessage", "Example");
        await LookAsync();
        await DoAsync("vm", "set", "ImportWizard.ErrorMessage", "");
        await DoAsync("pick", await Workflows.WriteTartubeExportAsync(app, "tour"));
        await DoAsync("click", "button:Browse...");
        await LookAsync();
        await DoAsync("click", "button:Next →");
        await DoAsync("wait", "button:Start Import", "--enabled");
        await LookAsync();

        // These pass too quickly to be seen
        await DoAsync("vm", "set", "ImportWizard.CurrentStep", "3");
        await LookAsync();
        await DoAsync("vm", "set", "ImportWizard.CurrentStep", "4");
        await DoAsync("vm", "set", "ImportWizard.ErrorMessage", "Example");
        await LookAsync();
        await DoAsync("close");
    }

    private async Task ImportVpnForCoverageAsync()
    {
        var tools = Path.Combine(app.Root, "Local", "Make-It-Offline", "vpn", "tools");
        Directory.CreateDirectory(tools);
        File.Copy(Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "fake-yt-dlp.exe" : "fake-yt-dlp"),
            Path.Combine(tools, OperatingSystem.IsWindows() ? "wireproxy.exe" : "wireproxy"), overwrite: true);
        var source = Path.Combine(app.Root, "tour-proton");
        Directory.CreateDirectory(source);
        await File.WriteAllTextAsync(Path.Combine(source, "Proton-Test.conf"), """
            [Interface]
            PrivateKey = tour-private-test-key
            Address = 10.2.0.2/32

            [Peer]
            PublicKey = tour-public-test-key
            Endpoint = 192.0.2.1:51820
            AllowedIPs = 0.0.0.0/0
            """);
        await DoAsync("pick", source);
        await DoAsync("click", "button:Import folder");
        await DoAsync("wait", "button:Remove Proton-Test VPN server");
        await LookAsync();
        await DoAsync("click", "button:Remove Proton-Test VPN server");
    }

    private async Task SettingsAsync()
    {
        await DoAsync("open", "settings");
        await LookAsync();
        await ImportVpnForCoverageAsync();
        await DoAsync("click", "expander:Advanced: manual external gateways");
        await LookAsync();
        await DoAsync("vm", "set", "MainWindow.IsAppUpdateAvailable", "true");
        await DoAsync("vm", "set", "MainWindow.IsAppUpdateReadyToRestart", "true");
        await LookAsync();
        await DoAsync("vm", "set", "MainWindow.IsAppUpdateAvailable", "false");
        await DoAsync("vm", "set", "MainWindow.IsAppUpdateReadyToRestart", "false");
        await DoAsync("click", "button:Close");
        await DoAsync("open", "settings-window");
        await DoAsync("set", "Enable bandwidth limiting", "on");
        await DoAsync("set", "Enable Splunk logging", "on");
        await LookAsync();
        await DoAsync("set", "Enable Splunk logging", "off");
        await DoAsync("set", "Enable bandwidth limiting", "off");
        await DoAsync("close");
    }

    private async Task HiddenScreensAsync()
    {
        foreach (var screen in new[]
                 {
                     "player", "bandwidth-settings", "subtitle-settings", "clipboard-settings", "translation-settings", "update-settings"
                 })
        {
            await DoAsync("open", screen);
            await LookAsync();

            if (screen == "player")
            {
                await DoAsync("vm", "set", "VideoPlayer.HasError", "true");
                await LookAsync();
            }
            else if (screen == "update-settings")
            {
                await DoAsync("vm", "set", "UpdateSettings.YtDlpUpdateAvailable", "true");
                await DoAsync("vm", "set", "UpdateSettings.AppUpdateAvailable", "true");
                await DoAsync("vm", "set", "UpdateSettings.AppUpdateReadyToRestart", "true");
                await DoAsync("vm", "set", "UpdateSettings.AppReleasePageUrl", "https://github.com/Hamza-Labs-Core/Make-It-Offline/releases");
                await LookAsync();
            }

            await DoAsync("close");
        }

        await DoAsync("open", "search");
        await DoAsync("type", "textbox:Search videos...", "A seeded");
        await DoAsync("sleep", "1");
        await LookAsync();
        await DoAsync("click", "button:Filters");
        await DoAsync("vm", "run", "Search.SaveSearch", "Tour");
        await LookAsync();
        await DoAsync("click", "button:Delete");
        await DoAsync("close");

        await DoAsync("open", "tags");
        await DoAsync("type", "textbox:Add tag...", "tour");
        await DoAsync("press", "Enter", "textbox:Add tag...");
        await DoAsync("wait", "Remove tag");
        await LookAsync();
        await DoAsync("click", "Remove tag");
        await LookAsync();
        await DoAsync("close");
    }
}
