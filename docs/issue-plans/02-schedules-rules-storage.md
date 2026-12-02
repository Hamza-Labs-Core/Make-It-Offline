# Issue plan 02: Schedules, download rules, stop conditions and storage tools

Source: `docs/feature-parity-report.md` gaps SC2, SC3, SC4, SC5, D31, L19, L20 and C19 (recommendations 2, 9 and 13).
Based on `release/v0.3.16-beta` at `73b60a2`, plus the v0.3.16 work that is not committed yet (`AppLog`, `LogActions`, the `MisplacedVideoMover` side-file changes; see "Fits with existing work").
Older story files that this plan replaces:
- `.github/implementation-issues/phase3-milestone3.1-scheduled-downloads.md`
- `.github/implementation-issues/phase3-milestone3.1-rule-based-downloads.md`

Both are wish lists written before the code existed (2–4 weeks each, no GitHub issue). This plan splits them into one-PR stories that wire in the code that is already there.

Sizes: **S** up to 2 days, **M** up to a week, **L** longer.

---

## What is already built (and what is wrong with it)

| Area | Code | State |
|---|---|---|
| Schedules | `Models/Data/ScheduledDownload.cs`, `Data/Repositories/ScheduledDownloadRepository.cs`, migration `20260116000000_AddScheduledDownloadsTable` | Table, repository and model exist. One target only: `Url` **or** `ChannelId`. Types: Once, Daily, Weekly, Monthly, Custom (cron). |
| Scheduler | `Services/SchedulerService.cs` (registered `App.axaml.cs:243`, started `InitializationService.cs:532`, stopped `App.axaml.cs:293`) | Runs every 60 s. **Bug 1:** for a channel schedule it queues `channel.Url` as one download (`SchedulerService.cs:212-226`), so yt-dlp downloads the whole channel: no library skip, no channel check operation, no `Channel.ExtraUrls`, no VPN route. **Bug 2:** a recurring schedule that was missed while the app was closed moves forward one period per run (`CalculateNextRunTime` adds one day/week), so a daily schedule missed for 5 days runs 5 times, once a minute. **Bug 3:** `DownloadProfileId` is saved but never used. `ParseCronExpression` handles only a few cron forms. |
| Schedules view model | `ViewModels/ScheduledDownloadViewModel.cs` | Add, edit, delete, toggle, run now, statistics. No view, not registered in DI, loads four queries in its constructor, and only logs validation errors. |
| Rules | `Models/Data/DownloadRule.cs`, `Services/DownloadRuleService.cs` (registered `App.axaml.cs:242`), `DownloadRuleRepository`, migration `20251222000001_AddDownloadRule` | Conditions: title contains / regex, uploader, duration, upload date, subtitles, resolution, view count; All/Any; priority; match statistics. **Nothing calls it.** Its only action is "queue this video" (`ExecuteRuleActionsAsync`), which ignores the channel's VPN route, the profile, `DestinationFolderId` and tags. |
| Stop conditions | none | Channel checks read up to 200 entries per address (`SubscriptionService.MaxVideosToCheck`) and look each one up in the library. No "stop after N known videos", no "stop the batch after N videos / N MB / N minutes". |
| Storage statistics | `Services/StorageService.cs` (registered `App.axaml.cs:223`), `Models/StorageStatistics.cs` | Free space, library size, largest/oldest videos, duplicates by hash, size by folder. Measures only the drive of the app's download folder, not the channel folders (Tartube library, other drives). Loads every video into memory. **Nothing calls it.** |
| Cleanup | `StorageService.CleanupOrphanedFilesAsync`, `CleanupMissingVideosAsync` | **Dangerous:** `CleanupMissingVideosAsync` deletes the library rows of every video whose file is not found, so a disconnected network drive would wipe those channels from the library. Orphan scan looks only at the top of the app's download folder. Not wired in by this plan. |
| Disk-space error | `DownloadException.InsufficientDiskSpace`, `ErrorMessageProvider` entry | Defined, never raised. |
| Archive | `Video.IsArchived`, `ArchivedAt`, `ArchivePath` (migration `20251222000002`), `Services/ArchiveService.cs` (not registered) | `ArchiveService` **moves** files into an archive folder, and unarchive moves them back to the app's download folder (flat), which undoes channel folders. Tartube's "archive" only means "never auto-delete this video". `MisplacedVideoMover` already skips archived videos. |
| Auto-delete | none | Nothing exists apart from the archive flag. |

Tests that already exist and must keep passing: `tests/MakeItOffline.Tests/Services/SchedulerServiceTests.cs`, `DownloadRuleServiceTests.cs`, `StorageServiceTests.cs`, `ArchiveServiceTests.cs`, `BackgroundPollingServiceTests.cs`, `SubscriptionServiceTests.cs`.

### How Tartube does it (what users coming from Tartube expect)

- **Scheduled downloads** (Preferences > Scheduling): each schedule has a mode (check only, download, custom download), a start mode (disabled, at startup, every N minutes/hours/days, on chosen weekdays at a time), and a list of channels, playlists and folders, or "all". Missed schedules run once, not once per missed period.
- **Stop conditions** (Preferences > Operations): stop checking a channel after N videos that are already in the database; stop a download operation after N videos, after N MB/GB, or after N minutes/hours.
- **Filters** are per-channel download options passed to yt-dlp (`--match-title`, `--reject-title`, `--min/max-views`, `--dateafter`, `--max-filesize`). Here they are rules that run after a check.
- **Archive** stops a video being auto-deleted. **Auto-delete** removes videos older than N days, optionally only watched ones. Tartube keeps the video in its database so it is not downloaded again.
- **Disk space**: Tartube warns when free space falls below N GB and stops downloads below N GB.

