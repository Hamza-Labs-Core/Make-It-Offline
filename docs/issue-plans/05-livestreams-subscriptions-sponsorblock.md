# Issue plan 05: Livestreams, YouTube subscription import, SponsorBlock and metadata refresh

**Date:** 2026-12-01 · **Code read:** `release/v0.3.16-beta` at `73b60a2`, plus the work in progress on top of it (`AppLog`, `LogActions`, the `MisplacedVideoMover` side-file changes) · **Gaps:** D25, SC6, I5, C22, D26, D30 in `docs/feature-parity-report.md`

This file holds one epic and its stories, written so each block can be pasted into a GitHub issue. Each story is meant to be one PR. Sizes: **S** = up to 2 days, **M** = up to a week, **L** = longer.

Every story follows the project's Definition of Done (`CLAUDE.md`). Write the failing tests first. Log at entry and exit and around every yt-dlp call (`ILoggerService`, structured fields). Leave no TODO comments. Bump the version and add a `CHANGELOG.md` / `docs/releases/` entry the way v0.3.10–v0.3.16 did. Tests use scratch databases and folders from `AppFixture` and `FakeYtDlp`. They never touch a real library.

---

## Epic: Livestreams, subscription import, SponsorBlock and metadata refresh

**Problem.** Tartube users rely on three things Make-It-Offline lacks:
1. **Livestreams.** Tartube sees that a channel has an upcoming or live stream, alerts the user when it starts, can record it, and tidies up once it ends. Make-It-Offline treats a stream like any other video. A check lists it, then Download All or auto-download fails on it or saves a half-finished stream. The Tartube importer only writes "Livestream upcoming" into `ErrorMessage` (`Services/Import/TartubeDataMapper.cs:329`).
2. **Moving over from YouTube.** People arrive with hundreds of YouTube subscriptions. The **+ Add** dialog takes one URL at a time, and nothing reads Google Takeout's `subscriptions.csv` or an OPML export.
3. **SponsorBlock and fresh metadata.** yt-dlp can mark or cut sponsor segments, but the app never asks it to. The only way to update a video's title, views or thumbnail is a full **Re-Download** (`LibraryViewModel.ReDownloadVideoAsync`).

**Goal.** Close D25, SC6, I5, C22, D26 and D30 by building on the subscription, check, download-folder and queue work in v0.3.10–v0.3.16, without replacing any of it.

