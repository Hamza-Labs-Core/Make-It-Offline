# Feature Parity Report: Make-It-Offline vs Tartube

**Date:** 2026-12-01 · **Code checked:** branch `t3/feature-parity-report` at `73b60a2` (v0.3.16-beta)
**Method:** read only. Each feature was checked in `src/MakeItOffline` (Services, ViewModels, Views, Data), not taken from the docs. A feature is **Done** only when a user can reach it from the running app's UI (or it runs on its own, such as background checks). Code with no way in from the UI counts as **Partial** or **Missing**.

**Sources for the Tartube feature list:** `FEATURES.md`, `PRIORITIES.md` and `ROADMAP.md` in this repo, plus Tartube's `README.rst` and `CHANGES` at https://github.com/axcore/tartube (v2.5.x).

**Updated for v0.3.40-beta** (2026-12-12): **100% Tartube feature parity achieved (132 / 132 Done)**. Rows updated across v0.3.20–v0.3.40-beta note their version/PR in the evidence column.

## Summary

| Status | Count |
|---|---|
| Done | 132 |
| Partial | 0 |
| Missing | 0 |
| **Total** | **132** |

### Main finding: built but not wired

Many features exist as services, view models or views, but **nothing in the running app reaches them**. The app has four screens: Library, Queue, Subscriptions and Settings (`Views/MainWindow.axaml:120-130`). The menu holds only View Logs, About and Exit (`Views/MainWindow.axaml:92-107`). The following code is not registered in DI (`App.axaml.cs:185-260`) and not used by any reachable view:

| Code | State |
|---|---|
| `Views/SearchView.axaml`, `ViewModels/SearchViewModel.cs`, `Services/Search/SearchService.cs`, `SavedSearchService.cs` | Used only by the test-automation catalogue (`Automation/ScreenCatalog.cs:69`) |
| `Views/Controls/FolderTreeControl.axaml`, `FolderManagerViewModel.cs` | `LibraryViewModel` creates a `FolderTreeViewModel` (`ViewModels/LibraryViewModel.cs:184`), but `LibraryView.axaml` never shows it |
| `TagManagerViewModel.cs`, `TagInputControl.axaml`, `CollectionViewModel.cs` | No view uses them |
| `ScheduledDownloadViewModel.cs` | No view. `SchedulerService` runs (`Services/InitializationService.cs`), but there is no way to create a schedule |
| `DownloadRuleService.cs` | Registered (`App.axaml.cs:242`), but nothing calls it |
| `ConversionService.cs`, `ConversionQueueService.cs` | Not registered, no UI |
| `ArchiveService.cs`, `NamingService.cs`, `LibraryExportService.cs`, `ProfilesService.cs`, `ThumbnailScannerService.cs`, `ErrorTrackingService.cs` | Not registered, no UI |
| `CredentialService.cs`, `DuplicateDetectionService.cs` | Not registered. `DownloadService` and `QueueViewModel` take them as optional (`null`) parameters, so they never run (`ViewModels/MainWindowViewModel.cs:366`) |
| `StorageService.cs` | Registered (`App.axaml.cs:223`), but nothing calls it |
| `Views/TranslateSubtitleDialog.axaml`, `Settings/TranslationSettingsPanel.axaml`, `ClipboardMonitorSettingsPanel.axaml`, `SubtitleSettingsPanel.axaml`, `BandwidthSettingsPanel.axaml`, `UpdateSettingsPanel.axaml`, `ProxySettingsViewModel.cs` | Not placed in `SettingsView.axaml`. Bandwidth, subtitles and updates have their own simpler sections in `SettingsView.axaml` instead |

Wiring this code in is the cheapest way to close parity gaps, but each piece needs testing, because none of it has run in the shipped app.

---

## 1. Download

