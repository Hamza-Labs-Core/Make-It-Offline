# Issue plan 01: download profiles, subtitle choices, and the rest of the Tartube import

Planned on 2026-12-01 against `release/v0.3.16-beta` (HEAD `73b60a2`). Source: `docs/feature-parity-report.md`, items D4–D6, D15, D16, C10, S3, I1 and recommendations 1, 8 and 10.

These are GitHub-ready issues: one epic, then eight stories. Each story fits in one PR. Paths are relative to `src/MakeItOffline/` unless a path says otherwise.

---

## What is already built (and what is missing)

Checked in the code, not taken from issue text.

### Profiles (#46, #47)

| Exists | State |
|---|---|
| `Models/Data/DownloadProfile.cs` | Complete entity: quality, container, audio-only, subtitles, embed flags, `OutputTemplate`, `CustomArguments`, `Clone()` |
| `Data/Repositories/ProfileRepository.cs` / `IProfileRepository` | Complete, registered in `App.axaml.cs:203` |
| `Services/ProfilesService.cs` | CRUD, clone, set default, usage check, and `InitializeDefaultProfilesAsync()`. **Not registered and never called**, so no built-in profile exists in any database |
| `tests/MakeItOffline.Tests/Services/ProfilesServiceTests.cs` | 13 tests. The seed test expects **six** built-ins, not the five that #46 describes ("Audio Only (Best)" is the sixth) |
| `DownloadService.DownloadVideoAsync(item, profile, …)` | Picks the profile passed in, then the video's, then the channel's (`DownloadService.cs:524-535`). **A playlist's `DownloadProfileId` is never used** |
| `DownloadService.ApplyProfileSettings` | Applies quality, audio-only, container, embed flags and `OutputTemplate`. **`CustomArguments` is never applied** (only the unused `DownloadProfile.ToYtDlpOptions()` string reads it). There is a block of commented-out subtitle code at `DownloadService.cs:1288-1307` |
| `Channel.DownloadProfileId`, `Playlist.DownloadProfileId`, `Video.DownloadProfileId` | Columns exist. No UI sets them |
| UI | None: no profile manager and no picker. `DownloadItem` and `DownloadQueueItem` have no profile field, so the queue cannot carry a profile |

### Subtitles (#53)

| Exists | State |
|---|---|
| `Models/SubtitleSettings.cs` | `PreferredLanguages`, `DownloadAllLanguages`, `Format`, `ConvertToPreferredFormat`, `ToYtDlpOptions()` |
| `ViewModels/Settings/SubtitleSettingsViewModel.cs` + `Views/Settings/SubtitleSettingsPanel.axaml` | A language picker and a format picker. Reachable only as the hidden `subtitle-settings` screen (`Automation/ScreenCatalog.cs:80`). It loads and saves **its own copy** of `AppSettings`, so it would overwrite the Settings panel's changes (or be overwritten by them). `ResetToDefaults` reloads from disk, so it does not reset anything. `LoadSettings` is `async void` |
| `Views/SettingsView.axaml:218-232` | "Auto-download subtitles", "Include auto-generated" and "Embed in video file" (`Settings.Subtitle`) |
| `Views/SettingsView.axaml:254` | A second toggle, "Save subtitles (all creator-made languages)" (`Settings.Download.WriteSubtitles`), which sends `--sub-langs all,-live_chat` (`DownloadService.AllCreatorSubtitles`) |
| `DownloadService.GetSubtitleOptionsFromSettings` | The profile's settings come first, then `Settings.Subtitle` when `AutoDownload` is on, then `WriteSubtitles`. The profile and `Settings.Subtitle` paths send `all` **without** `-live_chat`, which brings back the live-chat downloads that CHANGELOG 0.3.7 removed. The profile path never sends `--sub-format` |
| `MainWindowViewModel.SubtitleLanguagesDisplay` | A summary string that already exists |

### Tartube import (#15, #23)

| Exists | State |
|---|---|
| `Models/Import/TartubeModels.cs` | Reads `fav_flag`, `bookmark_flag`, `waiting_flag`, `archive_flag`, `new_flag` and `type: "folder"` |
| `TartubeImportOptions.ImportFolders`, `.SystemFoldersToSkip`, `TartubeIdMapping.AddFolderMapping` | Exist but unused. The live path uses `Services/Import/ITartubeImportService.cs` `ImportOptions`, which has neither option |
| `TartubeImportService.CollectMediaObjects` | Walks folders but only collects channels, playlists and videos. Folders are dropped |
| `TartubeDataMapper.MapVideo` | Drops all flags (`TartubeDataMapper.cs:347`: "would be mapped to separate tables") |
| `Video.IsFavorite` (+ heart + Favorites filter), `Video.IsArchived`/`ArchivedAt` | Exist. `IsBookmarked` and `IsWaiting` do not exist |
| `Folder` entity, `FolderRepository`, `FolderTreeControl` | `Folder` links only to videos (`Folder.Videos`). Channels and playlists have no `FolderId`. The tree is not shown anywhere (parity C11, a different plan) |
| `TartubeDataMapper.GetContainerFolder` | Returns `<downloads>/<name>`. It ignores a parent Tartube folder (see risk R-I2) |
| Tests | No unit tests for `TartubeDataMapper` or `TartubeImportService`. The CLI has `Workflows.WriteTartubeExportAsync` (one channel, one video) and the tour's `ImportAsync` |
| Schema | `Data/SchemaRepair.cs` adds model columns that the database lacks, at startup. Recent columns (`Channel.ExtraUrls`, `DownloadFolder`) used this with no EF migration |

---

## Fits with existing work

Recent work this plan builds on: main v0.3.10–v0.3.15, `release/v0.3.16-beta`, and the in-progress LogActions work. Every story must keep these working. The "Fits" line in each story says which items it touches.