**Status:** SI-1, SI-2, SI-3, SI-4 and SB-1 are done on branch `feat/subscription-import` (builds on v0.3.16-beta, PR #74). LS-1 to LS-5 and SB-3 are done on branch `feat/livestreams-metadata`. SB-2 is open.

**Stories**

| ID | Story | Size | Depends on |
|---|---|---|---|
| LS-1 | Know which videos are upcoming, live or finished streams ✅ Done | M | — |
| LS-2 | Keep upcoming and live streams out of normal downloads ✅ Done | S | LS-1 |
| LS-3 | Watch known streams and alert when one starts or ends ✅ Done | M | LS-1 |
| LS-4 | Record a live stream (manually or automatically) ✅ Done | M | LS-2, LS-3 |
| LS-5 | Handle a stream once it has finished ✅ Done | S | LS-3 (LS-4 for the recorded case) |
| SI-1 | Read subscription lists: Takeout CSV, OPML, plain URL lists ✅ Done | S | — |
| SI-2 | Add many channels and playlists at once, merging into existing ones ✅ Done | M | SI-1 |
| SI-3 | Paste several URLs into **+ Add** ✅ Done | S | SI-2 |
| SI-4 | Import YouTube subscriptions from a Takeout or OPML file, with a preview ✅ Done | M | SI-2 |
| SB-1 | SponsorBlock: mark or remove segments on download ✅ Done | S | — |
| SB-2 | SponsorBlock choice per channel | S | SB-1 |
| SB-3 | Refresh the metadata and thumbnail of downloaded videos ✅ Done | M | — |

**Suggested order:** SI-1 → SI-2 → SI-3 → SB-1 → SB-3 → SI-4 → LS-1 → LS-2 → LS-3 → LS-4 → LS-5 → SB-2. Subscription import and SponsorBlock are small and stand alone. Livestreams is the largest track. Its first two stories already stop the failures users see today.

**Out of scope:** applying SponsorBlock to files already on disk (Tartube does not do this either), live chat capture, operating-system notifications (gap U9, a separate epic; LS-3 uses `INotificationService`, so OS notifications will pick it up later), and a full set of "system folders" (C13). LS-1 adds only the Livestreams filter.

---

## Fits with existing work

This is what each story reuses and must not break. Reviewers should check these items on every PR in this epic.

| Existing work | Where | Stories that rely on it | Must not break |
|---|---|---|---|
| **Channel and playlist download folders** | `Channel.DownloadFolder`, `Playlist.DownloadFolder`; `VideoRepository.GetChannelFolderAsync` gives a channel without a folder one at download time; `DownloadService.OrganizeOutputPath`; `LibraryFolderRepair` (startup); `TartubeLocator` (fallback library folder) | LS-4, LS-5 (recordings and finished-stream downloads go through the same `DownloadVideoAsync` path); SI-2 (imported channels get folders); SB-3 (refresh writes side files next to the existing video) | Imported channels are created with `DownloadFolder = null`, exactly like **+ Add**. They get their folder from `GetChannelFolderAsync` at first download, as v0.3.13/v0.3.14 do now. No story sets a folder itself or adds a second folder rule. The "drive not available" guard in `DownloadVideoAsync` must keep firing for recordings. |
| **MisplacedVideoMover** | `Data/MisplacedVideoMover.cs`: `FindAsync`, `MoveAsync`, `FindLeftoversAsync`, `RecordCompanions` | SB-3 reuses `RecordCompanions` to record the refreshed thumbnail, info file and subtitles. LS-4 recordings use the same base name as the video, so the mover can find and move their side files. | Side files keep the `Title.ext` / `Title.info.json` / `Title.jpg` / `Title.<lang>.vtt` layout the mover matches on. SB-3 moves `RecordCompanions` into a shared helper (`Data/CompanionFiles.cs`) without changing its behaviour. `MisplacedVideoMoverTests` must still pass unchanged. |
| **Several URLs per channel** | `Channel.ExtraUrls`, `Channel.AllUrls`, `Channel.ParseUrls`, `SubscriptionService.UpdateChannelUrlsAsync`, `FetchChannelAsync` (merges entries by ID) | SI-2 merges an imported channel into an existing one by adding its URL to `ExtraUrls` instead of creating a duplicate. LS-1 documents adding a channel's `/streams` tab as an extra URL. | Lookups for "already subscribed" must match the main URL, every `ExtraUrls` line and `Channel.ChannelId`. Today `IChannelRepository.GetByUrlAsync` matches only `Url`. SI-2 adds `FindExistingAsync` and leaves `GetByUrlAsync` as it is. |
| **Each channel check is its own operation, with Download All** | `SubscriptionsViewModel.RunChannelCheckAsync` → `OperationsHistoryService` operation + `TerminalService` terminal; `OperationHistoryEntry.AddFoundVideos`; `QueueViewModel.DownloadFoundVideosAsync` | LS-1 adds live status to check output lines. LS-2 makes Download All leave out upcoming and live streams. LS-3 watcher runs and SI-2 metadata fetches use the same operation + terminal pattern. SB-3 refreshes are operations too. | No new screen for operation output: everything shows in the Queue's operations list. One operation per channel check stays as it is. Download All keeps queuing everything else it found. |
| **Update yt-dlp button** | `MainWindowViewModel.UpdateYtDlpAsync`, Settings → Updates; `UpdateSettings.InstalledYtDlpVersion` | LS-4 (`--live-from-start`, `--wait-for-video`) and SB-1 (`--sponsorblock-*`) need a recent yt-dlp | When yt-dlp rejects a new option ("no such option"), the error tells the user to press **Update yt-dlp** in Settings (`ErrorMessageProvider`). No story updates yt-dlp on its own. |
| **Downloads list shows channel and playlist** | `DownloadItem.Source`, `DownloadService.FillSourceAsync`, `VideoRepository.GetSourceAsync`, `QueueView.axaml` | LS-4 recording rows and LS-5 finished-stream downloads are ordinary `DownloadItem`s. They must be created through the path that calls `FillSourceAsync`. | Recording rows show `Source` like any other row. The "● Recording" state is an extra line, not a replacement for `Source`. |
| **Open folder buttons in Subscriptions** | `OpenLibraryFolderCommand`, `OpenChannelFolderCommand`, `OpenPlaylistFolderCommand` | SI-2/SI-4 imported channels must work with **Open folder** before their first download (same behaviour as a channel added with **+ Add**) | Nothing changes in these commands. SI-4's tour checks them on an imported channel. |
| **Shared LogActions control and AppLog** | `Views/Controls/LogActions.axaml` (Copy / Copy log / Open log folder), `Services/AppLog.cs` (in progress on top of v0.3.16; must be merged first) | SI-3/SI-4 result panels, LS-4 recording failure details, SB-3 refresh result. All use `<controls:LogActions Text="…" CopyLabel="Copy result"/>`. | No story adds its own "copy log" or "open logs" button. |
| **CLI test harness, FakeYtDlp, CoverageTests** | `tests/MakeItOffline.Cli.Tests` (`AppFixture`, `Tour`, `Workflows`, `CoverageTests`), `tests/FakeYtDlp/Program.cs`, `FAKE_YTDLP_LOG` | Every story with UI | Every new button, checkbox, text box, combo box and menu item must be reached by `Tour.cs` or a CLI test, or `CoverageTests.EveryControlOfEveryScreen_ShouldBeFound` fails. Commands without a control must be runnable by `vm run`. New FakeYtDlp behaviours are keyed on the URL or video ID, like the current `fail` / `slow` / `resume` / `deleted0001` behaviours. Current IDs keep working. |

**Database changes** go through `SchemaRepair.AddMissingPartsAsync`, which adds missing columns from the EF model. They are not new EF migrations, which is how `ExtraUrls` and `DownloadFolder` were added. Every new column is nullable or has a default. Add a case to `tests/MakeItOffline.Tests/Data/SchemaRepairTests.cs` for each.

**New FakeYtDlp behaviours** (added by the stories that need them; listed here so they stay consistent):

| Trigger | Behaviour | Story |
|---|---|---|
| ID starts with `upcoming` (e.g. `upcoming001`) | `-J`: `live_status: "is_upcoming"`, `release_timestamp` = now + 1 h. Download without `--wait-for-video`: `ERROR: [youtube] upcoming001: This live event will begin in 60 minutes`, exit 1. With `--wait-for-video`: prints `[wait] Waiting for …` until the state file (below) says live, then records like `livenow`. | LS-1, LS-4 |
| ID starts with `livenow` | `-J`: `live_status: "is_live"`. Download: prints live-style progress (`[download] 1.50MiB at 1.00MiB/s (00:00:03)`, no percentage) until a stop file exists or the process is cancelled, then writes the file (as `.mp4`, or `.ts` with `--hls-use-mpegts`) and the `outfile:` / `--print-to-file` lines | LS-1, LS-4 |
| ID starts with `waslive` | `-J`: `live_status: "was_live"`, `duration` set | LS-1, LS-5 |
| `FAKE_YTDLP_LIVE_STATE_FILE` | Lines like `upcoming001=is_live`. This overrides the status from the ID, so tests can move a stream from upcoming to live to finished. | LS-3, LS-5 |
| Channel `/@livech` | Entries mix `upcoming001`, `livenow0001`, `waslive0001` and normal videos | LS-1, LS-2 |
| URLs `/channel/UC…` | Treated as a channel (today only `/@` and `list=` are), with the `UC…` ID as `channel_id` | SI-2, SI-4 |
| `--skip-download` with `--write-info-json` / `--write-thumbnail` / `--write-description` | Writes `Title.info.json` (with the current title, views and likes), `Title.jpg` and `Title.description` next to the `-o` template. No video file. | SB-3 |
| ID starts with `renamed` | `title` differs between calls (reads a counter file next to `FAKE_YTDLP_LOG`), so refresh tests can see a change | SB-3 |
| `--sponsorblock-mark` / `--sponsorblock-remove` | Prints `[SponsorBlock] Found 2 segments in the SponsorBlock database` and `[ModifyChapters] …` before `outfile:` | SB-1 |

---

## LS-1 · Know which videos are upcoming, live or finished streams ✅ Done

**Size:** M · **Depends on:** — · **Gap:** D25 (detect), C13 (Livestreams filter only)

**Problem.** When I check a channel that has a scheduled premiere or a live stream, the app lists it as an ordinary "new" video. I can't tell that it hasn't started, that it is live now, or when it starts.

**Acceptance criteria**
- A channel or playlist check stores each video's live status: `NotLive`, `Upcoming`, `Live`, `WasLive` (and `PostLive`, which counts as finished), plus the scheduled start time for upcoming streams.
- The check's terminal output marks these lines, e.g. `UPCOMING (starts 18:00): abc… - Title` and `LIVE: …`.
- Library rows and the video info dialog show a badge: **Upcoming · starts Tue 18:00**, **● Live** or **Was live**.
- The Library status filter has a **Livestreams** entry that lists upcoming and live videos.
- A Tartube import maps `TartubeLiveStatus` to the new field and no longer writes "Livestream upcoming" into `ErrorMessage`.
- An existing database gains the new columns at startup, and existing videos read as `NotLive`.
- The user guide says how to check a channel's `/streams` tab: add it as an extra URL with **Edit channel URLs**.

**Files to change / code to reuse**
- `Models/Data/Video.cs`: add `LiveStatus` (new enum `VideoLiveStatus` in `Models/Data`) and `LiveStartsAt` (`DateTime?`, UTC). `Data/MakeItOfflineDbContext.cs`: map them. `SchemaRepair` adds the columns.
- `Services/SubscriptionService.cs`: in `GetOrAddChannelVideoAsync` and the playlist equivalent, read `VideoData.LiveStatus` / `ReleaseTimestamp` (YoutubeDLSharp 1.1.2; check the property names in the spike below). Update the status of videos already known. Extend the log lines in `CheckChannelForNewVideosStreamingAsync` / `CheckPlaylistForNewVideosStreamingAsync`.
- `Services/Import/TartubeDataMapper.cs:329`: map to `LiveStatus`.
- `Views/LibraryView.axaml` + `ViewModels/LibraryViewModel.cs`: badge and filter entry. `Data/Repositories/VideoRepository.cs`: filter query.
- `Views/VideoInfoDialog.axaml`: one line for the status.
- `docs/user-guide.md`: the `/streams` tip.

**Tests (write first)**
- Unit, `tests/MakeItOffline.Tests/Services/SubscriptionServiceTests.cs`: entries with each `live_status` are stored with the right `LiveStatus` / `LiveStartsAt`; a known video that changes from upcoming to was-live is updated.
- Unit, `tests/MakeItOffline.Tests/Services/Import/TartubeDataMapperTests.cs`: each `TartubeLiveStatus` maps correctly, and `ErrorMessage` stays null.
- Unit, `SchemaRepairTests`: the columns are added to an old database.
- Unit, `VideoRepositoryTests`: the Livestreams filter returns only upcoming and live videos.
- CLI, `tests/MakeItOffline.Cli.Tests/LivestreamTests.cs` (new): subscribe to `/@livech`, check it, `wait` for the badges in the Library, choose the **Livestreams** filter and see two rows. Add the filter entry to `Tour.LibraryAsync`.
- FakeYtDlp: the `upcoming*` / `livenow*` / `waslive*` IDs and the `/@livech` channel.

**Risks**
- **Spike first (half a day):** check how real yt-dlp reports upcoming entries in a full (non-flat) channel fetch. It may emit `ERROR: … This live event will begin in …` for an entry and leave it out, or stop the whole run. `CreateFetchOptions` does not set `--ignore-errors`. If upcoming entries are dropped, add `--ignore-errors` and read the scheduled time from the error text. Record the result in the PR.
- The YoutubeDLSharp 1.1.2 `VideoData` may not expose `live_status`. If not, read it from the raw JSON (`--print` or `-J` parsed with System.Text.Json) only for these fields.

**Spike result (implemented):** YoutubeDLSharp 1.1.2's `VideoData` has `LiveStatus` (`IsUpcoming`, `IsLive`, `WasLive`, `PostLive`, `NotLive`), `IsLive`, `WasLive` and `ReleaseTimestamp`, so no raw JSON is read. An upcoming entry has no formats, and yt-dlp reports that as an error for the entry ("This live event will begin in …") and leaves it out of the list. Channel and playlist checks therefore pass `--ignore-no-formats-error`, which keeps such entries with their `live_status` and `release_timestamp`. The livestream watcher passes it too, and still reads the start time from a "will begin in N minutes/hours/days" or "Premieres in …" error when one comes back.

---

## LS-2 · Keep upcoming and live streams out of normal downloads ✅ Done

**Size:** S · **Depends on:** LS-1 · **Gap:** D25

**Problem.** When a check finds a premiere that hasn't started, auto-download and **Download All** queue it. It fails with "This live event will begin in…" and lands in my failed list. A stream that is live right now gets saved half-finished as if it were complete.

**Acceptance criteria**
- `AutoDownloadService.QueueVideosForAutoDownloadAsync` skips `Upcoming` and `Live` videos and logs why. They are handled by LS-3/LS-4.
- **Download All** on a check operation queues everything else and leaves streams out. The operation text says so, e.g. "Queued 3 videos; 2 livestreams are waiting (see Library → Livestreams)".
- Queuing an upcoming or live video by hand (Library **Add to queue**, Add Download with its URL) asks for confirmation: **Record now** (live; available after LS-4) or **Queue anyway**. Until LS-4 lands, only **Queue anyway** and **Cancel** are shown.
- `WasLive` videos download as normal videos.

**Files to change / code to reuse**
- `Services/AutoDownloadService.cs`; `ViewModels/QueueViewModel.cs` `DownloadFoundVideosAsync`; `Models/OperationHistoryEntry.cs` (the description text); `ViewModels/LibraryViewModel.cs` `AddToQueueAsync`; the confirmation uses the overlay-panel pattern already in `SubscriptionsView.axaml` (`IsRemoveConfirmOpen`).

**Tests (write first)**
- Unit, `AutoDownloadServiceTests` (create it if missing; otherwise `BackgroundPollingServiceTests`): upcoming and live videos are not queued, and was-live videos are.
- Unit, `QueueViewModel` tests in `tests/MakeItOffline.Tests/ViewModels`: Download All leaves out streams and sets the description.
- CLI, `LivestreamTests`: check `/@livech`, Download All, and the queue holds only the non-stream videos and `waslive0001`. `FAKE_YTDLP_LOG` has no download of `upcoming001`. The confirmation dialog is reached by a test, so its buttons are covered.

**Risks:** A video's status may be stale (it went live since the last check). LS-3 keeps it current. Until LS-3 ships, the guard relies on the last check.

---

## LS-3 · Watch known streams and alert when one starts or ends ✅ Done

**Size:** M · **Depends on:** LS-1 · **Gaps:** D25 (notify), SC6

**Problem.** Once I know a stream is coming, I don't want to check the channel every few minutes myself. Tartube watches upcoming streams and tells me when one goes live and when it ends.

**Acceptance criteria**
- New **Settings → Livestreams** section:
  - **Watch upcoming and live streams** (on by default).
  - **Check every N minutes** (1–60, default 5).
  - **Notify me when a stream starts** and **Notify me when a stream ends** (both on by default).
  - **Stop watching a stream that hasn't started N hours after its scheduled time** (default 24).
- A `LivestreamMonitorService` runs alongside `BackgroundPollingService`. On each tick it fetches only videos whose status is `Upcoming` or `Live`, one `-J` per video, through the channel's VPN route like a channel check. It does not re-check whole channels.
- Upcoming → Live: a notification "‹Channel› is live: ‹Title›" with **Open in browser**. LS-4 adds **Record**.
- Live → WasLive / PostLive: a notification "‹Title› has ended". LS-5 decides what happens next.
- A stream past the give-up time is set back to `NotLive` with a log entry, and watching stops.
- Each tick that finds a change adds one operation to the Queue's operations list with its output ("Livestream check: 2 watched, 1 went live"). A tick with no change only writes to the log, so the list stays tidy.
- Changing the interval or turning the feature off takes effect without a restart.

**Files to change / code to reuse**
- New `Services/LivestreamMonitorService.cs` (+ `ILivestreamMonitorService`). Copy the loop and cancellation from `BackgroundPollingService.cs`. Reuse `SubscriptionService.FetchThroughRouteAsync` for routes. Make it `internal` and expose it through a new `ISubscriptionService.FetchVideoAsync(url, vpnRoute)` instead of duplicating the code. Use `INotificationService.Show(AppNotification)` with an action, like `ShowUpdate`.
- `Models/AppSettings.cs`: new `LivestreamSettings` (`Models/LivestreamSettings.cs`) property, persisted by `SettingsService`.
- `Data/Repositories/IVideoRepository.cs` / `VideoRepository.cs`: `GetWatchedLivestreamsAsync()`.
- `App.axaml.cs` (DI) and `Services/InitializationService.cs` (start it).
- `Views/SettingsView.axaml` + its view model: the section, placed after **Subscription Check**.
- `OperationsHistoryService` / `OperationType`: add a `LivestreamCheck` type, or reuse `Check`.

**Tests (write first)**
- Unit, `tests/MakeItOffline.Tests/Services/LivestreamMonitorServiceTests.cs`: transitions, with a fake `IYtDlpRunner` and a fake clock:
  - upcoming → live notifies once, and not again on the next tick;
  - live → was-live notifies;
  - give-up after N hours;
  - notifications turned off → state is still updated but nothing is shown;
  - routes: a pinned VPN route is passed through;
  - a yt-dlp failure keeps the old status and logs a warning.
- Unit, `SettingsServiceTests`: `LivestreamSettings` round-trip and defaults for old settings files.
- CLI, `LivestreamTests`: set the interval to 1 minute, and trigger ticks with `vm run` (add a command such as `Livestreams.CheckNow` without a control, which `CoverageTests.EveryCommandWithoutAControl` then requires to run). Use `FAKE_YTDLP_LIVE_STATE_FILE` to flip `upcoming001` to live and expect the toast (`wait` for its text). Flip it to `was_live` and expect "has ended". Add the Settings section to `Tour.SettingsAsync`.

**Risks**
- Rate limits: many watched streams × 5 min. Limit each tick to the 50 streams with the nearest start, run them one after another, and leave the rest for the next tick.
- Two checks writing one row: a channel check and the monitor can update the same video. Use the repository's single-row update with last-write-wins on `LiveStatus` only, and keep the logic in one method that both callers use.

---

## LS-4 · Record a live stream (manually or automatically) ✅ Done

**Size:** M · **Depends on:** LS-2, LS-3 · **Gap:** D25 (record, wait)

**Problem.** When a channel I follow goes live, I want the stream saved in that channel's folder: from the beginning if possible, and without the app treating a stream with no end as a stuck download.

**Acceptance criteria**
- **Record** is available from:
  - the go-live notification;
  - the Library context menu on a `Live` or `Upcoming` video (**Record when it starts** for upcoming);
  - the LS-2 confirmation dialog.
- New settings in **Settings → Livestreams**:
  - **Record automatically when a stream starts**, either for all channels or only for channels with auto-download on (the default);
  - **Record from the beginning** (`--live-from-start`, on by default).
- Recording an upcoming stream queues it now with `--wait-for-video 60-300`, and the row reads "Waiting for stream (starts 18:00)".
- A recording row shows **● Recording 00:42:10 · 1.2 GB** instead of a percentage, plus its `Source` line. Its speed counts in the total speed like any download.
- **Stop recording** ends it and keeps what was recorded as a playable file: `--hls-use-mpegts`, then the finished file is recorded in the library. **Cancel** still discards.
- The recording is saved where the channel's downloads go (`Channel.DownloadFolder` or the folder `GetChannelFolderAsync` gives it), with the usual side files. The "drive not available" guard applies.
- Recordings do not count against **Max simultaneous downloads**, so one long stream can't block the queue. They are limited separately (setting **Max simultaneous recordings**, default 2).
- If yt-dlp rejects `--live-from-start` or `--wait-for-video`, the error tells the user to press **Update yt-dlp** in Settings.

**Files to change / code to reuse**
- `Models/DownloadItem.cs`: `IsLiveRecording`, `RecordedDuration`, `IsWaitingForStream`, with the existing `Source` unchanged.
- `Services/DownloadService.cs`: in `BuildOptionsFromProfile(profile, url)`, add the live options when the item is a recording. Parse live progress lines next to the current progress parser (`Services/YtDlpOutput.cs` / `DownloadOutput.cs`). Graceful stop: send Ctrl+C / SIGINT through `ChildProcesses` so yt-dlp finishes the file, then fall back to kill + keep the `.ts`. Reuse `AddFinalPathOutput` / `ReadFinalPath` for the final path, and `OrganizeOutputPath` unchanged.
- `Services/DownloadQueueManager.cs`: a separate concurrency slot for recordings.
- `Services/LivestreamMonitorService.cs`: auto-record on go-live, and the notification action.
- `Views/QueueView.axaml` / `QueueViewModel.cs`: recording state and **Stop recording**. Failure details use `LogActions`.
- `Views/LibraryView.axaml`: context-menu item. `ViewModels/LibraryViewModel.cs`: `RecordLivestreamCommand`.
- `Services/ErrorMessageProvider.cs`: the "update yt-dlp" hint for unknown options.

**Tests (write first)**
- Unit, `DownloadServiceTests`:
  - a recording adds `--live-from-start` (or not, by setting), `--hls-use-mpegts`, and `--wait-for-video` for upcoming;
  - a normal download adds none of these;
  - `OrganizeOutputPath` is used unchanged (existing `DownloadOutputPathTests` must still pass).
- Unit, `YtDlpOutput` / progress-parser tests: live progress lines give duration and size, not a percentage.
- Unit, `DownloadQueueManagerTests`: recordings use their own limit and don't block normal downloads.
- Unit, `LivestreamMonitorServiceTests`: auto-record honours "only auto-download channels".
- CLI, `LivestreamTests`:
  - **Record** on `livenow0001` → the row shows ● Recording → **Stop recording** → the file exists in the channel's folder (`Channel.DownloadFolder` in the scratch database) and the video is Complete;
  - record an upcoming stream, then flip the state file → it records;
  - `FAKE_YTDLP_LOG` shows the options.
- FakeYtDlp: live recording, stop file, and the `--wait-for-video` behaviours.

**Risks**
- **Graceful stop on Windows:** yt-dlp finishes the file on Ctrl+C, but sending a console Ctrl+C to a child process on Windows is awkward (`GenerateConsoleCtrlEvent` needs a shared console). Plan B: `--hls-use-mpegts` makes the partial `.ts` playable, so a plain kill still leaves a usable file. Test both paths.
- `--live-from-start` only works on some sites (YouTube, Twitch VODs) and can use a lot of disk. Document it in the user guide.
- VPN failover in the middle of a recording would restart it. For recordings, turn off route cycling after the first progress line, and log it.

---

## LS-5 · Handle a stream once it has finished ✅ Done

**Size:** S · **Depends on:** LS-3 (LS-4 for recorded streams) · **Gap:** D25 (after the stream)

**Problem.** When a stream ends, Tartube can download the finished version (which may have a better quality and a proper duration) and stops treating it as a stream. In Make-It-Offline the video would stay "live" or fail.

**Acceptance criteria**
- New setting in **Settings → Livestreams**, **When a stream ends**:
  - **Do nothing** (default for channels without auto-download);
  - **Download the finished video** (default for channels with auto-download);
  - **Download it only if the recording was interrupted**.
- When the monitor sees Live → WasLive / PostLive:
  - a complete recording → the video is `Complete`, its status `WasLive`, and nothing else happens;
  - otherwise the chosen action runs, and a download is queued through the normal path (folder, `Source`, VPN route as for any channel video).
- If a recording file exists and the finished video is downloaded too, the recording is not overwritten. The finished download is saved as `Title.mp4`, the recording is renamed to `Title (live recording).ts`, and both are recorded in the library (the recording as a companion file of the video).
- A `PostLive` video (YouTube still processing) is retried on later ticks until it becomes `WasLive`, or for up to 12 hours.

**Files to change / code to reuse**
- `Services/LivestreamMonitorService.cs` (end transition); `Models/LivestreamSettings.cs`; `Services/AutoDownloadService.cs` (queue through the same method it uses for checks); `Views/SettingsView.axaml` (one combo box).

**Tests (write first)**
- Unit, `LivestreamMonitorServiceTests`: each option × recorded / interrupted / never recorded; PostLive is retried; the recording is renamed and not overwritten.
- CLI, `LivestreamTests`: with **Download the finished video**, flip `livenow0001` to `was_live` → a normal download of it appears in the queue with its `Source` line and finishes into the channel's folder. Add the combo box to `Tour.SettingsAsync`.

**Risks:** Renaming the recording must be safe for `MisplacedVideoMover.FindLeftoversAsync`, which matches by base name. `(live recording)` keeps the title as the prefix, but add a mover test that this file is treated as a side file, not as a separate video.

---

## SI-1 · Read subscription lists: Takeout CSV, OPML, plain URL lists ✅ Done

**Size:** S · **Depends on:** — · **Gap:** I5

**Problem.** I exported my YouTube subscriptions with Google Takeout (or from another app as OPML), and I want Make-It-Offline to understand that file.

**Acceptance criteria**
- `SubscriptionListParser.Parse(string content, string? fileName)` returns a list of `SubscriptionCandidate(Kind, Url, ChannelId?, Title?)`, plus the lines it could not read (with line numbers). Kind is Channel or Playlist.
- It handles:
  - **Takeout CSV** (`subscriptions.csv`): a header row in any language, so detect columns by content (`UC…` ID, `youtube.com/channel/` URL, title); a UTF-8 BOM; quoted titles with commas; `http://` URLs, which are normalised to `https://www.youtube.com/channel/UC…`;
  - **OPML**: `<outline xmlUrl="https://www.youtube.com/feeds/videos.xml?channel_id=UC…" title="…">`, nested outlines, and playlist feeds `?playlist_id=`;
  - **Plain text**: one URL per line, `#` comments, blank lines. Channel vs playlist uses the same rule as `AddSubscriptionAsync` (`/playlist?list=` or `watch?v=…&list=`), moved into a shared helper.
- Duplicates within one file are merged (by channel ID, else by URL, ignoring case).
- Pure code: no database, no network, no UI.

**Files to change / code to reuse**
- New `Services/Import/SubscriptionListParser.cs` and `Models/Import/SubscriptionCandidate.cs`.
- New `Services/SubscriptionUrls.cs` (`IsPlaylistUrl`, `NormalizeChannelUrl`), used by the parser and by `SubscriptionsViewModel.AddSubscriptionAsync`. That method's behaviour is unchanged.
- Reuse `Channel.ParseUrls` for the plain-text split.

**Tests (write first)**
- Unit, `tests/MakeItOffline.Tests/Services/Import/SubscriptionListParserTests.cs`, using small sample files in `tests/MakeItOffline.Tests/Fixtures/Subscriptions/`: an English CSV, a German-header CSV, a BOM CSV, a quoted comma, OPML with channel and playlist feeds, mixed plain text, garbage lines reported with their line numbers, an empty file, and duplicates.
- Unit, `SubscriptionUrlsTests`: playlist detection matches the old inline rule for every URL shape the current CLI tests use.

**Risks:** Takeout's format has changed before (it was OPML, now CSV), which is why columns are detected by content rather than header names. Never commit a real user's export as a fixture. Write synthetic ones.

---

## SI-2 · Add many channels and playlists at once, merging into existing ones ✅ Done

**Size:** M · **Depends on:** SI-1 · **Gaps:** C22, I5

**Problem.** Adding 300 channels one by one is not realistic. If a channel is already in my library (for example from my Tartube import, under its `@handle` instead of its `/channel/UC…` URL), it must not show up twice.

**Acceptance criteria**
- `ISubscriptionService.AddManyAsync(candidates, autoDownload, vpnRoute, IProgress<…>, CancellationToken)` returns an `AddManyResult` with Added, Merged, Resubscribed, AlreadySubscribed and Failed counts, and one line per candidate saying what happened.
- Matching an existing channel, in order:
  1. same `Channel.ChannelId`;
  2. the URL equals the main URL or any `ExtraUrls` line (ignoring case, `http`/`https` and a trailing `/`);
  3. otherwise new.
  Playlists match by URL / playlist ID.
- **Merge:** the candidate's URL differs from the existing channel's URLs → it is appended to `ExtraUrls`, using the same normalisation and validation as `UpdateChannelUrlsAsync`. No duplicate row.
- **Resubscribe:** an existing unsubscribed channel is subscribed again, keeping its folder, `ExtraUrls`, VPN route and videos.
- **New:** created with the title from the file as `Name` (not "Loading..."), `ChannelId` set, `DownloadFolder = null`. It gets its folder at first download through `GetChannelFolderAsync`, exactly like **+ Add**.
- Metadata (thumbnail, description, real name) for new channels is fetched by a throttled queue (at most 2 at a time, through each channel's route). It runs as one operation in the Queue's operations list, with a terminal ("Fetching details for 287 channels…"). Today `SubscribeToChannelAsync` starts one unbounded `Task.Run` per channel.
- Cancellable: cancelling keeps what was already added.
- One database transaction per batch of 50, so a crash leaves no half-written channel.

**Files to change / code to reuse**
- `Services/ISubscriptionService.cs`, `Services/SubscriptionService.cs`: `AddManyAsync`. Reuse `FetchChannelMetadataAsync` / `FetchPlaylistMetadataAsync`, `VpnRoutes.Selection`, and the `DetailsLoaded` event.
- `Data/Repositories/IChannelRepository.cs` / `ChannelRepository.cs`: `FindExistingAsync(string? channelId, string url)`, which checks `ChannelId`, `Url` and `ExtraUrls`. Keep `GetByUrlAsync` as it is, since other code depends on it.
- New `Services/MetadataFetchQueue.cs`: a small bounded worker that reports to `OperationsHistoryService` / `TerminalService`, like `RunChannelCheckAsync`.

**Tests (write first)**
- Unit, `SubscriptionServiceTests`:
  - a new channel gets its title, `ChannelId` and a null `DownloadFolder`;
  - a match by `ChannelId` with a different URL → `ExtraUrls` gains the URL, and the row count is unchanged;
  - a match on an `ExtraUrls` line → nothing changes;
  - an unsubscribed channel is resubscribed with its folder, route and `ExtraUrls` kept;
  - an existing playlist is skipped;
  - an invalid URL is reported, not thrown;
  - cancelling halfway keeps the added rows;
  - the metadata queue never runs more than 2 at once (fake runner with a gate).
- Unit, `ChannelRepositoryTests`: `FindExistingAsync` for each match rule.
- Unit, `VideoRepositoryTests` (regression): `GetChannelFolderAsync` for a channel created by `AddManyAsync` returns the same folder as for one created by `SubscribeToChannelAsync`.

**Risks:** Merging by `ChannelId` only works when the existing channel has one. Channels from Tartube may lack it until their metadata is fetched. Match by URL as a fallback, and report "possible duplicate: same name" without merging. Never merge on name alone.

---

## SI-3 · Paste several URLs into + Add ✅ Done

**Size:** S · **Depends on:** SI-2 · **Gap:** C22

**Problem.** I have a list of channel URLs (from a forum post or a spreadsheet) and want to paste them all into the **+ Add** dialog at once.

**Acceptance criteria**
- The URL box in the **+ Add** dialog accepts several lines. Its watermark says "One channel or playlist URL per line".
- One URL behaves exactly as today (same code path, same tab switch).
- Several URLs go through `AddManyAsync`, using the dialog's **Auto-download** and **VPN route** choices. The dialog then shows the result ("12 added, 2 merged into existing channels, 1 already subscribed, 1 not a valid URL"), with per-line details in an expander and `LogActions` (**Copy result** / **Copy log** / **Open log folder**).
- The Subscriptions list refreshes, and imported channels have working **Open folder** buttons.

**Files to change / code to reuse**
- `Views/SubscriptionsView.axaml` (the dialog at line ~549: `AcceptsReturn`, a result panel, `<controls:LogActions/>`); `ViewModels/SubscriptionsViewModel.cs` `AddSubscriptionAsync` (split on lines with `Channel.ParseUrls`, and keep the single-URL branch).

**Tests (write first)**
- Unit, `tests/MakeItOffline.Tests/ViewModels/SubscriptionsViewModelTests.cs`: one URL calls `SubscribeToChannelAsync` (unchanged); three URLs call `AddManyAsync` once; the result text.
- CLI, `SubscriptionTests`: type three lines (two new `/@` channels and one already subscribed), click **Add Subscription**, `wait` for the result text, then **Close**. The rows exist, and the scratch database has no duplicate. Click **Open folder** on a new row (it is shown and enabled). The tour types two lines, so the result panel's controls are covered.

**Risks:** None beyond SI-2. Keep the single-URL path unchanged so existing `SubscriptionTests` keep passing.

---

## SI-4 · Import YouTube subscriptions from a Takeout or OPML file, with a preview ✅ Done

**Size:** M · **Depends on:** SI-2 · **Gap:** I5

**Problem.** I want to pick my Takeout `subscriptions.csv`, see which channels are new and which I already have, untick the ones I don't want, and import the rest in one go.

**Acceptance criteria**
- The Subscriptions toolbar gets an **Import…** button next to **+ Add**. It opens a dialog with **Choose file…** (CSV, OPML/XML, TXT) using `FilePickers`.
- The preview lists every candidate with a checkbox and a state: **New**, **Will merge into ‹existing name›**, **Already subscribed** (unticked, greyed) or **Not readable (line 12)**. It has select all / none, a count, **Auto-download new videos**, and **VPN route**.
- **Import** runs `AddManyAsync` with the ticked rows as one operation in the Queue's operations list, then shows the result with `LogActions`.
- Optional, after a successful import: **Check imported channels now** runs `RunChannelCheckAsync` for each new channel, each as its own operation with its own **Download All**. It is not ticked by default, since checking 300 channels is heavy, and it reuses the existing **Check All** throttling.
- The Tartube import wizard is untouched.
- The user guide has a short "Moving from YouTube" section explaining how to get `subscriptions.csv` from Google Takeout.

**Files to change / code to reuse**
- New `Views/SubscriptionImportDialog` as an overlay panel inside `SubscriptionsView.axaml` (same pattern as the other dialogs there), or a separate UserControl in `Views/`; new `ViewModels/SubscriptionImportViewModel.cs`. Register it in DI (`App.axaml.cs`) and the automation `ScreenCatalog` if it is a separate view.
- Reuse `SubscriptionListParser` (SI-1), `AddManyAsync` + `FindExistingAsync` for the preview states (SI-2), `FilePickers`, `LogActions`, and `RunChannelCheckAsync` / `CheckAllNowCommand`.
- `docs/user-guide.md`.

**Tests (write first)**
- Unit, `tests/MakeItOffline.Tests/ViewModels/SubscriptionImportViewModelTests.cs`: preview states from a seeded in-memory database; unticking excludes a row; **Already subscribed** rows can't be ticked; the result text; "check now" runs only for added channels.
- CLI, `tests/MakeItOffline.Cli.Tests/SubscriptionImportTests.cs` (new):
  - `Workflows.WriteTakeoutCsvAsync` writes a synthetic CSV to the fixture's scratch folder: two `/channel/UC…` channels, one matching an existing channel's `ChannelId`, one garbage line;
  - open **Import…** and choose the file (through the automation file-picker override that `ImportAsync` already uses for Tartube);
  - expect the four preview states and import;
  - the database has one new channel and one channel with a new `ExtraUrls` line;
  - **Check imported channels now** creates one operation per new channel in the Queue;
  - add the dialog to `Tour.SubscriptionsAsync`.

**Risks:** A large file (1,000+ rows) must keep the preview responsive. Use a virtualised `ItemsControl` / `ListBox` like the Library list, and look up matches in one database query rather than one per row.

---

## SB-1 · SponsorBlock: mark or remove segments on download ✅ Done

**Size:** S · **Depends on:** — · **Gap:** D26

**Problem.** I don't want to sit through sponsor reads in videos I archive. I want them either cut out or marked as chapters I can skip.

**Acceptance criteria**
- New **Settings → Download Behavior → SponsorBlock**:
  - mode: **Off** (default), **Mark segments as chapters** or **Remove segments**;
  - category checkboxes: Sponsor, Self-promotion, Interaction reminder, Intro, Outro, Preview, Off-topic music, Filler (default: Sponsor, Self-promotion, Interaction reminder);
  - an **Advanced** expander with the API URL (default empty, meaning yt-dlp's default).
- Downloads add `--sponsorblock-mark <cats>` or `--sponsorblock-remove <cats>` (plus `--sponsorblock-api` when set). Dub-track downloads (`BuildDubOptions`) don't get them.
- Both modes need FFmpeg. If `FFmpegPath` can't be found, the download goes ahead without SponsorBlock. It logs a warning and shows "SponsorBlock skipped: FFmpeg not found" once per session.
- If yt-dlp rejects the option, the error points to **Update yt-dlp**.
- A download profile's `CustomArguments` that already holds `--sponsorblock-*` wins over the setting, and nothing is added twice.

**Files to change / code to reuse**
- `Models/DownloadSettings.cs`: `SponsorBlockMode`, `SponsorBlockCategories`, `SponsorBlockApiUrl`.
- `Services/DownloadService.cs` `BuildOptionsFromProfile(profile, url)`: add after the subtitle arguments, using `options.AddCustomOption` as for `--progress-delta`.
- `Views/SettingsView.axaml` (section after **Save dubbed audio tracks…**); `Services/ErrorMessageProvider.cs`.

**Tests (write first)**
- Unit, `DownloadServiceTests` (or a new `DownloadSponsorBlockTests.cs` next to `DownloadCompanionFilesTests.cs`):
  - each mode gives the right options;
  - no options when Off;
  - categories are joined with commas;
  - an API URL adds `--sponsorblock-api`;
  - not added to dub options;
  - a profile override wins;
  - missing FFmpeg → no options and a warning.
- Unit, `SettingsServiceTests`: round-trip and defaults.
- CLI, `SettingsTests`: choose **Remove segments**, untick Intro, download a fake video, and `FAKE_YTDLP_LOG` contains `--sponsorblock-remove sponsor,selfpromo,interaction`. Cover the expander in `Tour.SettingsAsync`.

**Risks:** "Remove" re-encodes around cuts and can take a long time on big files. The settings description says so. Remove also changes the file's duration, so a later `--download-archive` / duplicate check by duration (if ever added) must allow for it.

---

## SB-2 · SponsorBlock choice per channel ✅ Done

**Status: ✅ Done** on `feat/profiles-subtitles`, the way this story's risk note asks once the profiles UI exists: the choice is a download profile field, not a channel column.
- `DownloadProfile.SponsorBlockMode` (nullable, stored as text; null = **App setting**). The profile editor has a **SponsorBlock** box: App setting, Off, Mark segments as chapters, Remove segments. `SchemaRepair` adds the column; old profiles read App setting.
- A channel or playlist gets a SponsorBlock choice by choosing a profile for it (story 1.4 of plan 01), so the choice also works per playlist and per download. The categories and API URL always come from Settings; a profile's own `--sponsorblock-*` extra arguments still win, and FFmpeg is still required.
- Tests: `DownloadSponsorBlockTests` (profile beats setting, Off turns it off, no choice follows the setting), `SchemaRepairTests`, and CLI `SubscriptionTests.DownloadProfile_ChosenForAPlaylist_ShouldBringItsSponsorBlockChoice`.

**Size:** S · **Depends on:** SB-1 · **Gap:** D26 (per-channel, as Tartube's per-channel download options allow)

**Problem.** I want sponsor segments cut from podcasts, but not from a music channel where "Off-topic music" would cut the songs.

**Acceptance criteria**
- In the channel details panel (`IsChannelDetailsOpen`), a **SponsorBlock** combo box: **App setting** (default), **Off**, **Mark** or **Remove**.
- Downloads of that channel's videos use the channel's choice, with the categories from Settings.
- The choice survives restarts. Old databases read **App setting**.

**Files to change / code to reuse**
- `Models/Data/Channel.cs`: `SponsorBlockMode` (nullable; `SchemaRepair` adds the column).
- `Services/DownloadService.cs`: read `videoEntity.Channel` (already loaded for `DownloadFolder`).
- `Views/SubscriptionsView.axaml` details panel; `SubscriptionsViewModel`: save through `IChannelRepository.UpdateAsync`.

**Tests (write first)**
- Unit, `DownloadServiceTests`: the channel choice beats the app setting, and null falls back to it.
- Unit, `SchemaRepairTests`.
- CLI, `SubscriptionTests`: set **Remove** on a channel, download one of its videos, and check the options in `FAKE_YTDLP_LOG`. Cover the combo box in `Tour.SubscriptionsAsync`.

**Risks:** This is a step towards per-channel download profiles (`Channel.DownloadProfileId`, report gap #1). If the profiles UI lands first, add this as a profile field instead of a channel column, and drop this story.

---

## SB-3 · Refresh the metadata and thumbnail of downloaded videos ✅ Done

**Size:** M · **Depends on:** — · **Gap:** D30

**Problem.** Titles, view counts, descriptions and thumbnails change after I download a video, and imported Tartube videos often lack a thumbnail or info file. Today the only fix is **Re-Download**, which fetches the whole video again.

**Acceptance criteria**
- **Refresh metadata** is available from:
  - the Library video context menu;
  - the Library selection toolbar, for the selected videos;
  - a channel row in Subscriptions (**Refresh metadata of all videos**, with confirmation and a count).
- For a downloaded video, it runs yt-dlp with `--skip-download --write-info-json --write-thumbnail --convert-thumbnails jpg` (and `--write-description` when that setting is on). It uses `--force-overwrites` and an `-o` template that points at the existing file's folder and base name, so the side files replace the old ones in place, keeping the layout `MisplacedVideoMover` relies on.
- The library row is updated: title, description, uploader, upload date, duration, views, likes, thumbnail URL, plus `ThumbnailFilePath` / `InfoJsonPath` through the shared `RecordCompanions` (with a "replace" flag for refresh). The video file is never renamed, moved or re-downloaded, even if the title changed.
- For a video that was never downloaded (no file), only the database fields and the cached thumbnail (`ThumbnailCacheService`) are updated.
- It goes through the channel's VPN route (`FetchThroughRouteAsync`).
- Each run is one operation in the Queue's operations list with terminal output and a summary: "Refreshed 48, 2 no longer available".
- A video that is gone from the site keeps its file and its `Complete` status. It gets the note "No longer available on the site (checked 2026-12-01)".
- The result panel and failures use `LogActions`.

**Files to change / code to reuse**
- New `Services/MetadataRefreshService.cs` (+ interface, registered in `App.axaml.cs`). Reuse `SubscriptionService.FetchThroughRouteAsync` (exposed as in LS-3), `DownloadService.ApplyJavaScriptRuntime` / cookie settings (make `internal`), and `DownloadService.ParseYtDlpError` for "deleted / unavailable".
- Move `MisplacedVideoMover.RecordCompanions` into `Data/CompanionFiles.cs` with a `replace` parameter. The mover calls it with `replace: false`, so its behaviour is unchanged.
- `Data/Repositories/VideoRepository.cs`: `UpdateMetadataAsync(videoId, …)`, updating only the metadata columns.
- `Views/LibraryView.axaml` (context menu at ~369 and ~585, selection toolbar), `ViewModels/LibraryViewModel.cs`; `Views/SubscriptionsView.axaml` channel row, `SubscriptionsViewModel`.

**Tests (write first)**
- Unit, `tests/MakeItOffline.Tests/Services/MetadataRefreshServiceTests.cs` (fake `IYtDlpRunner`, scratch folder):
  - the options include `--skip-download` and `--force-overwrites`, and `-o` matches the existing base name;
  - fields are updated from the info JSON;
  - the file path is unchanged after a title change;
  - a video with no file updates only the database;
  - "deleted" keeps Complete and sets the note;
  - the channel route is used.
- Unit, `CompanionFilesTests` (new) plus the existing `MisplacedVideoMoverTests` unchanged: `replace: true` replaces a recorded thumbnail, and `replace: false` keeps it.
- CLI, `LibraryTests`:
  - download `renamed0001`, then **Refresh metadata** from the context menu;
  - the row shows the new title;
  - `Title.info.json` was rewritten next to the original file;
  - the video file has its original name;
  - the selection-toolbar and channel-row entries are reached by the test and the tour (`Tour.LibraryAsync` already opens the context menu with `LookAtMenuAsync`).
- FakeYtDlp: `--skip-download` side-file writing and the `renamed*` IDs.

**Risks**
- Refreshing a whole channel means one yt-dlp call per video. Run them one after another with the existing `DelayBetweenDownloadsMs` between calls, and make the run cancellable.
- The `-o` template must escape `%` in existing file names (`%%`), or yt-dlp writes side files under a different name. Add a test with a `%` in the title.
- Tartube-imported files may use Tartube's own naming. Matching by `Path.GetFileNameWithoutExtension(FilePath)` handles that, since the side files follow the video's name and not yt-dlp's template.