---

## Epic

### [Epic] Run checks and downloads on a schedule, filter them with rules, and manage disk space

**Problem.** Tartube users can set checks to run overnight, stop a long operation early, skip videos they don't want, and let old downloads delete themselves while protecting the ones they keep. Make-It-Offline has a scheduler, a rule engine and storage tools in its code, but none of them can be reached. The scheduler can also start a download of a whole channel without checking the library first.

**Outcome.**
- Schedules are listed, created and edited in **Subscriptions > Schedules**. Each run is a normal check operation per channel, with its own Download All button, or it downloads automatically.
- Rules in **Subscriptions > Rules** skip or auto-download videos that a check finds.
- Checks stop early after N known videos, and each batch of downloads can stop after N videos, N MB or N minutes.
- Settings > Storage shows free space for every drive the library uses. Downloads pause before a drive fills up. Videos can be archived (protected), and old downloads can be auto-deleted.

**Stories** (one PR each, in order):

| # | Story | Size | Depends on |
|---|---|---|---|
| 1 | ✅ **Done** — Run a channel or playlist check from code, not only from the Subscriptions screen | S | — |
| 2 | ✅ **Done** — Scheduled channel checks check the channel instead of downloading it all | S | 1 |
| 3 | ✅ **Done** — Schedules tab: list, add, edit, delete, run now | M | 2 |
| 4 | ✅ **Done** — Schedules target several channels and playlists, run at startup or every N hours, and choose check-only or download | M | 3 |
| 5 | ✅ **Done** — Stop a channel check after N videos already in the library | S | — |
| 6 | ✅ **Done** — Stop a batch of downloads after N videos, N MB or N minutes | M | 1 |
| 7 | ✅ **Done** — Per-schedule stop limits | S | 4, 6 |
| 8 | ✅ **Done** — Rules skip or auto-download videos found by a check | M | 1 |
| 9 | ✅ **Done** — Rules tab: list, add, edit, test rules | M | 8 |
| 10 | ✅ **Done** — Disk space: show free space and pause downloads before a drive fills up | M | — |
| 11 | ✅ **Done** — Archive videos to protect them | S | — |
| 12 | ✅ **Done** — Auto-delete old downloads | M | 11, 10 |

Stories 5, 10 and 11 can start straight away, in parallel with 1.

**Out of scope** (separate issues): orphan-file and missing-file cleanup (`StorageService.Cleanup*`, unsafe on drives that come and go); time-of-day bandwidth limits (D13, `BandwidthSettingsPanel` is unused); `--download-archive` files (D32); importing Tartube's archive flag (I1, belongs to the import plan, but story 11 makes it possible).

**Definition of done for every story** (from `CLAUDE.md`): tests written first; `dotnet build` with no warnings; `dotnet test` green, including `CoverageTests`; structured logging at entry/exit and for every yt-dlp call, file deletion or file move; no TODO comments; docs updated (`docs/user-guide.md`, `CHANGELOG.md`, the release note); checked in the running app with **scratch data only** (the CLI test data root, `AppPaths.DataRootVariable`). Never use the real library, `%LOCALAPPDATA%\Make-It-Offline`, or the O:\ / Y:\ drives.

---

## Fits with existing work

Recent releases that these stories build on, and what each story must reuse or must not break:

| Recent work | Where | Stories that touch it | Rule for this epic |
|---|---|---|---|
| Channel and playlist download folders | `Channel.DownloadFolder`, `Playlist.DownloadFolder`, `LibraryFolderRepair`, `TartubeLocator`, `VideoRepository.GetChannelFolderAsync`, `DownloadService.OrganizeOutputPath` (`DownloadService.cs:602-625`) | 2, 4, 6, 8, 10, 11, 12 | Scheduled and rule downloads are queued **by video URL**, so `DownloadService` picks the channel folder as it does for Download All. No story sets an output path itself. `RuleAction.DestinationFolderId` is a library folder (`Folder`), not a disk folder, and must never change where the file goes. Disk-space checks measure the drive of the **channel folder** the download goes to, not the app's download folder. |
| Moving misplaced videos with their side files | `Data/MisplacedVideoMover.cs`: `CompanionFiles`, `RecordCompanions`, `DriveUnavailable`, `IsInside` | 11, 12 | Archiving does not move files (that would undo the mover's work). Auto-delete uses `MisplacedVideoMover.CompanionFiles` to find thumbnails, info files, subtitles and `.part` files, and treats a drive that is not available like the mover does: skip, never "missing". Archived videos stay excluded from the mover. |
| Several URLs per channel | `Channel.ExtraUrls`, `Channel.AllUrls`, `SubscriptionService.MaxEntries` | 2, 4, 5 | Schedules and stop conditions go through `SubscriptionService.Check*StreamingAsync`, which already checks every address. Nothing reads `Channel.Url` alone. The known-videos limit in story 5 counts per address. |
| Each channel check is its own operation with a Download All button | `SubscriptionsViewModel.CheckChannelForVideosAsync` (`:722-820`), `OperationsHistoryService`, `OperationHistoryEntry.FoundVideos`/`VpnRoute`, `QueueViewModel.DownloadFoundVideosAsync` (`:1073`) | 1, 2, 4, 6, 8 | Story 1 moves this code into a service without changing what the user sees. Schedules and rules reuse it: one operation per channel or playlist, found videos on the operation, the channel's VPN route kept. The batch limit in story 6 belongs to that operation. |
| Update yt-dlp button | Settings > Updates (v0.3.10) | 2, 4 | A scheduled run must not start while yt-dlp is being updated. Skip that run, log it, and try again in the next cycle. |
| Downloads list shows each video's channel and playlist | `DownloadItem.Source`, `DownloadService.FillSourceAsync`, `VideoRepository.GetSourceAsync` | 2, 6, 8 | Videos queued by schedules and rules get their `Source` like any other. Story 6 adds a batch id to `DownloadItem` next to `Source`; it does not replace `Source`. |
| Open folder buttons in Subscriptions | `SubscriptionsView.axaml` (`73b60a2`) | 3, 9 | The new Schedules and Rules tabs sit beside Channels and Playlists. They do not move or rename the existing buttons, which CLI tests click by name. |
| Shared log actions | `Views/Controls/LogActions.axaml` (Copy / Copy log / Open log folder), `Services/AppLog.cs` (uncommitted v0.3.16 work) | 3, 9, 10, 12 | Every new result or error panel (schedule last result, rule test result, disk-space pause, auto-delete result) uses `LogActions`. These stories wait until that work is merged. |
| CLI test harness and `CoverageTests` | `tests/MakeItOffline.Cli.Tests`: `AppFixture` (seeded channel, `FakeYtDlp`), `Tour.cs`, `CoverageTests.cs` | 3, 4, 7, 9, 10, 11, 12 | Each new control is reached by `Tour` or a CLI test, so `EveryControlOfEveryScreen_ShouldBeFound` keeps passing. Commands with no control show in `vm show` (`EveryCommandWithoutAControl_ShouldBeRunnableByName`). Nothing is added to `Unreachable` or `Unfinished`. Seed schedules, rules and archived videos in `AppFixture.SeedAsync`. |

---

## Stories

### 1. Run a channel or playlist check from code, not only from the Subscriptions screen — S ✅ Done

**Done in `feat/schedules`.** `Services/ChannelCheckRunner.cs` (+ `IChannelCheckRunner`, `CheckTrigger`, `ChannelCheckRun`); the Subscriptions screen's channel and playlist checks call it. Changes to the operation are made on the UI thread through `Services/UiThread.cs`, so it runs from any thread. Tests: `ChannelCheckRunnerTests`.

**Problem.** Only the Subscriptions screen can run a channel check as an operation, with streamed output, found videos and a Download All button. Schedules and rules need the same thing, and copying it would drift from the screen's behaviour.

**Acceptance criteria**
- A new `IChannelCheckRunner` (`Services/ChannelCheckRunner.cs`) has `CheckChannelAsync(int channelId, CheckTrigger trigger)` and `CheckPlaylistAsync(int playlistId, CheckTrigger trigger)`. Each creates one `OperationHistoryEntry` (type Check), streams output to a terminal and the operation, stores found videos and the channel's VPN route, and records the result. It returns the operation and the `ChannelCheckResult`.
- `CheckTrigger` (User, Schedule, Startup) appears in the operation title, for example "Check Seeded channel (scheduled)".
- `SubscriptionsViewModel.CheckChannelForVideosAsync` and its playlist version call the runner. Their messages, log events (`LogEvents.ChannelChecked`, `NewVideosFound`) and Download All behaviour do not change.
- The runner does not need the UI thread.

**Files.** New `Services/IChannelCheckRunner.cs` and `Services/ChannelCheckRunner.cs`; `ViewModels/SubscriptionsViewModel.cs` (`:722-920`); DI in `App.axaml.cs`.
**Reuse.** `ISubscriptionService.Check*StreamingAsync`, `OperationsHistoryService`, `TerminalService`, `OperationHistoryEntry.AddFoundVideos`.

**Tests first**
- Unit (`tests/MakeItOffline.Tests/Services/ChannelCheckRunnerTests.cs`): found videos and VPN route are stored on the operation; a failed check marks the operation Failed with the error; the trigger appears in the title; the right subscription method is called once.
- CLI: the existing `SubscriptionTests` channel-check and Download All tests pass unchanged. That is the regression guard.

**Dependencies.** None. **Risks.** A pure refactor of code that changed in v0.3.11 to v0.3.15. Keep the diff mechanical and change no wording.

---

### 2. Scheduled channel checks check the channel instead of downloading it all — S ✅ Done

**Done in `feat/schedules`.** Decisions:
- The Download All queueing loop moved to `Services/FoundVideoQueuer.cs`, used by `QueueViewModel.DownloadFoundVideosAsync` and the scheduler.
- `DownloadProfileId`: the queue cannot take a profile, so the form does not offer one and saving a schedule clears it. The column stays (no schema change).
- `LastResult` is added by `SchemaRepair` (no EF migration; the model snapshot is out of date).
- "yt-dlp is being updated" is `Services/YtDlpUpdateGate.cs`, set by `UpdateService.UpdateYtDlpAsync` for every caller.
- `CalculateNextRunTime` was removed; `NextOccurrenceAfter(type, anchor, now, zone)` counts in local time and stores UTC. A monthly schedule on the 31st runs on the last day of shorter months; after that month it keeps that shorter day, because the original day is not stored. Cron expressions are read in local time too.
- "Run now" runs a switched-off schedule too and keeps its next time.
Tests: `SchedulerServiceTests` (missed 5 days runs once, Weekly, Monthly, 31st, leap year, both DST changes, a skipped local time, deleted channel, yt-dlp update).

**Problem.** A schedule for a channel currently queues the channel's address as one download. yt-dlp then downloads the whole channel, ignoring the library, the channel's other addresses and its VPN route. A schedule missed while the app was closed also runs once for every missed day, a minute apart.

**Acceptance criteria**
- A channel schedule runs `IChannelCheckRunner.CheckChannelAsync(channelId, Schedule)`, then queues the found videos one by one on the channel's route, as Download All does. The operation says "Queued N of M videos".
- A URL schedule still queues the URL (unchanged).
- A missed recurring schedule runs **once** at startup and sets `NextRunTime` to the next future occurrence. New static `SchedulerService.NextOccurrenceAfter(type, anchor, now)` replaces the loop-prone `CalculateNextRunTime` call.
- If a schedule's channel was deleted, the schedule is disabled with `LastResult = "Channel no longer exists"` instead of failing every minute.
- A schedule does not start while a yt-dlp update is running. It is retried in the next cycle and the skip is logged.
- `DownloadProfileId` is passed through when queueing, or, if the queue cannot take a profile, removed from the form in story 3. Decide in the PR; do not leave a field that does nothing.
- Logged: schedule start and end, number queued, next run time.

**Files.** `Services/SchedulerService.cs`, `Models/Data/ScheduledDownload.cs` (add `LastResult` string, with a migration that follows the `ALTER TABLE` pattern in `MakeItOfflineDbContext.cs:~91` and an EF migration).
**Reuse.** Story 1's runner, `IDownloadQueueManager.AddToQueueAsync(url, priority, vpnRoute)`, `QueueViewModel.DownloadFoundVideosAsync` (lift the queueing loop into the runner or a small `FoundVideoQueuer` so both use it).

**Tests first**
- Unit (`SchedulerServiceTests.cs`, extend): a channel schedule calls the runner and never queues `channel.Url`; a daily schedule last due 5 days ago runs once and its next run is in the future; Weekly, Monthly and 31st-of-month cases; a deleted channel disables the schedule; no run while an update is in progress; existing tests stay green.
- CLI: none yet, because there is no screen (story 3 adds them).

**Dependencies.** 1. **Risks.** Timezone: `NextRunTime` is UTC but users think in local time. "Daily at 02:00" must stay at 02:00 local across a DST change, so compute in local time and store UTC. Add a DST test.

---

### 3. Schedules tab: list, add, edit, delete, run now — M ✅ Done

**Done in `feat/schedules`.** `Views/SchedulesTab.axaml`, `ScheduledDownloadViewModel` (lazy `EnsureLoadedAsync`, `ValidationMessage`, local date and time fields). Channel rows have no context menu, so **Schedule…** is a row button, "Schedule checks of <channel>", next to "Edit channel URLs" (list view). Tests: `ScheduledDownloadViewModelTests`, CLI `ScheduleTests`, `Tour.SchedulesAsync`; the old view-model-only CLI test in `HiddenScreenTests` moved to `ScheduleTests`.

**Problem.** Users cannot see, create or change schedules, so the scheduler that runs every minute is useless.

**Acceptance criteria**
- **Subscriptions** gets a third tab, **Schedules**, after Channels and Playlists.
- The list shows name, target (channel name or URL), when it runs (`GetScheduleDescription`, in local time), next run, last run, last result, and an enabled switch.
- **+ Add schedule** opens an inline form (the same pattern as other inline panels; no new window). Fields: name, target (channel picker or URL), repeat (Once, Daily, Weekly, Monthly), date and time. Cron ("Custom") is under an **Advanced** expander, following the progressive-disclosure rule.
- Invalid input shows a message under the field: no target, a time in the past for "Once", or a bad cron. Today these are only logged.
- Row actions: Edit, Run now, Delete (with confirmation), and the enabled switch.
- Channel rows get a **Schedule…** item in their context menu that opens the form with the channel filled in.
- `ScheduledDownloadViewModel` is registered in DI and loads when the tab is first opened, not in its constructor.
- The last result panel uses `LogActions`.

**Files.** New `Views/SchedulesTab.axaml` (or a `TabItem` in `Views/SubscriptionsView.axaml` with a `DataTemplate`); `ViewModels/ScheduledDownloadViewModel.cs` (lazy `LoadAsync`, `ValidationMessage`, local-time fields); `ViewModels/SubscriptionsViewModel.cs` (expose the child view model, "Schedule…" command); `App.axaml.cs`.
**Reuse.** `SchedulerService` CRUD, `IChannelRepository`, existing confirm-panel and tab styles.

**Tests first**
- Unit (`tests/MakeItOffline.Tests/ViewModels/ScheduledDownloadViewModelTests.cs`, new): nothing loads until `LoadAsync`; add with no target sets `ValidationMessage` and saves nothing; local time to UTC and back; Edit loads the fields; Delete needs confirmation; Run now calls the scheduler.
- CLI (`tests/MakeItOffline.Cli.Tests/ScheduleTests.cs`, new): seed one schedule for "Seeded channel" in `AppFixture`; open Subscriptions > Schedules, the row shows. Add a schedule through the form; it is listed and survives `vm` reload. A past time for "Once" shows the message. Run now creates a "Check Seeded channel (scheduled)" operation in Queue. Delete with confirmation.
- `Tour.SubscriptionsAsync`: click `tab:Schedules`, `tree`, open Add, expand Advanced, `tree`, cancel; open the channel row menu. `CoverageTests` must pass.

**Dependencies.** 2; `LogActions` merged. **Risks.** The Subscriptions view is already large (530 lines), so put the tab in its own view file. Do not change the names of existing Subscriptions controls that tests use.

---

### 4. Schedules target several channels and playlists, run at startup or every N hours, and choose check-only or download — M ✅ Done

**Problem.** Tartube users schedule "check all channels every 6 hours" or "download these five channels on weekdays at 2 AM". A schedule here has one channel or one URL, and can only run on a calendar date.

**Acceptance criteria**
- A schedule has a **target**: all subscribed channels and playlists, chosen channels and playlists (several), or one URL.
- A schedule has a **mode**: *Check only* (the found videos wait on each operation's Download All button) or *Check and download*.
- New repeat types: **At startup** and **Every N minutes/hours/days**. **Weekly** lets the user tick weekdays (Tartube's "on these days at this time").
- Each channel or playlist runs as its **own operation** (as in v0.3.11), one after another, never all at once.
- Existing schedules are migrated: a `ChannelId` becomes a one-item target list; `Url` stays.
- Export (`ExportService` `ScheduledDownloadExport`) includes targets, mode and the new types.

**Files.** `Models/Data/ScheduledDownload.cs` (`TargetKind`, `Mode`, `IntervalMinutes`, `Weekdays` flags), new `Models/Data/ScheduledDownloadTarget.cs` (ScheduleId, ChannelId?, PlaylistId?), `MakeItOfflineDbContext.cs` (+ table, schema upgrade + EF migration), `ScheduledDownloadRepository.cs` (include targets), `SchedulerService.cs`, `InitializationService.cs` (fire At-startup schedules after the library loads, in the background), story 3's view and view model, `Services/ExportService.cs`.
**Reuse.** Story 1's runner for channels **and playlists**; `GetAllChannelSubscriptionsAsync` / `GetAllPlaylistSubscriptionsAsync` for "all".

**Tests first**
- Unit: next occurrence for Interval and Weekly-with-weekdays (including "today, later"); At-startup schedules run once per launch; "All" expands to the subscriptions current at run time; check-only queues nothing; migration of an old single-channel row; export round-trip.
- CLI (`ScheduleTests`): create "All subscriptions, every 6 hours, check only"; Run now gives one operation per seeded channel and playlist, each with Download All and nothing queued. Pick two targets in the multi-select. `Tour` opens the target picker and the weekday picker.

**Dependencies.** 3. **Risks.** Schema change on users' real databases: test the upgrade on a copy of an **old test fixture** database, never the user's. "All" with hundreds of channels must run them one after another and not block the UI.

---

### 5. Stop a channel check after N videos already in the library — S ✅ Done

**Problem.** Checking a big channel reads 200 entries per address and looks up each one, even though new videos are at the top. Tartube stops after N videos it already has (yt-dlp's `--break-on-existing`), which makes checks much faster.

**Acceptance criteria**
- Settings > Subscription Check gets **Stop checking a channel after [ 20 ] videos already in the library in a row** (0 = check all). Default 0, so behaviour is unchanged until the user turns it on.
- In `CheckChannelForNewVideosStreamingAsync`, `...WithDetailsAsync`, `CheckChannelForNewVideosAsync` and the playlist versions, counting is **per address** (`Channel.AllUrls`): known-in-a-row resets at each address's entries and at every new video.
- The operation output ends with "Stopped after N known videos in a row (setting)", and `ChannelCheckResult` gets `StoppedEarly`.
- When yt-dlp returns entries in a non-newest-first order (a playlist), the limit is not applied, because playlists are not date-ordered. This is shown once in the output.

**Files.** `Services/SubscriptionService.cs` (the three entry loops `~:621`, `:754`, `~:880` plus playlists; extract one `EntryScan` helper so the rule is written once), `Models/ChannelCheckResult.cs`, `Models/AppSettings.cs`, `Views/SettingsView.axaml` (Subscription Check section `:276`), the settings view model.
**Reuse.** `IVideoRepository.IsDownloadedByVideoIdAsync`, `MaxEntries`.

**Tests first**
- Unit (`SubscriptionServiceTests.cs`): limit 3 with entries New, Known, Known, New, Known, Known, Known, New: two new found, stops at the 7th, `StoppedEarly`; limit 0 checks all; with two addresses, the counter resets per address; playlists ignore the limit.
- CLI (`SettingsTests`): set the value, restart (`AppFixture` relaunch), it is kept. Check "Seeded channel" with `FakeYtDlp` returning known videos first: the output contains "Stopped after". `Tour.SettingsAsync` reaches the new box.

**Dependencies.** None. **Risks.** `FetchChannelAsync` still downloads the flat list (`PlaylistEnd = 200`), so this saves the per-entry lookups and thumbnail downloads, not the yt-dlp call. Note it in the PR; a lazy-playlist fetch is a separate issue.

---

### 6. Stop a batch of downloads after N videos, N MB or N minutes — M ✅ Done

**Problem.** Pressing Download All on a channel with 300 new videos fills the disk or the data plan. Tartube can stop a download operation after N videos, N MB/GB or N minutes.

**Acceptance criteria**
- Settings > Download Behavior gets **Stop each batch after [ ] videos / [ ] MB / [ ] minutes** (0 = no limit; MB/GB unit picker).
- A **batch** is the set of videos queued together from one operation: Download All, a schedule run, or rule auto-downloads. `DownloadItem` gets `BatchId`, and the operation keeps a reference to it.
- When a limit is reached, downloads already running finish. Waiting items of that batch are removed from the queue, and the operation says "Stopped after 20 videos (limit); 280 not downloaded". The videos stay as *found* on the operation, so Download All can queue them again.
- Single URL downloads (the Download box) are not batches and are never limited.
- Size is counted from completed items' real file sizes, plus running items' downloaded bytes.

**Files.** `Models/DownloadItem.cs` (`BatchId`), `Services/DownloadQueueManager.cs` (+ `IDownloadQueueManager.AddBatchToQueueAsync(urls, route, BatchLimits)`, completion hook), new `Models/BatchLimits.cs` and `Services/BatchLimiter.cs` (pure logic), `ViewModels/QueueViewModel.cs` (`DownloadFoundVideosAsync` creates the batch), story 1's queueing helper, `Models/AppSettings.cs`, `Views/SettingsView.axaml`.
**Reuse.** `AddBatchToQueueAsync`, `RemoveBatchFromQueueAsync`, `OperationHistoryEntry.AddFoundVideos`.

**Tests first**
- Unit (`BatchLimiterTests.cs`): limit reached by count, by bytes (running bytes included), by time; 0 = off; items of other batches are untouched; running items are never cancelled. `DownloadQueueManagerTests`: on reaching the limit, the pending items of the batch are removed and the event fires once.
- CLI (`QueueTests`): set "stop after 2 videos"; Download All on a seeded check with 5 found (`FakeYtDlp`), then 2 complete, 3 are removed, the operation text says so, and Download All is available again with 3. `Tour` reaches the new settings.

**Dependencies.** 1. **Risks.** The queue manager is shared with VPN one-per-connection logic (v0.3.8) and pause/resume. Keep the limiter outside the manager and call it from one completion hook. Bytes for running items come from progress callbacks, which can be missing for some sites; count only what is known and say so in the docs.

---

### 7. Per-schedule stop limits — S ✅ Done

**Problem.** "Download new videos from these channels at night" should stop at a different size than a manual Download All (Tartube SC4).

**Acceptance criteria**
- The schedule form gets an **Advanced > Limits** group: videos, MB, minutes. Empty means the Settings default.
- Each operation a schedule run starts uses that schedule's limits for its batch.
- The schedule's last result shows "stopped at limit" when it did.

**Files.** `Models/Data/ScheduledDownload.cs` (three nullable ints + schema upgrade), `SchedulerService.cs`, the schedule view and view model.
**Reuse.** `BatchLimits` from story 6.

**Tests first**
- Unit: the schedule limit overrides the default; empty falls back; limits apply to each operation of a multi-target run.
- CLI (`ScheduleTests`): set "2 videos" on a check-and-download schedule; Run now queues and completes 2; the last result says "stopped at limit". `Tour` opens the Limits expander.

**Dependencies.** 4, 6. **Risks.** Small.

---

### 8. Rules skip or auto-download videos found by a check — M ✅ Done

**Problem.** Users want to skip Shorts or live replays, or always download videos with "tutorial" in the title, without picking them by hand after every check. The rule engine exists but nothing runs it, and its only action ("queue") ignores the channel's VPN route.

**Acceptance criteria**
- A rule has an **effect**: *Skip* (the video is not offered for download) or *Download* (queued automatically, even when the channel's auto-download is off). Stored in `ActionsJson`, so there is no schema change.
- A rule can be limited to chosen channels and playlists (new condition `ChannelIs`, stored in `ConditionsJson`). Without it, the rule applies to all.
- New condition **Uploaded in the last N days** (Tartube's `--dateafter` used as "only recent"), next to the existing absolute date range.
- After every check (manual, scheduled, background polling), the runner evaluates enabled rules on the found videos, highest priority first; the first matching rule wins. Skipped videos are removed from the operation's found list with "Skipped by rule 'No shorts': title", and Download matches are queued as one batch (story 6 limits apply) on the channel's VPN route.
- Conditions whose data a flat check does not have (often upload date, view count or resolution) count as **not matching**, and the output says "Rule 'X': upload date unknown, not applied". They never silently skip.
- `DownloadRuleService.ExecuteRuleActionsAsync` uses the route and the batch; `DestinationFolderId` and tags are removed from `RuleAction`, or applied only to library metadata, never to the file path.
- `BackgroundPollingService` / `AutoDownloadService` apply Skip rules before auto-queueing.

**Files.** `Models/Data/DownloadRule.cs` (`RuleEffect`, `ChannelIs`, `UploadedWithinDays`), `Services/DownloadRuleService.cs` (+ `ApplyToFoundVideosAsync(IReadOnlyList<Video>, Channel?/Playlist?) -> (skipped, toDownload)`), story 1's `ChannelCheckRunner`, `Services/AutoDownloadService.cs`.
**Reuse.** The existing `EvaluateRuleAsync` and condition evaluators; `IDownloadRuleRepository.UpdateMatchStatisticsAsync`.

**Tests first**
- Unit (`DownloadRuleServiceTests.cs`, extend): Skip removes; Download returns for queueing; priority order and first-match wins; `ChannelIs` scoping; missing data does not match and is reported; `UploadedWithinDays` at the edges; old `ActionsJson` without an effect reads as Download (back-compat). `ChannelCheckRunnerTests`: skipped videos are not in `FoundVideos`, Download matches are queued on the route.
- CLI: none (no screen until story 9); covered by unit tests plus story 9's CLI tests.

**Dependencies.** 1 (6 for batch limits, optional). **Risks.** Data available from flat checks varies by site. Test with `FakeYtDlp` output that lacks fields. Rule evaluation must stay fast (under 1 ms per video): cache compiled regexes per rule.

---

### 9. Rules tab: list, add, edit, test rules — M ✅ Done

**Problem.** Rules cannot be seen or made.

**Acceptance criteria**
- **Subscriptions > Rules** tab: list of rules with name, effect, scope, enabled switch, priority (move up/down), match count and last matched.
- Inline editor: name, effect (Skip / Download), match All/Any, a list of conditions (type picker plus a value editor per type: text, regex with live validation, duration min/max in minutes, date range, last-N-days, view range, channel picker). Regex and Resolution sit under **Advanced**.
- **Test** runs the rule against the last 200 videos in the library (or in a chosen channel) and lists the matches, without changing anything.
- Delete with confirmation. The test result panel uses `LogActions`.

**Files.** New `ViewModels/DownloadRulesViewModel.cs`, `Views/RulesTab.axaml`; `SubscriptionsViewModel` (child view model); `App.axaml.cs`.
**Reuse.** `IDownloadRuleService` CRUD + `EvaluateRuleAsync`, `GetStatisticsAsync`; `RuleCondition.IsValid` for field validation; `IVideoRepository` for test samples.

**Tests first**
- Unit (`DownloadRulesViewModelTests.cs`): lazy load; a condition editor per type produces valid JSON; an invalid regex blocks Save with a message; Test returns matches and writes nothing; priority move swaps and saves.
- CLI (`RuleTests.cs`, new): seed one rule in `AppFixture`; create "Skip titles containing 'Video 1'"; Test lists the seeded matches; a check of "Seeded channel" (`FakeYtDlp`) then shows "Skipped by rule" in the operation and fewer found videos. `Tour` opens the Rules tab, the editor, each condition type and Advanced.

**Dependencies.** 8; `LogActions`. **Risks.** The editor has many controls; each must be reached by `Tour` for `CoverageTests`. Plan the tour steps with the XAML.

---

### 10. Disk space: show free space and pause downloads before a drive fills up — M ✅ Done

**Problem.** When the drive fills up, downloads fail one after another with unclear errors, and nothing shows how much space is left. Channel folders can be on other drives than the app's download folder (Tartube library, external disks).

**Acceptance criteria**
- Settings gets a **Storage** section: for each drive used by the app's download folder and by channel and playlist folders, show free and total space. Library totals (video count and size, largest 10 videos, size per channel folder) appear when the user presses **Analyze**, never at startup.
- A drive that is not available is shown as "Not available", never as full or empty.
- Settings: **Pause downloads when free space is below [ 2 ] GB** (default 2, 0 = off).
- Before a download starts, `DownloadService` checks the drive of its **output folder** (after `OrganizeOutputPath`). If it is below the limit, the item fails with `DownloadException.InsufficientDiskSpace` (its existing friendly message, naming the drive), and the queue pauses with a toast. Resume all re-checks.
- The status bar shows free space of the download drive when it is under 2× the limit.

**Files.** `Services/StorageService.cs` (+ `GetDrivesAsync(IEnumerable<string> folders)`; statistics take the channel folders into account; stream videos instead of loading all), `Services/DownloadService.cs` (check before starting), `Services/DownloadQueueManager.cs` (pause on that error type), `Models/AppSettings.cs`, `Views/SettingsView.axaml` + view model, `ViewModels/StatusBarViewModel.cs`.
**Reuse.** `StorageStatistics` formatting, `DownloadException.InsufficientDiskSpace`, `ErrorMessageProvider`, `VideoRepository.GetChannelFolderAsync` / `Channel.DownloadFolder` to list folders, `MisplacedVideoMover.DriveUnavailable` behaviour, `LogActions` on the pause toast/panel.
**Not wired:** `CleanupOrphanedFilesAsync`, `CleanupMissingVideosAsync` (see Out of scope).

**Tests first**
- Unit (`StorageServiceTests.cs`, extend; drive info behind a small `IDriveInfoProvider` so tests use fake drives): drives are grouped by root; an unavailable drive is reported as such; below-limit detection uses the output folder's drive. `DownloadServiceTests`: below the limit throws `InsufficientDiskSpace` before yt-dlp runs. `DownloadQueueManagerTests`: that error pauses the queue once.
- CLI (`SettingsTests` + `QueueTests`): Settings > Storage lists the scratch data root's drive; Analyze fills totals for the seeded library. Set a limit above the real free space (a test-only env var making the fake drive provider report 1 GB free); queue a download and the queue pauses with the disk message. `Tour` reaches Analyze and the limit box.

**Dependencies.** None (`LogActions` for the panel). **Risks.** `DriveInfo` on network paths (UNC, mapped drives) can block. Use a timeout and treat a timeout as "not available". The statistics code reads every video; keep it on demand only.

---

### 11. Archive videos to protect them — S ✅ Done

**Problem.** Tartube users mark videos as *archived* so they are never auto-deleted. The flag exists here, but nothing sets it. The existing `ArchiveService` moves files into an archive folder, and moving them back would put them in the app's download folder and undo channel folders.

**Acceptance criteria**
- Library video menu and multi-select toolbar: **Archive (keep)** / **Unarchive**. This sets `IsArchived` and `ArchivedAt` only; files do not move.
- Archived videos show a small "Archived" badge, and the Library **Show** filter gets **Archived**.
- `ArchiveService` (file-moving) and its tests are removed, because they contradict channel folders and nothing uses them. If the reviewer wants to keep "move to an archive folder", file it as a separate issue that builds on `MisplacedVideoMover`, not on `ArchiveService`.
- `MisplacedVideoMover` keeps skipping archived videos (regression test).

**Files.** `Data/Repositories/IVideoRepository.cs` / `VideoRepository.cs` (`SetArchivedAsync(ids, bool)`, filter), `ViewModels/LibraryViewModel.cs`, `Views/LibraryView.axaml`; delete `Services/ArchiveService.cs`, `IArchiveService.cs` (move `BatchOperationProgress` if it lives there), `tests/.../ArchiveServiceTests.cs`.
**Reuse.** The existing Library selection mode and context menu; the `IsArchived` index.

**Tests first**
- Unit: `SetArchivedAsync` sets and clears both fields for many ids; the Archived filter; `MisplacedVideoMoverTests` gains an "archived video is not moved" case.
- CLI (`LibraryTests`): archive seeded video 1 from the row menu, the badge shows, the Archived filter lists it, unarchive. Bulk archive two in Select mode. `Tour.LibraryAsync` opens the new menu items.

**Dependencies.** None. **Risks.** Removing `ArchiveService` is a decision. State it in the PR so the reviewer can object. Coordinate with the import plan (I1) so the Tartube archive flag is mapped onto `IsArchived`.

---

### 12. Auto-delete old downloads — M ✅ Done

**Problem.** Users who follow many channels run out of space. Tartube can delete downloaded videos after N days, optionally only watched ones, while keeping archived ones and remembering them so they are not downloaded again.

**Acceptance criteria**
- Settings > Storage: **Delete downloaded videos older than [ 30 ] days** (off by default); **only if watched**; **keep favourites** (on by default). Archived videos are **never** deleted.
- **Preview** shows how many videos and how much space would be freed, with the list. **Delete now** asks for confirmation.
- When on, it runs once in the background 5 minutes after startup and then once a day, as a History operation ("Auto-delete: 12 videos, 8.4 GB") with `LogActions`.
- Deleting removes the video file and its side files (thumbnail, info file, subtitles, `.part`), found with `MisplacedVideoMover.CompanionFiles` and the recorded paths. The library row is **kept**, with `Status = Complete`, `FilePath = null` and a new `FileRemovedAt`, so `IsDownloadedByVideoIdAsync` still reports it and the next channel check does **not** find it again.
- Library shows such videos as "Removed (auto-delete)" with a **Download again** action.
- A video on a drive that is not available is skipped, and that is logged. Each deleted file is logged at Information level.

**Files.** New `Services/AutoDeleteService.cs` (+ interface; pure `SelectCandidates(videos, watchInfo, settings, now)`), `Models/AppSettings.cs`, `Models/Data/Video.cs` (`FileRemovedAt` + schema upgrade), `InitializationService.cs` (deferred start), the Settings Storage section from story 10, `LibraryViewModel` / `LibraryView.axaml` (state + Download again).
**Reuse.** `MisplacedVideoMover.CompanionFiles` / `DriveUnavailable`, `WatchHistories` for "watched", `IsFavorite`, `IsArchived`, `OperationsHistoryService`, `IVideoRepository.IsDownloadedByVideoIdAsync` (unchanged).

**Tests first**
- Unit (`AutoDeleteServiceTests.cs`, temp folders only): age cut-off at the edge; watched-only; favourites kept; archived always kept; files and side files removed while other videos' files in the same channel folder stay; row kept with `FileRemovedAt` and `Status = Complete`; an unavailable drive is skipped; **regression:** a channel check after auto-delete does not list the video as new (`SubscriptionServiceTests`).
- CLI (`SettingsTests` / `LibraryTests`): seeded downloads get old `DownloadedAt` in `AppFixture`; Preview counts them; Delete now with confirmation removes the scratch files and the Library shows "Removed"; Download again queues it. `Tour` reaches all new controls.

**Dependencies.** 11 (archive protection must exist first), 10 (Storage section). **Risks.** This is the only story that deletes user files. It is off by default, needs confirmation for Delete now, never touches archived videos, and is tested only against temp folders. Point out to the reviewer that a wrong cut-off deletes real videos. Consider also moving files to the recycle bin where the OS supports it (a separate issue if not done here).

---

## Suggested order and parallel tracks

1. Track A (schedules): 1 → 2 → 3 → 4 → 7
2. Track B (limits and rules): 5 (any time), 6 after 1, 8 after 1, 9 after 8
3. Track C (storage): 10 and 11 in parallel, then 12

The first release of the epic can ship stories 1, 2, 3, 5 and 11. The scheduler then becomes usable and safe, and nothing destructive ships before story 12 has had its own review.