| # | Existing work | What the stories reuse | What they must not break |
|---|---|---|---|
| F1 | Channel and playlist download folders: `Channel/Playlist.DownloadFolder`, `Data/LibraryFolderRepair.cs`, `Services/Import/TartubeLocator.cs`, `VideoRepository.GetChannelFolderAsync`, `DownloadService.OrganizeOutputPath` (v0.3.7, v0.3.13, v0.3.14) | Profiles change the file name only. The folder still comes from `OrganizeOutputPath` | A profile `OutputTemplate` that contains `%(channel)s` or `%(uploader)s` makes `OrganizeOutputPath` return the path unchanged (`DownloadService.cs:2005`), so the video would skip the channel's folder. Stories 1.1 and 1.2 must check for this. The drive-not-available guard (`DownloadService.cs:633-641`) must still fire |
| F2 | `Data/MisplacedVideoMover.cs`: moves videos with their thumbnail, info file, subtitles and `.part`, and records `SubtitleFiles` (v0.3.15, extended in LogActions work) | Subtitle files keep yt-dlp's `Title.<lang>.<ext>` names, so the mover, `SubtitleService` and `VideoPlayerService.FindCompanionFiles` still find them | A format choice (`srt`, `ass`) must keep the `Title.<lang>.<ext>` pattern. A profile `OutputTemplate` that adds subfolders would split companion files from the video, which the mover does not expect. Reject templates with path separators (1.2) |
| F3 | Several URLs per channel: `Channel.ExtraUrls` (v0.3.12) | A channel's profile applies to videos found through any of its URLs | The "Edit channel URLs" row action and overlay (`SubscriptionsView.axaml:206/303/608`) and their CLI tests stay as they are. The profile choice is a separate action |
| F4 | Each channel check is its own operation with a Download All button (v0.3.11, `TerminalService`) | Videos queued from a check get the channel's profile through `DownloadService`'s video → channel → playlist order. Nothing new is needed in the check | The terminal must still show `Profile: <name>` (`DownloadService.cs:436`) |
| F5 | Update yt-dlp button (v0.3.10, `SettingsView.axaml`) | — | Settings sections added by 1.2 and 1.5 go elsewhere in `SettingsView.axaml`. `SettingsTests` and the tour's `SettingsAsync` must still find the button |
| F6 | The downloads list shows each video's channel and playlist: `DownloadItem.Source`, `DownloadService.FillSourceAsync`, `QueueView.axaml` (v0.3.16) | 1.3 adds the profile name next to the existing Source line, filled at the same point | `QueueTests` for the Source line stay green. `FillSourceAsync` still runs before a download starts |
| F7 | Open folder buttons in Subscriptions (73b60a2): `OpenChannelFolderCommand`, `OpenLibraryFolderCommand` | 1.4 adds its row action next to these buttons and follows their tooltip and AutomationProperties pattern | The order of the row actions and their names, which `SubscriptionTests` selects with `row:… >> <name>` |
| F8 | The shared `LogActions` control (Copy / Copy log / Open log folder) and `Services/AppLog.cs`. **Not merged yet**: they are only in the in-progress LogActions work (checkpoint `1c8d7e2`), used by `ErrorDialog`, `ImportWizardView`, `QueueView` and `SubscriptionsView` | Errors in the profile manager (1.2) and the import result (1.7, 1.8) use `<controls:LogActions/>` and do not build their own copy buttons | Do not add new "📋 Copy" buttons. If LogActions has not merged when a story starts, rebase onto it first; do not copy it |
| F9 | The CLI test harness (`tests/MakeItOffline.Cli.Tests`: `AppFixture`, `Tour`, `Workflows`, `FakeYtDlp` log) and `CoverageTests` | Every new control is reached by `Tour.cs` or a test. yt-dlp arguments are checked with `app.ReadYtDlpLogAsync()`, as in `SettingsTests.Quality_ShouldBeUsedForTheNextDownload` | Do not add entries to `CoverageTests.Unreachable` or `.Unfinished`. When 1.5 places `SubtitleSettingsPanel` in Settings, remove `"subtitle-settings"` from `Tour.HiddenScreensAsync` and `ScreenCatalog`, or keep both reachable |

---

## Epic: Download profiles, subtitle choices and the rest of the Tartube import

**Labels:** `epic`, `phase-2`, `tartube-parity`
**Reopens or follows:** #46, #47 (profiles), #53 (subtitle UI), #15, #23 (Tartube import). All of these are closed but not finished. Close each one again only when its stories below have merged.

### Problem
People coming from Tartube cannot:
- keep a "720p", "audio only" or "my yt-dlp arguments" setup and use it for one download or one channel
- choose which subtitle languages to save, or in which format
- keep their Tartube favourites, bookmarks, watch-later list, archive marks or folders after an import

All of the data models and most of the services already exist. They are not registered, not wired into downloads, or not shown on screen.

### Goal
- Six built-in profiles, plus user-made ones, are managed in Settings. One can be chosen per download, per channel and per playlist.
- Subtitle languages and formats are chosen in Settings and in a profile.
- A Tartube import brings over favourite, bookmark, waiting and archive marks, and Tartube folders.

None of this changes where files go on disk (F1, F2).

### Stories

| ID | Story | Size | Depends on | Issues | Status |
|---|---|---|---|---|---|
| 1.1 | Create the built-in profiles and apply every profile setting in downloads | S | — | #46 | ✅ Done (`feat/profiles`) |
| 1.2 | Profile manager in Settings | M | 1.1 | #47 | ✅ Done (`feat/profiles`) |
| 1.3 | Choose a profile when adding a download | S | 1.1 | #47 | ✅ Done (`feat/profiles`) |
| 1.4 | Choose a profile for a channel or playlist | M | 1.1 | #47 | ✅ Done (`feat/profiles-subtitles`) |
| 1.5 | Subtitle languages and format in Settings | M | — | #53 | ✅ Done (`feat/profiles-subtitles`) |
| 1.6 | Subtitle languages and format in a profile | S | 1.2, 1.5 | #53, #46 | ✅ Done (`feat/profiles-subtitles`) |
| 1.7 | Import Tartube favourite, bookmark, waiting and archive marks | M | — | #15, #23 | ✅ Done (`feat/library-flags`) |
| 1.8 | Import Tartube folders | M | 1.7 (shared files) | #15, #23 | ✅ Done (`feat/library-organize`) |

**Order:** 1.1 → (1.2, 1.3, 1.4 in parallel) → 1.6. Then 1.5 and 1.7 → 1.8 can run alongside.

