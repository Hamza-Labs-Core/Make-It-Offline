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
        await SchedulesAsync();
        await RulesAsync();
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
        await DoAsync("set", "Download profile", "720p");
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

        await AddManyAsync();
        await ImportSubscriptionsAsync();
    }

    /// <summary>Several URLs pasted into + Add: what happened to each, and the result's buttons.</summary>
    private async Task AddManyAsync()
    {
        await DoAsync("click", "+ Add");
        await DoAsync("type", "textbox:URL", "https://www.youtube.com/@tourmany\nhttps://www.youtube.com/@seeded");
        await DoAsync("click", "button:Add Subscription");
        await DoAsync("wait", "text:1 added, 1 already subscribed", "--timeout", "30");
        await DoAsync("click", "expander:What happened to each URL");
        await LookAsync();
        await DoAsync("click", "button:Close");
        await DoAsync("wait", "row:Fake tourmany", "--timeout", "30");
        await app.ForgetChannelsAtAsync("@tourmany");
    }

    /// <summary>Importing subscriptions from a Takeout file: the empty dialog, the preview, then the result.</summary>
    private async Task ImportSubscriptionsAsync()
    {
        const string id = "UCtourimport000000000003";
        await DoAsync("click", "button:Import…");
        await LookAsync();
        await DoAsync("pick", await Workflows.WriteTakeoutCsvAsync(app, "tour", ("Tour import", id)));
        await DoAsync("click", "button:Choose file…");
        await DoAsync("wait", "button:Select all", "--timeout", "30");
        await LookAsync();
        await DoAsync("click", "button:Select none");
        await DoAsync("click", "button:Select all");
        await DoAsync("click", "button:Import");
        await DoAsync("wait", "text:1 added", "--timeout", "30");
        await DoAsync("click", "expander:What happened to each subscription");
        await LookAsync();
        await DoAsync("click", "button:Close");
        await DoAsync("wait", $"row:Fake {id}", "--timeout", "30");
        await app.ForgetChannelsAtAsync(id);
    }

    private async Task SchedulesAsync()
    {
        // The list, the form with its Advanced part, the question before deleting, and the result of a run
        await DoAsync("open", "subscriptions");
        await DoAsync("click", "tab:Schedules");
        await DoAsync("wait", $"row:{AppFixture.SeededSchedule}");
        await LookAsync();
        await DoAsync("click", "+ Add schedule");
        await DoAsync("set", "expander:Advanced", "on");
        await DoAsync("set", "expander:Limits", "on");
        await LookAsync();
        await DoAsync("click", "button:Clear targets");
        await DoAsync("set", "combobox:Repeat", "Weekly");
        await LookAsync();
        await DoAsync("set", "combobox:Repeat", "Every…");
        await DoAsync("set", "What it checks", "A URL to download");
        await LookAsync();
        await DoAsync("set", "combobox:Repeat", "At startup");
        await DoAsync("set", "What it checks", "All channels and playlists");
        await LookAsync();
        await DoAsync("click", "button:Cancel schedule");
        await DoAsync("click", $"row:{AppFixture.SeededSchedule} >> Edit schedule");
        await LookAsync();
        await DoAsync("click", "button:Cancel schedule");
        await DoAsync("click", $"row:{AppFixture.SeededSchedule} >> Delete schedule");
        await LookAsync();
        await DoAsync("click", "button:Keep schedule");
        await DoAsync("vm", "set", "ScheduledDownload.RunResult", "Tour: nothing ran");
        await LookAsync();
        await DoAsync("click", "button:Close result");
        await DoAsync("click", "button:Refresh schedules");
        await DoAsync("click", "tab:Channels");
    }

    /// <summary>The Rules tab: the list, the editor with every condition type and Advanced, a test, and the row actions.</summary>
    private async Task RulesAsync()
    {
        await DoAsync("open", "subscriptions");
        await DoAsync("click", "tab:Rules");
        await DoAsync("wait", $"row:{AppFixture.SeededRule}");
        await LookAsync();
        await DoAsync("click", "+ Add rule");
        await DoAsync("type", "Rule name", "Tour rule");
        await LookAsync();
        foreach (var type in new[] { "Duration", "Upload date between", "Uploaded in the last N days", "Views", "Has subtitles" })
        {
            await DoAsync("set", "combobox:Condition", type);
            await LookAsync();
        }

        await DoAsync("set", "expander:Advanced", "on");
        await DoAsync("check", "Offer regular expression and resolution conditions");
        await DoAsync("set", "combobox:Condition", "Title matches a regular expression");
        await DoAsync("type", "Condition text", "([");
        await LookAsync();
        await DoAsync("type", "Condition text", "seeded");
        await DoAsync("click", "+ Add condition");
        await DoAsync("click", "Remove condition[2]");
        await DoAsync("set", "Test against", "The whole library");
        await DoAsync("click", "button:Test this rule");
        await DoAsync("wait", "button:Copy test result");
        await LookAsync();
        await DoAsync("click", "button:Close test result");
        await DoAsync("click", "button:Cancel rule");

        var row = $"row:{AppFixture.SeededRule}";
        await DoAsync("click", $"{row} >> Test rule");
        await DoAsync("wait", "button:Close test result");
        await DoAsync("click", "button:Close test result");
        await DoAsync("click", $"{row} >> Move rule up (higher priority)");
        await DoAsync("click", $"{row} >> Move rule down (lower priority)");
        await DoAsync("click", $"{row} >> Rule on");
        await DoAsync("click", $"{row} >> Rule on");
        await DoAsync("click", $"{row} >> Edit rule");
        await LookAsync();
        await DoAsync("click", "button:Cancel rule");
        await DoAsync("click", $"{row} >> Delete rule");
        await LookAsync();
        await DoAsync("click", "button:Keep rule");
        await DoAsync("click", "button:Refresh rules");
        await DoAsync("click", "tab:Channels");
    }

    private async Task DialogsAsync()
    {
        await DoAsync("home");
        await DoAsync("open", "add-download");
        await LookAsync();
        await DoAsync("set", "Download profile", "720p");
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
        await ProfilesAsync();
        await BackupsAsync();
        await StorageAsync();
        await ImportVpnForCoverageAsync();
        await DoAsync("click", "expander:Advanced: manual external gateways");
        await DoAsync("click", "expander:Advanced: SponsorBlock server");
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

    /// <summary>
    /// The Download profiles section, and its editor for a new, cloned and own profile, with errors.
    /// </summary>
    private async Task ProfilesAsync()
    {
        const string profiles = "#ProfilesList";
        await DoAsync("click", "button:New profile");
        await LookAsync();
        await DoAsync("check", "Audio only");
        await DoAsync("vm", "set", "ProfileEditor.ErrorMessage", "Example");
        await LookAsync();
        await DoAsync("vm", "set", "ProfileEditor.ErrorMessage", "");
        await DoAsync("click", "button:Cancel");

        await DoAsync("click", $"{profiles} >> row:720p >> Clone");
        await DoAsync("type", "Profile name", "Tour profile");
        await DoAsync("click", "button:Save profile");
        await DoAsync("wait", $"{profiles} >> row:Tour profile");
        await DoAsync("click", $"{profiles} >> row:Tour profile >> Edit");
        await LookAsync();
        await DoAsync("click", "button:Cancel");

        await DoAsync("vm", "set", "DownloadProfiles.ErrorMessage", "Example");
        await DoAsync("vm", "set", "DownloadProfiles.StatusMessage", "Example");
        await LookAsync();
        await DoAsync("vm", "set", "DownloadProfiles.ErrorMessage", "");
        await DoAsync("click", $"{profiles} >> row:Tour profile >> Delete");
        await DoAsync("wait", $"{profiles} >> row:Tour profile", "--gone");
    }

    /// <summary>
    /// Settings > Storage: drives, Analyze, and auto-delete's Preview and Delete now up to its question, which is
    /// cancelled. Nothing is ever deleted here.
    /// </summary>
    private async Task StorageAsync()
    {
        await DoAsync("click", "button:Refresh drives");
        await DoAsync("click", "button:Analyze");
        await DoAsync("set", "Auto-delete after days", "1");
        await DoAsync("click", "button:Preview auto-delete");
        await DoAsync("click", "button:Delete now");
        await DoAsync("wait", "button:Confirm delete");
        await LookAsync();
        await DoAsync("click", "button:Cancel delete");
        await DoAsync("set", "Auto-delete after days", "30");
        await DoAsync("vm", "set", "StorageSettings.StatusText", "Example");
        await DoAsync("vm", "set", "StatusBar.LowDiskSpaceText", "1.0 GB free");
        await LookAsync();
        await DoAsync("vm", "set", "StatusBar.LowDiskSpaceText", "");
        await DoAsync("vm", "set", "StorageSettings.StatusText", "");
    }

    /// <summary>The Backups part of Settings and the restore dialog, which is closed without restoring.</summary>
    private async Task BackupsAsync()
    {
        await DoAsync("set", "Backup mode", "Every start");
        await LookAsync();
        await DoAsync("set", "Backup mode", "Keep one");
        await DoAsync("click", "button:Back up now");
        await DoAsync("wait", "button:Copy result");
        await LookAsync();

        await DoAsync("click", "button:Restore from backup…");
        await DoAsync("wait", "button:Choose a file…");
        await DoAsync("click", "#BackupList >> row:1");
        await DoAsync("wait", "button:Restore…", "--enabled");
        await LookAsync();
        await DoAsync("vm", "set", "RestoreBackup.IsConfirming", "true");
        await LookAsync();
        await DoAsync("vm", "set", "RestoreBackup.IsConfirming", "false");
        await DoAsync("click", "button:Close");
        await DoAsync("wait", "button:Choose a file…", "--gone");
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