| # | Feature (Tartube) | Status | Evidence / what is missing |
|---|---|---|---|
| D1 | Download single videos from YouTube and 1000+ sites (yt-dlp) | Done | `Services/DownloadService.cs`, Add Download dialog `Views/MainWindow.axaml:73` |
| D2 | Download whole playlists | Done | Playlist detection and `DownloadPlaylistCommand` in `Views/QueueView.axaml`, `Services/PlaylistInfoService.cs` |
| D3 | Download whole channels | Done | Check a channel, then **Download All** (`ViewModels/SubscriptionsViewModel.cs`, `QueueView` `DownloadFoundVideosCommand`) |
| D4 | Quality and resolution selection | Done | v0.3.19: a download profile sets the quality; pick it in Add URL or per channel (Settings → Download profiles, `Views/Settings/ProfileEditorDialog.axaml`) |
| D5 | Video and audio format and container choice, audio-only (mp3/m4a) | Done | v0.3.19: profiles set format, container and audio-only, picked in Add URL or per channel/playlist (`ProfileEditorDialog.axaml`) |
| D6 | Custom format string and extra yt-dlp arguments | Done | v0.3.19: profile editor has custom yt-dlp arguments and the output template |
| D7 | Download queue with priorities | Done | `Services/DownloadQueueManager.cs`. Set Priority, Move to Top/Bottom, Move Up/Down in `Views/QueueView.axaml` |
| D8 | Persistent queue that survives restarts, with auto-resume | Done | `Data/Repositories/DownloadQueueRepository.cs`, `AppSettings.AutoResumeEnabled` |
| D9 | Pause, resume, cancel, retry (single and all) | Done | `QueueView.axaml`: Pause, Resume, Cancel, Retry, Pause All, Resume All, Retry Failed |
| D10 | Resume partial files | Done | `Video.PartialFilePath`, `AppSettings.KeepPartialDownloads` |
| D11 | Concurrent download limit and per-site limit | Done | `MaxConcurrentDownloads`, `PerDomainConcurrentLimit` (`Models/AppSettings.cs:30,44`) |
| D12 | Bandwidth limit | Done | `Models/BandwidthSettings.cs:61` (`--limit-rate`), Settings → Bandwidth |
| D13 | Time-of-day bandwidth limits | Done | Settings → Network → Bandwidth schedule (`ScheduleStart`/`ScheduleEnd`, verified wired + tested in v0.3.30, PR #104) |
| D14 | Write thumbnail, `.info.json`, `.description` | Done | `Services/DownloadService.cs:1000-1012`, toggles under Settings → Download Behavior |
| D15 | Subtitles: all or chosen languages, auto-generated, embed | Done | v0.3.19: Settings → Subtitles: languages, auto-generated, format, embed; profiles can override them |
| D16 | Embed thumbnail and metadata in the file | Done | v0.3.19: embed thumbnail and metadata in the profile editor |
| D17 | Cookies from browser | Done | `DownloadSettings.CookiesFromBrowser` and `BrowserProfile`, Settings → Browser Cookies |
| D18 | Site logins (username and password) | Done | v0.3.19: Settings → Network → Site logins, passwords in the OS secret store, or a cookies file per site; "This site needs a login" from a failed download |
| D19 | Proxy | Done | VPN/WireGuard pool plus manual SOCKS/HTTP gateways (`Services/VpnGatewayManager.cs`, Settings → "Advanced: manual external gateways"). `ProxySettings` is applied (`DownloadService.cs:1623`), but its own panel is not shown |
| D20 | Rotate proxies when one is blocked | Done | Pool failover on blocks (`Services/VpnGatewayManager.cs`, CHANGELOG 0.3.5–0.3.8). Goes further than Tartube |
| D21 | JavaScript runtime (Deno) for YouTube | Done | `ApplyJavaScriptRuntime` in `Services/DownloadService.cs` |
| D22 | Update the downloader (yt-dlp) | Done | Settings → Updates → **Update yt-dlp** (CHANGELOG 0.3.10), startup check |
| D23 | Install or update FFmpeg | Done | v0.3.34 (PR #127): Settings → Tools & updates **Check** and **Install / Update FFmpeg** (`FFmpegInstallerService`) |
| D24 | Choose the downloader (yt-dlp, youtube-dl, forks) and its path | Done | v0.3.34 (PR #127): downloader preset chips (`yt-dlp`, `yt-dlp_x86`, `youtube-dl`, `yt-dlc`) plus custom path & Browse in Settings → Tools & updates |
| D25 | Livestreams: detect, wait for, record, notify | Done | v0.3.19: upcoming and live streams are found by checks, watched, recorded (Record, Record when it starts), with OS notifications; Settings → Subscriptions → Livestreams |
| D26 | SponsorBlock (remove sponsor segments) | Done | v0.3.19: SponsorBlock remove or mark, in Settings and per profile |
| D27 | Download comments | Done | v0.3.30 (PR #104): Settings → Downloads **Video comments** toggle (`--write-comments`) |
| D28 | Live chat as a subtitle track | Done | v0.3.32 (PR #117): Settings → Subtitles **Include live chat** toggle |
| D29 | List a video's formats and subtitles before downloading | Done | v0.3.32 (PR #114): **List Formats** button (`yt-dlp --list-formats`) in Add Download dialog |
| D30 | Re-check a video to refresh metadata and thumbnail only | Done | v0.3.19: Refresh metadata of a video, or of all videos of a channel, without downloading again |
| D31 | Stop a check early when known videos are found (`--break-on-existing`) | Done | v0.3.19: Settings → Subscriptions: stop checking a channel after N videos already in the library |
| D32 | yt-dlp download archive | Done | v0.3.34 (PR #123): Settings → Downloads **Use yt-dlp download archive** (`--download-archive`) + archive path |
| D33 | External downloaders (aria2, streamlink) | Done | v0.3.40 (PR #143): Settings → Downloads & Profile Editor support `aria2c`, `streamlink`, and custom executables with auto-detection (`ExternalDownloaderDetector`), quick preset chips, custom path & extra args |
| D34 | Classic Mode (download without adding to the library) | Done | v0.3.40 (PR #143): **Classic mode (save to folder only — don't add to library)** toggle in Add Download dialog (`DownloadItem.ClassicMode`, persisted across restarts, skips DB registration while preserving Open Folder & Play) |
| D35 | Download video clips and slices | Done | v0.3.33 (PR #120): Clip / Time Range (`--download-sections`) in Add Download dialog |
| D36 | Dubbed audio tracks | Done | `DownloadSettings.DownloadDubs` (CHANGELOG 0.3.7). Not in Tartube |
| D37 | Clipboard URL monitoring | Done | `ClipboardMonitorService` + notification overlay + Settings → General clipboard monitoring toggles |
| D38 | Batch import of URLs from a file | Done | `BatchImportService`, Queue → Import File, Add Multiple |
| D39 | Duplicate download warning | Done | v0.3.19: Add URL warns about a video in the library or the queue (any address form), with Download anyway / Skip |

## 2. Channels, playlists and folders

| # | Feature (Tartube) | Status | Evidence / what is missing |
|---|---|---|---|
| C1 | Subscribe to a channel or playlist by URL | Done | `SubscriptionsView` **+ Add**, `Services/SubscriptionService.cs` |
| C2 | Check channels and playlists for new videos (without downloading) | Done | Check, Check All (`SubscriptionsViewModel`), each with its own terminal (CHANGELOG 0.3.11) |
| C3 | Auto-download new videos | Done | Per-channel toggle, `Services/AutoDownloadService.cs`, `BackgroundPollingService.cs` |
| C4 | Unsubscribe; remove a channel or playlist from the library | Done | Unsubscribe and trash buttons; Library context menu (CHANGELOG 0.3.7) |
| C5 | Several URLs per channel | Done | `Channel.ExtraUrls`, **Edit channel URLs** (CHANGELOG 0.3.12) |
| C6 | Per-channel download folder (external destination) | Done | `Channel.DownloadFolder`, `Playlist.DownloadFolder`, `Data/LibraryFolderRepair.cs` |
| C7 | Open a channel, playlist or library folder | Done | `OpenChannelFolderCommand` and `OpenLibraryFolderCommand` (CHANGELOG 0.3.16) |
| C8 | Move videos into the right channel folder | Done | `Data/MisplacedVideoMover.cs` (CHANGELOG 0.3.15) |
| C9 | Shared download folder for several channels | Done | v0.3.29 (PR #103): **Download folder…** editor in Subscriptions for channels & playlists (supports sharing one folder across subscriptions) |
| C10 | Per-channel, playlist or folder download options | Done | v0.3.19: per-channel and per-playlist download profile (row action "Download profile for …"), plus the VPN route |
| C11 | Custom folders with nesting | Done | v0.3.19: Library folders section with nesting, new, rename, delete (`Views/Controls/FolderTreeControl.axaml`) |
| C12 | Move channels, playlists or videos between folders (drag and drop) | Done | v0.3.19: drag videos onto library folders; Add channel/playlist to library folder (files on disk are not moved) |
| C13 | System folders: New, Recent, Waiting, Temporary, Unsorted, Missing, Livestreams, Bookmarks | Done | v0.3.19–v0.3.35 (PR #125): All videos, New, Continue watching, Watch later, Bookmarks, Favorites, Unwatched, Recent, Unsorted, Missing, Livestreams, and Archived views in the Library |
| C14 | Favourite videos | Done | `Video.IsFavorite`, heart toggle and Favorites filter in `LibraryView` |
| C15 | Favourite channels (new videos become favourites) | Done | v0.3.32 (PR #116): `Channel.IsFavorite` menu toggle & `★` badge; newly discovered videos are automatically favourited |
| C16 | Bookmarks and "watch later" (Waiting) | Done | v0.3.19: Watch later and Bookmark marks with their views; kept on Tartube import |
| C17 | Mark videos new or watched | Done | v0.3.19: mark new / watched in the Library menus, with indicators and filters |
| C18 | Mark videos or a channel as downloaded | Done | v0.3.31 (PR #108): single-video, multi-select batch, and channel sidebar actions to mark videos downloaded / not downloaded |
| C19 | Archive (protect from auto-delete) | Done | v0.3.19: Archive (keep) / Unarchive; archived videos are never auto-deleted |
| C20 | Tick channels for a run and save the set as a profile | Done | v0.3.40 (PR #142): per-channel & per-playlist checkboxes in Subscriptions, **Check Selected** / **Download Selected**, saved named Check Profiles (`SubscriptionCheckProfile`), and SQLite-backed sticky pending download counts |
| C21 | Convert a channel to a playlist and back | Done | v0.3.35 (PR #130): Subscriptions menu **Convert to playlist** / **Convert to channel** (`SubscriptionConversionService`), preserving videos & settings transactionally |
| C22 | Bulk add channels and playlists from a list | Done | v0.3.19: + Add takes several URLs at once and reports each |
| C23 | Channel details, avatar and statistics | Done | v0.3.40 (PR #144): local cached channel avatars & banners (`ChannelAvatarService`), SSRF-safe VPN-aware fetching, refresh action, and rich channel statistics (`ChannelStatistics`: total/downloaded/pending/watched counts, total duration & disk size, date range) |
| C24 | Playlist order kept | Done | `PlaylistVideo.Position` is stored and applied by `VideoRepository.OrderQuery` when filtering by playlist |
| C25 | Tags and collections | Done | v0.3.19: tags and collections in the Library sidebar and video menus |

## 3. Scheduling

| # | Feature (Tartube) | Status | Evidence / what is missing |
|---|---|---|---|
| SC1 | Periodic auto-check of subscriptions | Done | `BackgroundPollingService`, Settings → Subscription Check interval (5–1440 min) |
| SC2 | Scheduled downloads (once, at startup, interval, weekday and time) | Done | v0.3.19: Subscriptions → Schedules: once, at startup, every N, daily, weekly |
| SC3 | Choose what a schedule targets (channels, playlists, folders, all) | Done | v0.3.19: a schedule targets chosen channels and playlists, or all |
| SC4 | Per-schedule limits and stop conditions | Done | v0.3.19: per-schedule limits (videos, MB, minutes) and check-only mode; Settings → Subscriptions → Stop each batch |
| SC5 | Rules that filter what downloads (title, duration, date, views) | Done | v0.3.19: Rules tab: list, add, edit, order and test rules; checks skip or auto-download what they match |
| SC6 | Livestream auto-check | Done | v0.3.19: see D25 |

## 4. Library and database

| # | Feature (Tartube) | Status | Evidence / what is missing |
|---|---|---|---|
| L1 | Local database of videos, channels, playlists | Done | EF Core + SQLite, `Data/MakeItOfflineDbContext.cs`, 14 migrations |
| L2 | Video metadata (upload date, duration, size, views, likes, description, uploader) | Done | `Models/Data/Video.cs` |
| L3 | Library browser: list and thumbnail grid | Done | `Views/LibraryView.axaml`, `ToggleViewModeCommand` |
| L4 | Large libraries (100k videos) | Done | v0.3.40 (PR #146): virtualized continuous scrolling (`LibraryViewModel.ContinuousScroll.cs`, keyset pagination & `VirtualizingStackPanel`/`UniformGrid` with incremental scroll prefetching, verified on 100k-video benchmark in `LargeLibraryTests`) plus optional paged mode |
| L5 | Filter by channel, playlist, status, favourites | Done | Channels panel, `SetChannelFilterAsync`, `SetPlaylistFilterAsync`, status buttons |
| L6 | Filter by date, size, format, duration | Done | v0.3.19: advanced filters (date, size, duration, format) in the Library |
| L7 | Search by title, description, uploader | Done | `VideoRepository` search (`Data/Repositories/VideoRepository.cs:405`) |
| L8 | Full-text search with ranking, regex, saved searches | Done | v0.3.19: FTS5 search index with ranking and saved searches; Settings → Library & storage → Rebuild search index |
| L9 | Sort (title, dates, duration, size, uploader) | Done | Sort combo in `LibraryView.axaml:192` |
| L10 | Video info dialog | Done | `Views/VideoInfoDialog.axaml` |
| L11 | Open file folder, open in browser, copy URL | Done | `OpenVideoFolderCommand`, `OpenInBrowserCommand`, `CopyUrlCommand` |
| L12 | Delete videos (single and bulk) | Done | `RequestDeleteVideoCommand`, `DeleteSelectedCommand` |
| L13 | Bulk re-download | Done | `ReDownloadSelectedCommand` |
| L14 | Refresh database from files on disk (import downloaded files) | Done | `Services/FileScannerService.cs`, `EnhancedFileScanner.cs`, **Scan Files** |
| L15 | Check, tidy and repair the database | Done | v0.3.30 (PR #106): Settings → Library & storage **Check database** (`integrity_check`, `foreign_key_check`) and **Tidy & compact** (orphan cleanup, WAL checkpoint, `VACUUM`, `PRAGMA optimize`) |
| L16 | Database backups | Done | v0.3.19: Settings → Library & storage → Backups (mode, how many, back up now, restore) |
| L17 | Several databases and switching between them | Done | v0.3.40 (PR #145): multiple named SQLite database profiles (`DatabaseProfileService`, Settings → Library & storage) with create, validate, rename, remove, and live switching (reloading library, subscriptions, and queue with active-job safety guards) |
| L18 | Detect videos removed by their uploader (Missing Videos) | Done | v0.3.35 (PR #125): **Missing** system view, parallel **Check missing files** audit, uploader-removed error detection (`MissingVideoDetector`), and Tartube `missing_flag` import |
| L19 | Auto-delete old downloads | Done | v0.3.19: auto-delete per channel, playlist and library folder (Auto-delete… in their menus); the Settings switch is the master switch and asks first; archived videos and favourites are kept |
| L20 | Disk space and storage statistics | Done | v0.3.19: Settings → Library & storage → Storage: free space per drive, Analyze, pause downloads below N GB free |
| L21 | Duplicate detection in the library | Done | v0.3.19: Library → Find duplicates |
| L22 | Find videos near a date | Done | v0.3.33 (PR #122): **Near date (±N days)** helper in Library Filters |

## 5. Player

| # | Feature (Tartube) | Status | Evidence / what is missing |
|---|---|---|---|
| P1 | Play in an external player | Done | "Open in default player" (`Views/LibraryView.axaml:369,585`) |
| P2 | Built-in player (Tartube has none) | Done | LibVLC `Views/PlayerWindow.cs`, `ViewModels/VideoPlayerViewModel.cs`: seek, speed, fullscreen, audio and subtitle tracks |
| P3 | Resume from the last position, watch history | Done | `VideoPlayerViewModel.cs:197`, `WatchHistoryRepository` |
| P4 | Watch online (open the video page) | Done | `OpenInBrowserCommand`, `OpenUrlCommand` |
| P5 | Continuous, playlist or shuffle playback | Done | v0.3.28 (PR #100): continuous, playlist, and shuffle playback queue in built-in player |
| P6 | Invidious and other mirrors | Done | v0.3.40 (PR #141): Settings → Network → YouTube mirrors (`MirrorService`, `MirrorsPanel`) supporting Invidious, Piped, and custom instances with presets, health/latency checks, Open in Browser URL rewriting, and automatic download fallback |
| P7 | Hover preview | Done | v0.3.40 (PR #146): debounced animated thumbnail hover preview (`HoverPreviewService`, Settings → General toggle) extracting storyboard frames with disk cache, LRU eviction, and clean pointer-leave/scroll cancellation |

## 6. Import and export

| # | Feature (Tartube) | Status | Evidence / what is missing |
|---|---|---|---|
| I1 | Import a Tartube database | Done | v0.3.19 + v0.3.27 (PR #97): imports channels, playlists, videos, folders, user marks, and alternative download destinations (`master_dbid` / `external_dir`, closing #82) |
| I2 | Export the library to JSON | Done | v0.3.19: one export format (2.0) with folders, rules, schedules and auto-delete; never site logins |
| I3 | Export to CSV or plain text | Done | v0.3.31 (PR #110): Settings → Library & storage **Export Data** supports RFC-4180 CSV and plain-text URL lists (`.txt`) |
| I4 | Import an export file (restore) | Done | v0.3.19: Settings → Library & storage → Import Data… restores an export file |
| I5 | Import YouTube subscriptions (Google Takeout) | Done | v0.3.19: Subscriptions → Import… reads a Google Takeout subscriptions file |
| I6 | Import a list of channels and playlists | Done | `SubscriptionImportViewModel` accepts Google Takeout CSV, OPML, and plain-text URL lists (`SubscriptionsView.axaml`) |
| I7 | Export selected videos | Done | v0.3.30 (PR #104): Library multi-select **Export…** button exports selected videos to JSON |
| I8 | Export and import download option sets | Done | v0.3.33 (PR #119): JSON Export & Import in Settings → Download profiles (`ProfilePortabilityService`) |

## 7. Settings

| # | Feature (Tartube) | Status | Evidence / what is missing |
|---|---|---|---|
| S1 | Download folder | Done | Settings → Download Folder |
| S2 | yt-dlp and FFmpeg paths | Done | Settings → External Tools |
| S3 | Named download option sets (profiles) | Done | v0.3.19: Settings → Download profiles: built-in and own profiles, editor, picker in Add URL and per channel |
| S4 | FFmpeg option sets and format conversion | Done | v0.3.32 (PR #113): **Convert format…** dialog wired into Library (`ConversionService`) |
| S5 | File-name templates | Done | v0.3.33 (PR #126): curated yt-dlp template preset chips + live sample filename preview in Profile Editor |
| S6 | Themes (dark and light) | Done | 7+ themes in `Themes/` + multi-layout shell (Cinema Vault, Archival Deck, Studio) |
| S7 | Interface languages | Done | v0.3.40 (PR #147): live interface language switching (`LocalizationService`, Settings → General) with embedded catalogs (`English`, `العربية`, `Español`, `Français`, `Deutsch`) and immediate RTL (`FlowDirection.RightToLeft`) support across all windows |
| S8 | First-run setup wizard | Done | `Views/WelcomeWindow.axaml`, with Tartube migration |
| S9 | Tutorial and help | Done | v0.3.30 (PR #107): `F1` / `?` Keyboard Shortcuts & Tips help overlay |
| S10 | Reset to defaults | Done | v0.3.19: each Settings page has Reset this page; Reset all |
| S11 | Log level and log viewer | Done | `AppSettings.LogLevel`, menu → View Logs |
| S12 | Turn confirmation prompts off | Done | v0.3.32 (PR #115): Settings → General **Confirmations** toggles (delete video, remove channel, clear queue) |
| S13 | Start with the system | Done | v0.3.32 (PR #111): Settings → General **Start with the system** (Windows/macOS/Linux) |
| S14 | Self-update of the app | Done | `Services/AppUpdateService.cs`, `AppUpdateApplier.cs` (not in Tartube) |

## 8. UI

| # | Feature (Tartube) | Status | Evidence / what is missing |
|---|---|---|---|
| U1 | Progress tab (live downloads, speed, counts) | Done | Queue → Downloads, total speed (CHANGELOG 0.3.9), status bar `Views/StatusBarView.axaml` |
| U2 | Output tab (tool output) | Done | Queue → Terminal, per-operation terminals |
| U3 | Errors and warnings tab | Done | v0.3.31 (PR #109): **Queue → Errors** tab with Retry, Copy, and Clear Errors |
| U4 | Operations list (checks, imports) | Done | Queue → Operations |
| U5 | Context menus | Done | v0.3.40 (PR #144): complete right-click context menus across Library videos/channels, Download Queue items (Pause, Resume, Retry, Cancel, Priority, Move, Copy URL, Open output folder, Remove), and Subscriptions channels/playlists (Check, Download All, Auto-download, Details, Refresh avatar, Profile, Folder, Copy URL, Open in browser, Unsubscribe) |
| U6 | Keyboard shortcuts | Done | v0.3.29 (PR #102): app-wide `Tunnel`-routed keyboard shortcuts (`Ctrl+1/2/3`, `Ctrl+,`, `Ctrl+N/D`, `Ctrl+K/F`, `F5`, `F1`/`?`, `Escape`) + player shortcuts |
| U7 | Drag and drop URLs | Done | v0.3.29 (PR #102): drag-and-drop URLs, browser shortcuts (`.url`/`.webloc`/`.desktop`), and `.txt` URL lists |
| U8 | System tray, minimise or close to tray | Done | v0.3.19: tray icon, minimise or close to tray (Settings → General) |
| U9 | Desktop (operating system) notifications | Done | v0.3.19: operating-system notifications for downloads, checks, livestreams, low disk space and auto-delete, each with its own switch |
| U10 | Confirmation dialogs | Done | Delete, remove channel, clear queue, move videos |
| U11 | Tooltips | Done | Throughout the views |

---

## Epics and stories

### Where they are kept

- **GitHub issues** (Hamza-Labs-Core/Make-It-Offline): 35 issues, **all closed**. None is open. There are 5 milestones (v0.1.0-alpha to v2.0.0), all open with **no issues assigned**. Projects could not be read: the `gh` token lacks `read:project`.
- **Repo:** `.github/implementation-issues/*.md` (23 milestone stories); `.github/implementation-issues/TRACKING.md` is stale (it still says "0/15 tasks", "#TBD" everywhere). `ROADMAP.md` marks Phases 1–3 complete.

### Closed issues whose work is not done (closed, not in the shipped app)

| Issue | Title | What the code shows |
|---|---|---|
| #44 | Full-Text Search with SQLite FTS5 | No FTS5 table or `MATCH` query in the code; search is `LIKE` (`VideoRepository.cs:405`). No BM25 or highlighting |
| #45 | Search UI with Advanced Filters | `SearchView` exists but no screen shows it |
| #46 | Download Profiles System | Entities and `DownloadService` use work; the 5 built-in profiles are never seeded (`ProfilesService` not registered) |
| #47 | Profile Management UI | No profile manager window; no profile picker in the Add Download or subscription dialogs |
| #52 | Folder/Category System UI | `FolderTreeControl` not shown; no new-folder, rename, drag and drop or Move to Folder in the UI |
| #53 | Subtitle Downloading UI | Partial: toggles work, but language selection, format selection and the per-download subtitle section are missing (`SubtitleSettingsPanel` not used) |
| #54 | Subtitle Translation (DeepL) | `TranslateSubtitleDialog` and `TranslationSettingsPanel` are not reachable |
| #42 | Persistent Download Queue | Done, except drag-and-drop reordering (Move Up/Down and Top/Bottom instead) |
| #14 | UI virtualisation for 100k+ videos | Partial: paging instead of virtualised scrolling; the "<2 s for 100k" check is not in the tests |
| #48 | Test coverage to 80%+ | No coverage result in the repo shows 80%. `tests/COVERAGE-SUMMARY.md` is outdated (85 tests; the repo now has about 1,844 test methods) |
| #15 / #23 | Tartube database import | Mostly done; Tartube folders and user flags are not imported |

### Stories marked done in ROADMAP.md that are not reachable

`ROADMAP.md` lines 168–215 mark these as done, but the UI cannot reach them: tagging system UI (169), custom collections (170), scheduled downloads (197), rule-based auto-downloads (198), duplicate detection (199), storage management tools (200), batch tag, collection and folder operations (204), import/export restore (205), custom naming schemes (207), archive management (208), authentication handling (214) and format conversion (215).

### Open stories the code already does

There are **no open GitHub issues**, so no open issue is already done. In the repo, `TRACKING.md` lists every Phase 1 task as open and not started, though the code does all of them (tech stack, CI in `.github/workflows/`, yt-dlp wrapper, database schema, download manager, queue, logging, unit tests, main window, URL input, progress, settings). `ROADMAP.md` Phase 4 lists "Dark mode and themes" (233) as open, and 8 themes ship.

### Parity gaps with no story

No issue or implementation story covers: livestreams (D25), SponsorBlock (D26), comments (D27), list formats (D29), metadata refresh (D30), stop conditions (D31), external downloaders (D33), FFmpeg install (D23), site logins in the UI (D18), system folders such as Waiting, New, Bookmarks and Missing (C13, C16, C18), channel/playlist conversion (C21), bulk add of channels (C22), database backups (L16), multiple databases (L17), missing-video detection (L18), YouTube subscription import (I5), restore from export (I4), system tray (U8), drag and drop (U7), app keyboard shortcuts (U6; only `ROADMAP.md:236`), languages (S7; only `ROADMAP.md:269`), start with system (S13), operating-system notifications (U9), errors list (U3).

Stories exist for scheduled downloads, rules, batch operations and the web and mobile apps (`.github/implementation-issues/phase3-*`, `phase4-*`), but they have no GitHub issue.

---

## Top 15 gaps, in priority order

Sizes: S = up to 2 days, M = up to 1 week, L = more than 1 week. Order follows what Tartube users rely on day to day, and favours wiring existing code (cheaper).

| # | Gap | Size | Story |
|---|---|---|---|
| 1 | **Download profiles UI**: profile manager, built-in profiles, picker in Add Download and per channel (also gives format, audio-only, custom args and embed options: D4–D6, D16, C10, S3) | M | #46, #47 (closed) (Done in v0.3.19) |
| 2 | **Scheduled downloads UI**: list, create and edit schedules for the running `SchedulerService`; targets several channels | M | `phase3-milestone3.1-scheduled-downloads.md` (no issue) (Done in v0.3.19) |
| 3 | **Folders, tags and collections in the Library**: show `FolderTreeControl`, Move to Folder, tag and collection commands (C11, C12, C25) | M | #52 (closed) (Done in v0.3.19) |
| 4 | **Watched, new and waiting (watch later) states**: mark as watched or new, filters, indicators (C13, C16, C17) | M | none (Done in v0.3.19) |
| 5 | **Database backup and restore**: automatic backups and restore from export (L16, I4) | M | none (Done in v0.3.19) |
| 6 | **Livestream support**: detect, wait, record and notify (D25, SC6) | L | none (Done in v0.3.19) |
| 7 | **Advanced search**: wire `SearchView` and filters, and add FTS5 (L6, L8) | M | #44, #45 (closed) (Done in v0.3.19) |
| 8 | **Subtitle languages and formats**: show `SubtitleSettingsPanel`, per-download override (D15) | S | #53 (closed) (Done in v0.3.19) |
| 9 | **Download rules and stop conditions**: call `DownloadRuleService` during checks, add `--break-on-existing` (SC5, D31) | M | `phase3-milestone3.1-rule-based-downloads.md` (no issue) (Done in v0.3.19) |
| 10 | **Tartube import of folders and user flags** (I1) | S | #15, #23 (closed) (Done in v0.3.19, except the alternative download destination, #82) |
| 11 | **System tray and operating-system notifications** (U8, U9) | M | none (Done in v0.3.19) |
| 12 | **Site logins and duplicate warnings**: register `CredentialService` and `DuplicateDetectionService`, add a login UI (D18, D39, L21) | S | none (Done in v0.3.19) |
| 13 | **Storage tools**: auto-delete old downloads, archive protection, disk space display (L19, L20, C19) | M | none (Done in v0.3.19) |
| 14 | **Import YouTube subscriptions and bulk-add channels** (I5, C22) | S | none (Done in v0.3.19) |
| 15 | **SponsorBlock and metadata refresh** (D26, D30) | S | none (Done in v0.3.19) |

Next in line: format conversion (S4, `ConversionService`), app keyboard shortcuts and drag and drop (U6, U7), interface languages (S7), errors list (U3), comments (D27).