**Out of scope** (parity items owned by other plans):
- showing the folder tree, Move to Folder, and drag and drop (C11, C12, #52)
- New, Waiting and Bookmarks filters and the watched state (C13, C16, C17, recommendation 4)
- archive protection from auto-delete (C19)
- exporting and importing profile sets (I8)
- listing a video's subtitles before downloading (D29)

### Done when
- All eight stories have merged.
- `dotnet test` passes, including `CoverageTests`.
- The tour reaches every new control.
- CHANGELOG has an entry for each story.
- The issues above are closed with links to the PRs.

---

## Story 1.1: Create the built-in profiles and apply every profile setting in downloads

**Status: ✅ Done** on `feat/profiles`. Notes from the implementation:
- `ProfileValidator` (`Services/ProfileValidator.cs`) holds every rule: name, file-name template (no `/`, `\`, `..`, `%(channel)s`, `%(uploader)s`, characters Windows refuses, and it must contain `%(ext)s`), and extra arguments (each one an option, quotes kept, the forbidden list refused). The service, the download and the editor use it.
- `DownloadService.OrganizeOutputPath` no longer skips the channel's folder for a template with `%(channel)s` or `%(uploader)s`: a profile template only names the file. A template saved before the rules existed is ignored with a warning, and forbidden arguments in such a profile are left out with a warning.
- `IsDefault` is kept, documented as "listed first in pickers" only. Nothing uses it for a download.
- The audio format (mp3, m4a, opus, …), the audio bitrate (`--audio-quality 192K`) and the container (mp4, mkv, webm) are now sent as chosen; before, every audio profile asked for "best" and every container for mp4.
- The terminal shows `Profile: <name> (from the channel)` (or video, or `playlist '<name>'`) when the profile is not the one chosen for the download.

**Size:** S. **Issue:** #46. **Labels:** `profiles`, `downloads`

### Problem
"Download profiles" exist in the database, but a new or existing library has none. A profile set on a channel today would also lose its custom yt-dlp arguments, and a playlist's profile is ignored. Every profile story after this one needs profiles that exist and actually apply.

### Acceptance criteria
1. At startup, after `SchemaRepair` and before `LibraryFolderRepair` (`Services/InitializationService.cs`), the app creates any missing built-in profile. Running this again creates no duplicates. A failure is logged and does not stop startup.
2. The six built-ins are Best Quality, 1080p, 720p, 480p, Audio Only (MP3) and Audio Only (Best). Update #46's text from "5" to "6".
3. **A profile is used only when one is chosen.** A download with no profile on the video, channel or playlist still uses Settings → Video Quality and the companion-file settings, exactly as today. `IsDefault` never changes a download on its own (see risk R-P1).
4. The profile is resolved in this order: the profile passed in, then the video's, then the channel's, then **the playlist's**. When the video belongs to several playlists, the first playlist that has a profile wins, and the log says which one.
5. `CustomArguments` is applied: each token goes to `options.AddCustomOption`, quoted values are kept, and the yt-dlp log shows the arguments. These arguments are refused, with a logged warning, because they would break folders, companion files or safety: `--exec`, `--exec-before-download`, `-o`/`--output`, `-P`/`--paths`, `--config-location`, `--batch-file`/`-a`, `--download-archive`.
6. An `OutputTemplate` is a file-name template only. Values with `/`, `\`, `..`, `%(channel)s` or `%(uploader)s` are rejected with an error that says why. The video still lands in its channel or playlist folder (F1).
7. Delete the commented-out subtitle block in `ApplyProfileSettings` (subtitles are already handled by `GetSubtitleOptionsFromSettings`).

### Files
- `App.axaml.cs`: register `ProfilesService` as a singleton.
- `Services/InitializationService.cs`: call `InitializeDefaultProfilesAsync()`.
- `Services/ProfilesService.cs`: stop seeding built-ins with `IsDefault`, or keep the flag but document it as "selected first in the pickers" only. Add `ValidateProfile` rules for `OutputTemplate` and `CustomArguments`; keep these rules in one `ProfileValidator` so 1.2 can show the same messages.
- `Services/DownloadService.cs`: add the playlist fallback in `DownloadVideoOnceAsync` (the `.Include` chain must load `PlaylistVideos.Playlist.DownloadProfile`). Apply custom arguments in `ApplyProfileSettings`, splitting them with the same tokenizer the profile editor uses. Remove the dead comment.

### Tests (write first)
- `tests/MakeItOffline.Tests/Services/ProfilesServiceTests.cs`:
  - seeding twice keeps six built-ins
  - no built-in is applied without a choice
  - templates with path separators or `%(channel)s` are rejected
  - forbidden arguments are rejected
- `tests/MakeItOffline.Tests/Services/DownloadServiceTests.cs`:
  - the playlist's profile is used when the video and channel have none
  - the channel's profile beats the playlist's
  - `CustomArguments` reach the `OptionSet`
  - `OrganizeOutputPath` still puts a profile download into the channel's folder (extend `DownloadOutputPathTests.cs`)
- CLI `tests/MakeItOffline.Cli.Tests/QueueTests.cs`: a video whose seeded channel has the "Audio Only (MP3)" profile makes the fake yt-dlp log show `-x --audio-format mp3`. Seed this through `AppFixture.OpenDatabase()`, because the UI comes in 1.4.
- No new controls.

### Fits
F1, F2 (the template checks), F4 (the terminal still shows the profile name).

### Risks
- **R-P1:** `GetDefaultProfileAsync` returns "Best Quality" (mp4 + embed metadata). If any code used it as a fallback, every download would change container and stop following Settings → Video Quality, and `SettingsTests.Quality_ShouldBeUsedForTheNextDownload` would fail. Criterion 3 and its test prevent that.
- Libraries made before this story may hold user-made profiles (from `LibraryExportService` import). Seeding matches by name, so a user profile called "720p" with `IsBuiltIn = false` blocks the built-in. Log it and skip; do not rename it.

---

## Story 1.2: Profile manager in Settings

**Status: ✅ Done** on `feat/profiles`. Notes from the implementation:
- Each row has its own Clone, Edit and Delete buttons (`#ProfilesList >> row:<name> >> Clone`); New profile sits at the top of the section. Delete is disabled for built-in profiles, like Edit.
- Clone opens the editor with "<name> copy" as the name, so the user names the copy there; it keeps the source's subtitle fields.
- The editor is `Views/Settings/ProfileEditorDialog.axaml`, placed in `MainWindow.axaml` above the Settings overlay (the overlay itself scrolls, so a dialog inside it could not cover the window).

**Size:** M. **Issue:** #47. **Depends on:** 1.1. **Labels:** `profiles`, `ui`

### Problem
"I want a '720p, embed thumbnail' setup that I can reuse, and I can't make one." There is no screen that lists, creates, clones, edits or deletes download profiles.

### Acceptance criteria
1. Settings has a **Download profiles** section, placed after "Video Quality" and away from the Update yt-dlp area (F5). It lists every profile with its name, its `GetDescription()` summary, "Built-in", and "Used by N channels/playlists" (`GetUsageCountAsync`).
2. The section has New, Clone, Edit and Delete buttons.
   - Built-in profiles cannot be edited or deleted. Edit is disabled with the tooltip "Built-in profiles cannot be changed — clone it". Clone asks for a name.
   - Deleting a profile that is in use is refused with the service's message ("used by N channel(s) or playlist(s)").
3. The editor is an overlay dialog with these fields:
   - Name and Description
   - Video quality (best, 2160, 1440, 1080, 720, 480, 360, worst)
   - Container (mp4, mkv, webm)
   - Audio only, with audio format (mp3, m4a, opus, best) and audio quality (128, 192, 320, best)
   - Embed thumbnail, Embed metadata
   - File-name template (with the default shown as a watermark)
   - Extra yt-dlp arguments

   Subtitle fields come in 1.6.
4. The editor checks values with 1.1's `ProfileValidator` as the user types. Save stays disabled until the values are valid, and the error is shown inline.
5. Errors from the service (a duplicate name, a deleted profile) show inline with `<controls:LogActions/>` (F8).
6. Every action is logged at INFO with the profile ID and name.

### Files
- New `ViewModels/Settings/DownloadProfilesViewModel.cs` and `ProfileEditorViewModel.cs`. Use CommunityToolkit `[ObservableProperty]` and `[RelayCommand]`, following `SubtitleSettingsViewModel`.
- New `Views/Settings/DownloadProfilesPanel.axaml`, placed in `Views/SettingsView.axaml`. Use an overlay like the Edit-channel-URLs overlay in `SubscriptionsView.axaml:608`, so the CLI can drive it.
- `App.axaml.cs`: register both view models. `Automation/ScreenCatalog.cs` is only needed if the panel cannot be reached from `settings`.
- Reuse: `ProfilesService` (all of it), `DownloadProfile.GetDescription()`, `DownloadProfile.Clone()`.

### Tests (write first)
- `tests/MakeItOffline.Tests/ViewModels/DownloadProfilesViewModelTests.cs`:
  - loads six built-ins
  - New, then Save, adds a profile
  - Edit is disabled for built-ins
  - Clone copies the settings
  - Delete of a profile in use shows the error and keeps the profile
  - Save stays disabled for a bad template or forbidden argument
- `tests/MakeItOffline.Cli.Tests/SettingsTests.cs` (new `Profiles_*` tests):
  - Create "My 720p" and see it in the list and in the database.
  - Clone "Audio Only (MP3)", edit the clone, and see it saved.
  - Delete fails for a profile that a seeded channel uses.
- `Tour.SettingsAsync`: open the section, open New, Clone and Edit, and an error state (`vm set …ErrorMessage`), then close each. `CoverageTests` must pass with no new `Unreachable` entries (F9).

### Fits
F5, F8, F9.

### Risks
- `SettingsView` is already long. Keep the panel in its own `UserControl` so `SettingsView.axaml` changes by one line.
- `ProfileRepository` uses an `IDbContextFactory`, so it is safe from the UI thread. Still, await every call and do not use `async void`.

---

## Story 1.3: Choose a profile when adding a download

**Status: ✅ Done** on `feat/profiles`. Notes from the implementation:
- `DownloadService` reads `DownloadItem.ProfileId` itself (it now takes `IProfileRepository`), so the queue still calls `DownloadVideoAsync(item, profile: null, …)`. `FillSourceAsync` also fills the profile name, at the same points as the Source line.
- Add Multiple URLs is unchanged (no profile choice). It is listed as a follow-up in the PR.

**Size:** S. **Issue:** #47. **Depends on:** 1.1. **Labels:** `profiles`, `downloads`, `ui`

### Problem
"I want this one video as MP3 without changing my settings." The Add Download and Add URL forms only ask for a VPN route.

### Acceptance criteria
1. The **Add Download** dialog (`Views/MainWindow.axaml:135-191`) and the queue's **Add URL** dialog (`Views/QueueView.axaml`, the panel with the "VPN route" ComboBox) each get a **Download profile** ComboBox. It sits under the VPN route box and uses the same layout. Its first entry is "Use settings (no profile)", which is selected by default.
2. The chosen profile goes with the item: add `DownloadItem.ProfileId` (init-only, like `VpnRoute`), `DownloadQueueItem.ProfileId` (a new column, added by `SchemaRepair`), and `DownloadQueueManager.AddToQueueAsync(url, priority, vpnRoute, profileId)`.
   - The value is saved and restored the same way as `VpnRoute` (`DownloadQueueManager.cs:1051`, `:1110`), so it survives a restart.
   - It is passed to `DownloadService.DownloadVideoAsync(item, profile, …)`. A profile chosen here beats the channel's profile.
3. Playlist mode in Add URL applies the chosen profile to every video it queues. Add Multiple URLs is out of scope for this story; log it as a follow-up issue.
4. A queue row shows the profile name after the existing Source line (F6) when one is set, for example "Profile: 720p".
5. When the profile was deleted between queueing and download, the download uses settings and logs a warning. It does not fail.

### Files
- `ViewModels/MainWindowViewModel.cs` (`AddDownloadAsync`, `AvailableProfiles`, `SelectedProfile`) and `ViewModels/QueueViewModel.cs` (`AddUrlAsync`, the playlist path).
- `Models/DownloadItem.cs`, `Models/Data/DownloadQueueItem.cs`, `Services/DownloadQueueManager.cs` (`AddToQueueAsync`, save, restore and start, near line 899).
- `Views/MainWindow.axaml`, `Views/QueueView.axaml`.
- Reuse `ProfilesService.GetAllProfilesAsync`. Load the profiles each time a dialog opens (in `ShowAddDownloadDialog` and `ShowAddUrlDialog`), so profiles made in 1.2 appear without a restart.

### Tests (write first)
- `tests/MakeItOffline.Tests/Services/DownloadQueueManagerTests.cs`:
  - `ProfileId` is saved and restored
  - a profile ID that no longer exists falls back to settings
- `tests/MakeItOffline.Tests/ViewModels/MainWindowViewModelTests.cs`: Add Download passes the selected profile.
- `tests/MakeItOffline.Cli.Tests/QueueTests.cs`:
  - Add URL with "Audio Only (MP3)" makes the fake yt-dlp log show `--audio-format mp3` for that ID.
  - The queue row shows "Profile: Audio Only (MP3)".
  - "Use settings" still sends `height<=…`. Reuse the pattern of `SettingsTests.Quality_ShouldBeUsedForTheNextDownload`.
- `Tour.QueueAsync` and `Tour.DialogsAsync`: `set "Download profile" "720p"` in both dialogs.

### Fits
F6 (the row layout), F9.

### Risks
- `DownloadItem` is shared by queue, history and terminals. Use init-only properties so existing callers do not change.
- `QueueTests` that count text lines in a row could break when the new line is added. Show the line only when a profile is set.

---

## Story 1.4: Choose a profile for a channel or playlist ✅ Done

**Status: ✅ Done** on `feat/profiles-subtitles`. Notes from the implementation:
- The row action (a "tune" icon, tooltip "Download profile: how its videos are downloaded", name "Download profile for {Name}") sits just before Open folder in all four row templates. It opens one dialog for channels and playlists (`EditProfileCommand`, `SaveProfileCommand`, `CancelEditProfileCommand`); its picker is named "Profile for downloads".
- `IChannelRepository`/`IPlaylistRepository.SetDownloadProfileAsync` update only `DownloadProfileId` (`ExecuteUpdateAsync`), so the folder, addresses and route cannot be overwritten; an unknown profile is refused with `ArgumentException`. `SubscriptionService.SetChannelDownloadProfileAsync` / `SetPlaylistDownloadProfileAsync` log the change.
- Rows and cards show "Profile: …" when one is set (`Channel/Playlist.ProfileDisplay`; the subscription lists now include the profile). The channel details panel shows "Profile: …" or "Profile: none (follows Settings)".
- + Add has the picker too. With several URLs it is set on the channels and playlists that were added or subscribed again; ones already subscribed or merged keep their profile.

**Size:** M. **Issue:** #47. **Depends on:** 1.1. **Labels:** `profiles`, `subscriptions`, `ui`

### Problem
"Everything from this music channel should be MP3." This is Tartube's per-channel download options (parity C10). `Channel.DownloadProfileId` is already used when downloading, but nothing on screen sets it.

### Acceptance criteria
1. Each channel row and playlist row, in both the list and grid templates of `SubscriptionsView.axaml`, gets a row action named "Download profile for {Name}". It sits next to the Open folder buttons (F7). It opens a small overlay with a profile ComboBox ("Use settings (no profile)" plus every profile), Save and Cancel.
2. The **Add Subscription** form gets the same ComboBox. The default is "Use settings".
3. Saving sets `Channel.DownloadProfileId` or `Playlist.DownloadProfileId` through `SubscriptionService`, without touching `DownloadFolder`, `ExtraUrls` or `VpnRoute` (F1, F3). The channel details panel shows "Profile: …".
4. Videos queued later by a channel check, or by Download All, use the profile (F4). Videos already in the queue keep what they had.
5. "Edit channel URLs" is not changed (F3).

### Files
- `ViewModels/SubscriptionsViewModel.cs`: `EditProfileCommand`, `SaveProfileCommand`, `CancelEditProfileCommand`, `AvailableProfiles`. Follow the `EditChannelUrls*` pattern and `IsEditUrlsOpen`.
- `Services/ISubscriptionService.cs` and `SubscriptionService.cs`: add `SetDownloadProfileAsync(channelId | playlistId, profileId?)`.
- `Views/SubscriptionsView.axaml`: two row templates for channels, two for playlists, and the overlay.

### Tests (write first)
- `tests/MakeItOffline.Tests/Services/SubscriptionServiceTests.cs` (or the existing subscription tests):
  - setting and clearing the profile keeps `DownloadFolder` and `ExtraUrls`
  - an unknown profile ID is rejected
- `tests/MakeItOffline.Cli.Tests/SubscriptionTests.cs`:
  - `row:Seeded channel >> Download profile for Seeded channel`, choose "Audio Only (MP3)", Save, and check the database
  - "Check channel" then Download All sends `--audio-format mp3` and still writes into the channel's folder (`AppFixture.Downloads` or the seeded folder)
  - Add Subscription with a profile stores it
- `Tour.SubscriptionsAsync`: open and cancel the overlay in list view and grid view, for one channel and one playlist.

### Fits
F1, F3, F4, F7, F9.

### Risks
- The row actions are crowded. Check the grid view at 1280 px wide, and use an icon button with a tooltip, like the Open folder buttons.
- `ProfilesService.DeleteProfileAsync` already refuses a profile in use. 1.2's tests cover this, and this story makes it reachable.

---

## Story 1.5: Subtitle languages and format in Settings ✅ Done

**Status: ✅ Done** on `feat/profiles-subtitles`. Notes from the implementation:
- `Views/Settings/SubtitleSettingsPanel.axaml` is now the compact Settings → Subtitles section (also placed in the detailed `SettingsWindow`); `SubtitleSettingsViewModel` edits `MainWindowViewModel.Settings.Subtitle` directly (`MainWindowViewModel.Subtitles`). The language list is `Views/Controls/SubtitleLanguagePicker.axaml` + `SubtitleLanguageListViewModel` (search by name, own name or code; the first match is picked, so Add is one click).
- `Models/SubtitleArgs.cs` builds the arguments for Settings and profiles: All → `all,-live_chat`, a format → `--sub-format <fmt>/best`, Convert → `--convert-subs <fmt>` (srt, vtt, ass only). The formats offered are Best, SRT, VTT and ASS.
- New `SubtitleSettings` defaults are the old behaviour: Save on, All languages, no auto-generated, Best. `SettingsService` runs `AppSettings.MigrateSubtitleChoices` when it reads a file; saving writes `Download.WriteSubtitles` as a copy of "Save subtitles" (`CopySubtitleChoiceToOldSwitch`), so the rule never fires twice and older builds read the same choice. Downloads no longer read `WriteSubtitles`. Real-shaped old files are in `tests/MakeItOffline.Tests/Fixtures/Settings`.
- The hidden `subtitle-settings` screen is removed (`ScreenCatalog`, `Tour.HiddenScreensAsync`, `HiddenScreenTests`).

**Size:** M. **Issue:** #53. **Labels:** `subtitles`, `settings`, `ui`

### Problem
"I only want English and Arabic subtitles, as .srt." Settings can save "all creator-made" subtitles or none, plus two toggles. The language and format picker exists but cannot be reached. Settings also has two subtitle switches that overlap: "Auto-download subtitles" and "Save subtitles (all creator-made languages)".

### Acceptance criteria
1. Settings has **one** Subtitles section that replaces `SettingsView.axaml:218-232` and the "Save subtitles…" checkbox at line 254:
   - **Save subtitles**: on or off.
   - **Languages**: All languages, or Chosen languages. Chosen languages uses the picker from `SubtitleSettingsPanel`: a search box, add and remove, and the default `en`.
   - **Include auto-generated**.
   - **Format**: Best (keep what the site gives), SRT, VTT or ASS, with **Convert to this format**.
   - **Embed in video file**.

   Use the wording "auto-generated", not "automatic captions".
2. **One settings object.** The section binds to `MainWindowViewModel.Settings.Subtitle`, and the main Settings Save button saves it. `SubtitleSettingsViewModel` no longer loads or saves its own copy of `AppSettings`.
3. Existing settings are migrated once on load, with no surprise for current users:
   - `Download.WriteSubtitles = true` and `Subtitle.AutoDownload = false` → Save subtitles on, All languages.
   - Both off → Save subtitles off.
   - `Subtitle.AutoDownload = true` keeps its languages.

   `Download.WriteSubtitles` is kept only for reading old files (`[Obsolete]` and not written), or is set from the new value so older builds read the same choice.
4. **All languages** always sends `--sub-langs all,-live_chat` (CHANGELOG 0.3.7). Chosen languages sends `--sub-langs en,ar`. A format other than Best sends `--sub-format <fmt>/best`, and adds `--convert-subs <fmt>` when Convert is on.
5. Files are still named `Title.<lang>.<ext>` next to the video, so the player, `SubtitleService` and `MisplacedVideoMover` find them (F2).
6. Reset to defaults resets the section to the defaults; the old bug reloaded from disk instead.

### Files
- `Models/SubtitleSettings.cs`: change `ToYtDlpOptions()` so that "all" becomes `all,-live_chat`, and use the `fmt/best` fallback.
- `Models/AppSettings.cs` / `Services/SettingsService.cs`: the one-time migration, with a settings version field or an idempotent rule.
- `ViewModels/Settings/SubtitleSettingsViewModel.cs`: build it from a `SubtitleSettings` instance instead of `ISettingsService`. Remove `async void`. Fix `ResetToDefaults`.
- `Views/Settings/SubtitleSettingsPanel.axaml`: move the language picker into a reusable `Views/Controls/SubtitleLanguagePicker.axaml`, which 1.6 also uses. Place the panel in `SettingsView.axaml`.
- `Services/DownloadService.cs`: `GetSubtitleOptionsFromSettings` reads the single model. Keep `AllCreatorSubtitles` as the "all" output.
- `Automation/ScreenCatalog.cs` / `Tour.HiddenScreensAsync`: remove `subtitle-settings`, or keep it pointing at the same view model (F9).
- Reuse: `SubtitleLanguage.GetAllLanguages()`, `MainWindowViewModel.SubtitleLanguagesDisplay`, `DownloadService.ApplySubtitleArgs` (it already handles `--sub-format` and `--convert-subs`).

### Tests (write first)
- `tests/MakeItOffline.Tests/Models/SubtitleSettingsTests.cs`:
  - "all" includes `-live_chat`
  - chosen languages are joined in order
  - the format and convert arguments are correct
  - Best sends no format
- `tests/MakeItOffline.Tests/Models/AppSettingsTests.cs`: all three migration cases, and running the migration twice changes nothing.
- `tests/MakeItOffline.Tests/ViewModels/SubtitleSettingsViewModelTests.cs` (new): add or remove a language; Reset; edits change the shared `SubtitleSettings` instance.
- `tests/MakeItOffline.Tests/Services/DownloadCompanionFilesTests.cs`: the default (migrated) settings still give `--write-subs --sub-langs all,-live_chat`.
- `tests/MakeItOffline.Cli.Tests/SettingsTests.cs`:
  - Choose languages `en` and `ar` and format SRT, then Save. `ReadSettings()` shows them, and the next download's fake yt-dlp log has `--sub-langs en,ar --sub-format srt/best`.
  - Turn off Save subtitles, and the log has no `--write-subs`.
- `Tour.SettingsAsync`: drive every control of the section: the language search, Add, Remove, each format, Convert and Embed.

### Fits
F2, F5 (the section is far from the Update yt-dlp area), F9.

### Risks
- **The migration is the main risk.** A wrong rule silently stops subtitle downloads for every existing user. Test it with copies of real-shaped `settings.json` files kept under `tests/.../Fixtures`, never the user's real file.
- `SettingsTests` that name the "Save subtitles (all creator-made languages)" label must be updated in the same PR.

---

## Story 1.6: Subtitle languages and format in a profile ✅ Done

**Status: ✅ Done** on `feat/profiles-subtitles`. Notes from the implementation:
- `DownloadProfile.SubtitleMode` (`ProfileSubtitleMode`: Settings = 0, None, Custom) and `SubtitleFormat` (stored as text, null = Best); `SchemaRepair` adds both to older databases as Settings / null. `Clone()` copies every subtitle field, and library export/import carries them.
- The profile's `EmbedSubtitles` now applies only in Custom mode (it is part of the subtitle choice); before, a profile could embed subtitles that Settings did not save.
- Custom has no Convert box: it asks for the format with the `/best` fallback.
- The profile list's summary names the choice, e.g. "subtitles: es as VTT" or "no subtitles".

**Size:** S. **Issue:** #53, #46. **Depends on:** 1.2, 1.5. **Labels:** `subtitles`, `profiles`, `ui`

### Problem
"This Spanish channel should get Spanish subtitles, the rest English." Subtitles can be set only for the whole app. Report item D15 asks for a per-download choice. Choosing a profile per download (1.3) or per channel (1.4) gives that, once a profile can hold subtitle settings.

### Acceptance criteria
1. The profile editor (1.2) gets a Subtitles group:
   - **Use settings**, **None**, or **Custom**.
   - Custom shows `SubtitleLanguagePicker` (from 1.5), All languages, Include auto-generated, Format and Embed.
2. Add `DownloadProfile.SubtitleFormat` (nullable, added by `SchemaRepair`) and a `SubtitleMode` (Settings, None or Custom). Today, "has subtitle settings" is inferred from `SubtitleLanguages` / `DownloadAllSubtitles`, which cannot express "None".
3. `GetSubtitleOptionsFromSettings`:
   - Custom gives the same arguments as 1.5, including `-live_chat` and `--sub-format`.
   - None gives no subtitle arguments, even when Settings saves subtitles.
   - Settings falls through to the Settings model.
4. Built-in profiles use the Settings mode.

### Files
- `Models/Data/DownloadProfile.cs` (`SubtitleMode`, `SubtitleFormat`, and `Clone()` copies them).
- `Data/MakeItOfflineDbContext.cs` (column settings).
- `Services/DownloadService.cs` (`GetSubtitleOptionsFromSettings`).
- `ViewModels/Settings/ProfileEditorViewModel.cs` and the editor view.
- Optional: share the argument-building code between `SubtitleSettings` and the profile, through one static `SubtitleArgs.Build(...)`.

### Tests (write first)
- `tests/MakeItOffline.Tests/Services/DownloadServiceTests.cs`: all three modes, including None while Settings saves subtitles, and Custom "all" including `-live_chat`.
- `tests/MakeItOffline.Tests/Models/DownloadProfileTests.cs`: `Clone` copies the subtitle fields.
- CLI `SettingsTests`: make a profile with Custom `es`/VTT, use it in Add URL, and check that the log has `--sub-langs es --sub-format vtt/best`.
- Tour: open the editor's Subtitles group in Custom mode.

### Fits
F2, F9.

### Risks
- `SchemaRepair` adds the new columns with default values. Existing profiles must read as the Settings mode, so make the enum's default 0 = Settings.

---

## Story 1.7: Import Tartube favourite, bookmark, waiting and archive marks ✅ Done

> **Done** (`feat/library-flags`, together with plan 03 stories 3.14–3.17, one set of columns and one mapper change). Where the code differs from this story:
> - Names follow plan 03: Tartube's `waiting_flag` is `Video.IsWatchLater` / `WatchLaterSince` (not `IsWaiting` / `WaitingSince`); bookmarks are `IsBookmarked` / `BookmarkedAt`; `new_flag` is `IsNew` / `NewSince`.
> - **No EF migration**: the model snapshot is stale (plan 03, decision 1). `SchemaRepair` adds the columns (`NOT NULL DEFAULT 0`, so nothing is marked on upgrade) and `LibraryIndexSetup` adds `IX_Videos_IsNew_NewSince`, `IX_Videos_IsWatchLater_WatchLaterSince` and `IX_Videos_IsBookmarked_BookmarkedAt`.
> - `new_flag` **is** mapped (plan 03 story 3.17), but only for videos the import adds; importing again never makes an existing video new.
> - `TartubeDataMapper.ApplyUserMarks` sets the marks (only turns them on; a mark already on keeps its time). `MapVideo` sets none, so the option can leave them out. Existing videos that "Skip duplicates" skips get their marks at the end of the video phase in batches of 500 (one query per batch, no query per video). `waiting_flag` no longer has its own status branch.
> - The counters are `ImportStatistics.MarkedFavorites`, `MarkedBookmarks`, `MarkedWatchLater`, `MarkedArchived`, `MarkedNew`, shown as "Marked videos: 1 favourite, 2 bookmarks, …" in step 2 (while the option is on) and step 4. The error area of the wizard already uses `<controls:LogActions/>`.
> - The Library shows read-only icons for watch later, bookmark and archived, and a "New" badge. Filters for the marks were built too (plan 03 stories 3.14–3.16).

**Size:** M. **Issues:** #15, #23. **Labels:** `import`, `tartube`, `library`

### Problem
"After importing from Tartube, my favourites, bookmarks and watch-later list are gone." The importer reads `fav_flag`, `bookmark_flag`, `waiting_flag` and `archive_flag` and then drops them (`TartubeDataMapper.cs:347`).

### Acceptance criteria
1. The marks are mapped as follows. "Import time" means the time the import ran.

   | Tartube flag | Make-It-Offline value | Changed-at value | Status |
   |---|---|---|---|
   | `fav_flag` | `Video.IsFavorite` | `FavoriteChangedAt` = import time | existing |
   | `archive_flag` | `Video.IsArchived` | `ArchivedAt` = import time | existing |
   | `bookmark_flag` | `Video.IsBookmarked` | `BookmarkedAt` | **new** |
   | `waiting_flag` | `Video.IsWaiting` | `WaitingSince` | **new** |

   `SchemaRepair` adds the new columns. Also add an EF migration, so that the model snapshot stays correct.
2. The wizard's Import Options has a checkbox, "Import favourites, bookmarks, watch-later and archive marks", on by default. This adds `ImportOptions.ImportUserMarks`.
3. **Importing again adds marks without removing any.** For a video that already exists, a mark that is set in Tartube is turned on, even when "Skip duplicates" is on. A mark the user changed since the last import is never turned off. People who already imported their library get their marks by importing again.
4. The preview (step 2) and the results (step 4) show "Marked videos: N favourites, N bookmarks, N waiting, N archived" (new `ImportStatistics` counters). The result area uses `<controls:LogActions/>` (F8).
5. The Library shows read-only icons on a video row and card for Bookmarked, Waiting and Archived, next to the existing heart. These are a `PathIcon` with a tooltip, not controls. Filters for these marks belong to the Waiting/Bookmarks plan (parity C13/C16); state this in the PR.
6. `new_flag` is **not** mapped here. It belongs with the watched/new state (parity recommendation 4). It is logged as a count, so that work can map it later.

### Files
- `Models/Data/Video.cs` (2 bools + 2 dates), `Data/MakeItOfflineDbContext.cs`, and a new migration under `Migrations/`.
- `Services/Import/TartubeDataMapper.cs`: `MapVideo` sets the marks. Add a new `ApplyUserMarks(existing, source, now)` used for existing videos.
- `Services/Import/TartubeImportService.cs` (`ImportVideosAsync`): the existing-video branch at lines 640-690 applies the marks before the `SkipDuplicates` `continue`.
- `Services/Import/ITartubeImportService.cs` (`ImportOptions`, `ImportStatistics`).
- `ViewModels/ImportWizardViewModel.cs`, `Views/ImportWizardView.axaml` (the checkbox and the counters).
- `Views/LibraryView.axaml`: the icons, in both row and card templates near lines 497 and 745.
- Reuse: `Data/Repositories/VideoRepository` batch update (`updateBatch`), `ImportProgress`.

### Tests (write first)
- New `tests/MakeItOffline.Tests/Services/Import/TartubeDataMapperTests.cs`:
  - each flag maps to its column
  - missing (null) flags give false
  - `ApplyUserMarks` only turns marks on
- New `tests/MakeItOffline.Tests/Services/Import/TartubeImportServiceTests.cs`, using a temporary SQLite file like `ProfilesServiceTests` and an in-memory `TartubeExportData`:
  - a new video gets its marks
  - importing again with Skip duplicates adds marks
  - a mark turned off by the user after the import stays off when the export has no flag
  - the option turned off imports no marks
  - the counters are right
- `tests/MakeItOffline.Cli.Tests/Workflows.cs`: extend `WriteTartubeExportAsync` with optional flags (keep the current call working).
- `tests/MakeItOffline.Cli.Tests/LibraryTests.cs` (new `Import_*` test): import an export with one video of each flag, then check that the database has the marks and that the Favorites filter shows the favourite.
- `Tour.ImportAsync`: toggle the new checkbox.

### Fits
F1: the marks never touch `DownloadFolder` or file paths. F2. F8, F9.

### Risks
- Imports run over 100k videos. Use the existing batches, with no query per video. The existing-video branch already loads each video with `GetByUrlAsync`, so measure it and switch to a bulk lookup if import time grows by more than 10%.
- Other plans may also add `IsWaiting` or bookmark columns (parity C16). Agree the names before merging: `IsBookmarked`, `IsWaiting`.

---

## Story 1.8: Import Tartube folders ✅ Done

**Status: ✅ Done** on `feat/library-organize`, on top of plan 03 story 3.8. Notes from the implementation:
- Channels and playlists use `LibraryFolderId` from 3.8 instead of a new `FolderId`; `SchemaRepair` adds the columns and no EF migration is added (the snapshot is stale).
- Folder walking is in `Services/Import/TartubeFolderTree.cs` and `TartubeImportService.Folders.cs`; the system folder list is `ImportOptions.SystemFoldersToSkip`.
- R-I2 held: Tartube nests a channel's directory inside its folder's directory, so criterion 6 was built (`GetContainerFolder` and the `LibraryFolderRepair` nested-folder rule).
- Tartube's alternative download destination (`master_dbid` / `external_dir`) is still not imported.

**Size:** M. **Issues:** #15, #23. **Depends on:** 1.7 (same files; merge 1.7 first to avoid conflicts). **Labels:** `import`, `tartube`, `folders`

### Problem
"My channels were organised into Tartube folders such as 'Music' and 'Science'. After the import they are one flat list." Tartube folders, with the channels, playlists and videos inside them, are walked during the import and then thrown away.

### Acceptance criteria
1. Each Tartube container of `type: "folder"` becomes a `Folder` row. Nesting is kept through `ParentFolderId`, and Tartube's order is kept through `SortOrder`.
2. **System folders are skipped.** Tartube's own folders are virtual or hold copies, so they are not imported: All Videos, Bookmarks, Favourite Videos, Livestreams, Missing Videos, New Videos, Recent Videos, Waiting Videos and Temporary Videos. Extend `SystemFoldersToSkip`, and move it onto `ImportOptions`. "Unsorted Videos" and "Video Clips" hold real files. Import them as ordinary folders, so their videos keep a home. Flag any other `fixed_flag`/`priv_flag` folder in the log.
3. Add nullable `Channel.FolderId` and `Playlist.FolderId`, with foreign keys to `Folder` and `ON DELETE SET NULL`. `SchemaRepair` adds them; also add a migration. Channels and playlists inside a folder get its ID. Videos directly inside a folder (not in a channel) get `Video.FolderId`.
4. **Importing again adds nothing twice.** A folder is matched by its name and parent. Existing channels get `FolderId` only when it is empty; a folder the user chose later is never overwritten.
5. The wizard has "Import folders" (on by default), the preview shows "Folders: N", and the results table has a Folders row.
6. **Disk paths:** `GetContainerFolder` resolves nested Tartube folders (see risk R-I2).
   - When Tartube keeps a channel inside a folder under `<downloads>/<Folder>/<Channel>`, a new import stores that path.
   - For channels already imported with the flat path, `LibraryFolderRepair` gets one more rule. When the stored folder does not exist, and the nested one exists and holds the channel's videos, the stored folder becomes the nested one. The change is logged, and it happens only then.
   - A folder that exists is never changed. This keeps the v0.3.14 rule.
7. Showing the folders in the Library is **not** part of this story; that is #52 / parity C11. The import result says "N folders imported. They will appear in the Library's folder tree." Use this text only if that work has merged, and leave it out otherwise.

### Files
- `Services/Import/TartubeImportService.cs`: `CollectMediaObjects` also collects folders, with each item's nearest folder, and a new `ImportFoldersAsync` runs before channels. Use `TartubeIdMapping.AddFolderMapping` and `GetFolderId`.
- `Services/Import/TartubeDataMapper.cs`: add `MapFolder`; make `GetContainerFolder(source, downloads, parentChain)` aware of parent folders.
- `Models/Data/Channel.cs`, `Playlist.cs`, `Folder.cs` (add `Channels` and `Playlists` navigations), `Data/MakeItOfflineDbContext.cs`, and a new migration.
- `Data/LibraryFolderRepair.cs`: the nested-folder rule for paths that do not exist.
- `Data/Repositories/FolderRepository.cs`: add `FindByNameAsync(name, parentId)`.
- `ViewModels/ImportWizardViewModel.cs`, `Views/ImportWizardView.axaml`.

### Tests (write first)
- `TartubeImportServiceTests` (from 1.7):
  - nested folders keep their parent and order
  - system folders are skipped
  - "Unsorted Videos" is kept
  - a channel inside a folder gets `FolderId`
  - importing again creates no new folder and keeps a `FolderId` the user changed
  - the folder option turned off creates nothing
- `TartubeDataMapperTests`: `GetContainerFolder` gives the nested path for a channel inside a folder and the flat path at the top level.
- `tests/MakeItOffline.Tests/Data/LibraryFolderRepairTests.cs`:
  - a channel stored with a flat path that does not exist, whose nested folder exists, gets the nested folder
  - a flat path that exists is not changed
  - both missing changes nothing

  Use temporary folders only.
- `tests/MakeItOffline.Tests/Data/MisplacedVideoMoverTests.cs`: a video in a nested channel folder is not taken as misplaced.
- CLI: `Workflows.WriteTartubeExportAsync` takes an optional folder that wraps the channel. A `LibraryTests` test imports it and checks the database for a `Folder` row and the channel's `FolderId`. `Tour.ImportAsync`: toggle "Import folders".

### Fits
F1 (the main overlap: `GetContainerFolder`, `LibraryFolderRepair`, `TartubeLocator` data folder), F2, F8, F9.

### Risks
- **R-I2 (check before coding):** Tartube's `media.py` `GenericContainer.get_default_dir()` is believed to nest a child container's folder inside its parent folder's folder. If so, every channel inside a Tartube folder was imported with the wrong `DownloadFolder` (`<downloads>/<Channel>`). Since v0.3.13, new downloads for those channels go to a new flat folder rather than the existing one. Confirm this against the Tartube source, and against a **synthetic** export in a temporary directory, before writing criterion 6. If Tartube does not nest, drop criterion 6 and its repair tests.
- Tartube's "alternative download destination" (`master_dbid` / `external_dir`) is not in `TartubeMediaObject`. Log it as a follow-up issue; do not guess.
- `LibraryFolderRepair.PickLibraryRoot` chooses the folder that most channel folders sit in. Nested channel folders must not change that choice; add a test.
- #52's folder tree work may change `Folder`. Coordinate the `Channels` and `Playlists` navigations with that plan's owner.

---

## Check before every PR in this epic

- `dotnet build -c Release` with no warnings.
- `dotnet test`, including `CoverageTests.EveryControlOfEveryScreen_ShouldBeFound` and `EveryCommandWithoutAControl_ShouldBeRunnableByName`.
- No TODO comments (CLAUDE.md).
- CHANGELOG entry.
- Manual check in the running app, with a **scratch data folder** (`--data <temp>`), never the user's real library, database or download drives.
