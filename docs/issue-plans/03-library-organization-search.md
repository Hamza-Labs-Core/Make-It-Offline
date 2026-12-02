# Issue plan 03: Library organisation, search and watch states

**Date:** 2026-12-01 · **Code read:** `release/v0.3.16-beta` at `73b60a2` (same as this branch)
**Source:** `docs/feature-parity-report.md`, gaps #3 (folders, tags, collections), #4 (watched, new, waiting) and #7 (advanced search). Parity rows C11, C12, C13, C16, C17, C25, L6, L8.
**Related closed issues that are not done:** #52 (Folder/Category System UI), #44 (Full-Text Search with SQLite FTS5), #45 (Search UI with Advanced Filters). Also touches #15 / #23 (Tartube import) and #14 (100k-video library).

Each story below is one PR and can be pasted into a GitHub issue as is.

**Progress:** ✅ 3.1, 3.2, 3.3 and 3.13 are done (branch `feat/library-folders`, built on `release/v0.3.16-beta`). ✅ 3.4, 3.5, 3.6, 3.7 and 3.8 are done (branch `feat/library-organize`). ✅ 3.14, 3.15, 3.16 and 3.17 are done (branch `feat/library-flags`, with plan 01 story 1.7). ✅ 3.9, 3.10, 3.11 and 3.12 are done (branch `feat/library-search`). See "Done" notes under each of them for where the code differs from the plan.

---

## What is already built (and what is missing)

| Area | Built | Not wired / broken |
|---|---|---|
| Folders | `Models/Data/Folder.cs` (nested, colour, icon, sort order), `Video.FolderId`, `Data/Repositories/FolderRepository.cs` (CRUD, move, descendants, counts, sizes, delete-with-move), `ViewModels/FolderTreeViewModel.cs`, `FolderViewModel.cs`, `FolderManagerViewModel.cs`, `Views/Controls/FolderTreeControl.axaml`. `IFolderRepository` is registered (`App.axaml.cs:201`). `BatchOperationService.MoveToFolderAsync` only changes `Video.FolderId` (no file moves) | `LibraryViewModel` builds a `FolderTreeViewModel` with its own `FolderRepository` (`LibraryViewModel.cs:183`) but `LibraryView.axaml` never shows it. `MoveToFolderCommand` (`LibraryViewModel.cs:1209`) is not bound. `RenameFolderAsync` saves the model but there is no way to type a new name. `FolderManagerViewModel` has no view. The tree is only reachable as the hidden `folders` screen (`Automation/ScreenCatalog.cs:71`) |
| Tags | `Tag`, `VideoTag` join, `TagRepository`, `TagSelectionViewModel`, `TagViewModel`, `TagManagerViewModel`, `TagInputControl`, `TagChipControl`. `ITagRepository` registered | `LibraryViewModel.AllTags` / `FilteredTags` are never loaded; `ManageTagsCommand` only logs (`LibraryViewModel.cs:1002`); `AddTagsCommand` is not bound; `TagManagerViewModel` has no view; `TagInputControl` is only the hidden `tags` screen |
| Collections | `Collection`, `CollectionVideo` join, `CollectionRepository` (CRUD, add/remove, paged videos, count), `CollectionViewModel`. `ICollectionRepository` registered | No view; `AddToCollectionCommand` not bound |
| Search | `Services/Search/SearchService.cs` (FTS5 `MATCH` + `bm25`, highlight, suggestions, saved searches, history), `SearchQueryParser.cs` (phrases, `field:value`, `NOT`), `SavedSearchService.cs` (DB table `SavedSearches`), `SearchViewModel.cs` + `Views/SearchView.axaml` (filters for status, uploader, duration, size, dates, tags, quality, format) | **No `videos_fts` table exists in production.** Only the tests create it (`tests/MakeItOffline.Tests/Services/SearchServiceTests.cs:41`, `Performance/SearchPerformanceBenchmarks.cs:46`), so in the app every `SearchService` call logs a warning and falls back to `LIKE`. `SearchService` loads all matches into memory (`LIMIT 1000`, then filters `Duration` in memory). `SearchViewModel.SearchAsync` never searches: it only writes "Searching with N active filters" (`SearchViewModel.cs:253`). The Library search box does not use `SearchService` at all: it uses `ToLower().Contains` in `VideoRepository.SearchPagedAsync` (`VideoRepository.cs:405`) and `LibraryViewModel.BuildFilteredQuery` (`:503`), a full table scan. `SavedSearchService` keeps one long-lived `DbContext` |
| Watched | `WatchHistory` (one row per video, `IsWatched`, `PercentComplete`, `LastWatchedAt`, indexes), `WatchHistoryRepository.SetWatchedAsync`; the player marks a video watched at 90 % and has Mark watched / unwatched (`VideoPlayerViewModel.cs:331-345, 472`) | The Library shows no watched state, no progress, no filter, no "mark as" action. `WatchHistoryRepository` takes a scoped `DbContext`, while the Library uses `IDbContextFactory` |
| New, watch later, bookmarks | Nothing in the model. Tartube's `NewFlag`, `WaitingFlag`, `BookmarkFlag`, `FavFlag`, `ArchiveFlag` are parsed (`Models/Import/TartubeModels.cs:105-120`) | Not stored. `WaitingFlag` is mapped to `Status = Queued` (`TartubeDataMapper.cs:318`), which is wrong: in Tartube it means "watch later", not "download" |

## Decisions that apply to every story

1. **Schema changes go through the model plus `SchemaRepair`, not a new EF migration.** `Migrations/MakeItOfflineDbContextModelSnapshot.cs` is stale: it has no `Channel.DownloadFolder`, `Channel.ExtraUrls` or `VpnServers`, which v0.3.6–v0.3.12 added through `Data/SchemaRepair.cs`. Running `dotnet ef migrations add` now would generate a migration that re-adds those and fails with "duplicate column" on every existing database. So:
   - New columns: add the property to the entity. `SchemaRepair.AddMissingPartsAsync` adds it on start (`NOT NULL DEFAULT 0` for `bool`).
   - New tables with no data: let `SchemaRepair` create them with their indexes.
   - **Indexes on existing tables, the FTS5 table and triggers:** `SchemaRepair` deliberately skips them (`SchemaRepair.cs:54`). Add one new idempotent class, `Data/LibraryIndexSetup.cs`, called from `DatabaseService.InitializeAsync` right after `SchemaRepair` (`Services/DatabaseService.cs:50`). It runs only `CREATE INDEX IF NOT EXISTS`, `CREATE VIRTUAL TABLE IF NOT EXISTS` and `CREATE TRIGGER IF NOT EXISTS`. Story 3.1 creates it; later stories add statements to it.
   - Every schema story has an **upgrade test**: build a database the way an existing install has it (`MigrateAsync` on a temp file, then drop the new column/table), run `DatabaseService.InitializeAsync` twice, check the new parts exist and the data is kept. Model this on `tests/MakeItOffline.Tests/Data/SchemaRepairTests.cs`.
   - Regenerating the snapshot is a separate clean-up, out of scope here.
2. **"Library folders" are not disk folders.** The app already has real folders: `Channel.DownloadFolder`, `Playlist.DownloadFolder`, `LibraryFolderRepair`, `TartubeLocator`, `VideoRepository.GetChannelFolderAsync`, `DownloadService.OrganizeOutputPath`, `MisplacedVideoMover`, and the **Open folder** buttons in Subscriptions and the Library. To keep them apart:
   - The UI calls the virtual ones **library folders** ("New library folder", "Add to library folder", section header "Library folders"), with the tooltip "Groups videos inside Make-It-Offline. Files on disk are not moved."
   - Code keeps the `Folder` entity and `Video.FolderId`, but new members say `LibraryFolder` (for example `Channel.LibraryFolderId`, never `Channel.Folder`).
   - Nothing in this epic reads or writes `DownloadFolder`, `FilePath`, `ThumbnailFilePath`, `InfoJsonPath` or `SubtitleFiles`, or touches the file system. Story 3.3 adds a guard test for this.
3. **One filter object for the Library.** Today filters live as loose properties in `LibraryViewModel` and choosing a channel clears status and search (`ClearStatusAndSearch`, `LibraryViewModel.cs:342`). Story 3.1 moves them into a `LibraryFilter` record that `VideoRepository` turns into one `IQueryable<Video>`, so folder, tag, collection, watch state and search combine with channel and playlist. Navigating from Subscriptions (`NavigateToChannelVideos` / `NavigateToPlaylistVideos`) keeps clearing the other filters, as now.
4. **Watched stays in `WatchHistory`.** The player already writes it. The Library reads it with an `EXISTS` subquery on the unique `WatchHistories.VideoId` index. New, watch later and bookmark are columns on `Video`, following the `IsFavorite` + `FavoriteChangedAt` pattern.
5. **Labels the CLI tests use do not change:** `Search videos...`, `Show`, `Sort by`, `Per page`, `toggle:Select`, `#VideoListBox`, `item:Seeded channel`, `button:All Videos`, "Remove from library". New filters are added to the `Show` combo as new items, so `set Show <name>` keeps working.
6. **Logging:** every new command logs entry and outcome through `LoggerService.ForContext<T>()`, with ids and counts, never file contents. Index setup logs how long it took and how many rows it indexed.
7. **Error display:** where a story shows a failure (index rebuild, bulk action), use the shared `LogActions` control (Copy / Copy log / Open log folder) and `AppLog`. They are not on `release/v0.3.16-beta` yet (they exist in unmerged work). If they have merged when the story starts, use them; if not, show the message in the existing toast (`INotificationService`) and do not write a second copy of that control.

## Test approach for every story

- **TDD:** write the failing tests first.
- **Unit tests** in `tests/MakeItOffline.Tests` (xUnit, FluentAssertions, SQLite temp files as in `Data/VideoRepositoryTests.cs`). Never touch `%LOCALAPPDATA%\Make-It-Offline` or the user's database.
- **CLI tests** in `tests/MakeItOffline.Cli.Tests` for everything on screen, driven by `AppFixture` (seeded with 40 videos, "Seeded channel"). Put them in `LibraryTests.cs` unless stated.
- **Coverage:** `CoverageTests.EveryControlOfEveryScreen_ShouldBeFound` fails for any new control that `Tour.cs` or a test does not reach. Each story extends `Tour.LibraryAsync` (or `DialogsAsync` for new dialogs) for its new controls. When a hidden screen in `ScreenCatalog` is replaced by a real place in the Library, remove its entry and its `Tour.HiddenScreensAsync` steps in the same PR, and move its `HiddenScreenTests` test into `LibraryTests`.
- `EveryCommandWithoutAControl_ShouldBeRunnableByName` must keep passing: commands bound in XAML are no longer "without a control".
- Performance tests in `tests/MakeItOffline.Tests/Performance` do **not** run in CI (`.github/workflows/build.yml:38`, `pr.yml:46` exclude them). Story 3.9 adds a CI-safe check that does not rely on timing.

---

# Epic: Organise, find and track videos in the Library

**Problem:** Tartube users organise large libraries with folders, find videos with search, and keep track of what they have watched or want to watch. In Make-It-Offline the code for folders, tags, collections and advanced search exists, but the Library cannot reach it; search is a slow full scan; and the Library has no watched, new, watch-later or bookmark state. Issues #52, #44 and #45 were closed without this work reaching the app.

**Goal:** From the Library a user can (1) group videos and channels into nested library folders, tag them and put them in collections, (2) search 100k videos in under 100 ms with ranking, phrases, field filters, advanced filters and saved searches, and (3) see and filter new, unwatched, watched, watch-later and bookmarked videos in system views like Tartube's.

**Out of scope:** Tartube folder import (gap #10, separate plan; story 3.8 makes it possible), Missing / Livestreams / Temporary system folders (need L18, D25, D34), drag-and-drop reordering of the queue, mobile and web.

**Stories (one PR each):**

| # | Story | Size | Depends on | Links |
|---|---|---|---|---|
| 3.1 ✅ | Combine Library filters, add `LibraryIndexSetup` | S | none | groundwork for #52, #45 |
| 3.2 ✅ | Library folders in the Library sidebar | M | 3.1 | #52 |
| 3.3 ✅ | Add videos to a library folder | S | 3.2 | #52 |
| 3.4 ✅ | Drag videos onto a library folder | M | 3.3 | #52, U7 |
| 3.5 ✅ | Tag videos | S | 3.1 | C25 |
| 3.6 ✅ | Filter by tag and manage tags | S | 3.5 | C25 |
| 3.7 ✅ | Collections | M | 3.1 | C25 |
| 3.8 ✅ | Channels and playlists in library folders | M | 3.2 | C11, enables #15/#23 folder import |
| 3.9 ✅ | Full-text search index (FTS5) | M | 3.1 | #44 |
| 3.10 ✅ | Library search uses the index, with ranking and syntax | S | 3.9 | #44 |
| 3.11 ✅ | Advanced filters in the Library | M | 3.1, 3.10 | #45 |
| 3.12 ✅ | Saved searches in the Library | S | 3.11 | #45 |
| 3.13 ✅ | Watched and unwatched in the Library | S | 3.1 | C17 |
| 3.14 ✅ | New videos | M | 3.13 | C13, C17 |
| 3.15 ✅ | Watch later and bookmarks | S | 3.13 | C13, C16 |
| 3.16 ✅ | System views in the sidebar | S | 3.14, 3.15 (3.2 for layout) | C13 |
| 3.17 ✅ | Keep Tartube's new, watch-later, bookmark, favourite and archive flags on import | S | 3.14, 3.15 | #15, #23, I1 |

Three tracks can run in parallel after 3.1: organisation (3.2–3.8), search (3.9–3.12), states (3.13–3.17). They all edit `LibraryView.axaml` and `LibraryViewModel.cs`, so merge in story order within a track and rebase often. Total: roughly 9 S + 5 M ≈ 6–8 weeks for one developer.

---

## 3.1 Combine Library filters, and add `LibraryIndexSetup` — S ✅ Done

> **Done:** `Models/LibraryFilter.cs` (with `WatchStateFilter`), `IVideoRepository.GetPageAsync` / `CountAsync` and `VideoRepository.QueryAsync` (one path for every filter; tag and collection slots already filter). Channel, playlist and library folder exclude each other; `Show` and search combine with all of them. Counts do not use `VideoCacheService`, so they are always right. `Data/LibraryIndexSetup.cs` runs after `SchemaRepair` and adds `IX_Videos_FolderId`, `IX_Folders_ParentFolderId` and `IX_WatchHistories_VideoId` where missing (a failed index is logged and skipped). `SearchPagedAsync` / `GetSearchCountAsync` are kept for `SearchViewModel` and the player screen until 3.10.

**Problem:** When I pick a channel in the Library, my status filter and search are cleared, and I cannot combine "this channel" with "failed" or with a search. Every new way of filtering (folders, tags, watched) would make this worse.

**Acceptance criteria**
- A `LibraryFilter` record holds: channel, playlist, `Show` choice (status or favourites), search text, and empty slots for library folder, tag, collection and watch state that later stories fill.
- Picking a channel or playlist in the Library sidebar keeps the `Show` choice and search text; the "All Videos" button clears only the channel/playlist.
- Opening a channel or playlist from Subscriptions still shows all of its videos (other filters cleared), as today.
- The video count, paging (`Per page`), sorting and playlist order (`PlaylistVideo.Position`) work for every combination.
- `Data/LibraryIndexSetup.cs` exists, runs after `SchemaRepair` on start, is idempotent, and logs what it created. In this story it creates nothing new except a log line (or the first index another story needs, if merged together).
- No visible change apart from filters combining.

**Files**
- New `Models/LibraryFilter.cs`.
- `Data/Repositories/IVideoRepository.cs`, `VideoRepository.cs`: add `IQueryable<Video> Query(MakeItOfflineDbContext, LibraryFilter)`, `GetPageAsync(LibraryFilter, sort, page)` and `CountAsync(LibraryFilter)`. Move the body of `LibraryViewModel.BuildFilteredQuery` (`:465`) here. Reuse `VideoRepository.ApplySorting`.
- `ViewModels/LibraryViewModel.cs`: `LoadPageAsync` (`:374`) uses one path instead of three (`HasCombinedFilter`, search, plain). Keep `ClearStatusAndSearch` only for the Subscriptions navigation.
- New `Data/LibraryIndexSetup.cs`; `Services/DatabaseService.cs:50` calls it.

**Tests (first)**
- Unit: `Data/VideoRepositoryFilterTests.cs`: each filter alone and channel + status + search together; count equals rows; playlist order kept.
- Unit: `ViewModels/LibraryViewModelTests.cs`: choosing a channel keeps `StatusFilter` and `SearchQuery`; the Subscriptions navigation clears them.
- Unit: `Data/LibraryIndexSetupTests.cs`: runs twice on a temp database without error.
- CLI: `LibraryTests.ChannelAndShow_ShouldCombine`: `set Show Failed`, `click item:Seeded channel`, rows are only failed videos of that channel.
- Existing `LibraryTests` and `SubscriptionTests` pass unchanged.

**Risks:** The cached counts in `VideoCacheService` are keyed by status only (`GetCountCacheKey`); key them by the whole filter or bypass the cache when more than status is set, or counts will be wrong. No schema change.

---

## 3.2 Library folders in the Library sidebar — M (#52) ✅ Done

> **Done:** an `Expander` "Library folders" under Channels (tooltip "Groups videos inside Make-It-Offline. Files on disk are not moved.") with an **Include subfolders** check box and the tree (counts include subfolders; at most 260 px high so the channel list keeps its space, instead of a splitter). The name dialog and the delete question are overlays inside the Library (`#LibraryFolderDialog`, `#DeleteLibraryFolderDialog`), like the other Library questions, bound to `FolderTreeViewModel.FolderEditor` (a `FolderManagerViewModel`) and `FolderPendingDelete`. Renames refuse duplicate sibling names and moving a folder into its own subfolder. Open/closed folders are saved one at a time (`IFolderRepository.SetExpandedAsync`). The folder tree's search box was removed (it never showed results). The hidden `folders` screen is gone.

**Problem:** I want to group videos into my own folders, nested like Tartube's, and browse one folder at a time. The folder tree exists but the Library does not show it.

**Acceptance criteria**
- The Library sidebar has a collapsible **Library folders** section under Channels, showing `FolderTreeControl` with video counts.
- Clicking a folder shows its videos (with a "Include subfolders" toggle, on by default); "All Videos" clears it. It combines with `Show` and search (3.1).
- **New library folder** and **New subfolder** ask for a name in a small dialog (`FolderManagerViewModel`, which already validates empty and duplicate names); **Rename** opens the same dialog with the current name; **Delete** asks whether to move the folder's videos to the parent or leave them unsorted (uses `FolderRepository.DeleteAsync(id, moveVideosToFolderId, deleteChildren)`). Videos and files are never deleted.
- Expanded/collapsed state is kept between runs (`SaveExpansionStatesAsync` already exists).
- Tooltip on the section header says library folders do not move files.

**Files**
- `Views/LibraryView.axaml`: add an `Expander` "Library folders" with `controls:FolderTreeControl` bound to `FolderTreeViewModel`.
- `ViewModels/LibraryViewModel.cs`: take `IFolderRepository` from DI instead of `new FolderRepository` (`:183`); react to `FolderTreeViewModel.SelectedFolder` (hook exists at `FolderTreeViewModel.cs:414`) by setting `LibraryFilter.LibraryFolderId`.
- `ViewModels/FolderTreeViewModel.cs`: `CreateFolderAsync` / `RenameFolderAsync` open the dialog instead of creating "New Folder" silently.
- New `Views/LibraryFolderDialog.axaml(.cs)` bound to `FolderManagerViewModel`.
- `Data/Repositories/VideoRepository.cs`: folder filter using `FolderRepository.GetAllDescendantsAsync` ids.
- `Automation/ScreenCatalog.cs`: remove the hidden `folders` screen; `Tour.HiddenScreensAsync` drops its folder steps.

**Tests (first)**
- Unit: `ViewModels/FolderTreeViewModelTests.cs` (new): create, rename (name actually changes), delete with "move to parent"; selecting a folder raises the change the Library listens to.
- Unit: `ViewModels/FolderManagerViewModelTests.cs` (new): empty name, duplicate sibling name, a folder cannot become its own descendant's child.
- Unit: `Data/VideoRepositoryFilterTests`: folder with and without subfolders.
- CLI: move `HiddenScreenTests.Folders_ShouldBeCreatedFoundAndDeleted` to `LibraryTests.LibraryFolders_ShouldBeCreatedRenamedAndDeleted`, now inside the Library; add `LibraryFolder_ShouldShowOnlyItsVideos` (seed `Video.FolderId` through `app.OpenDatabase()`).
- Tour: open the section, new folder dialog, rename dialog, context menu, delete dialog.

**Risks:** Sidebar height with Channels and folders together: put both in a vertical `Grid` with a splitter, or the channel list loses space. `FolderTreeViewModel` loads all folders at once; fine for hundreds, no paging needed. No schema change (`Folders` table and `Video.FolderId` exist; `SchemaRepair` creates them on databases that lack them).

---

## 3.3 Add videos to a library folder — S (#52) ✅ Done

> **Done:** the video menu (list and gallery) has **Add to library folder…** and **Remove from library folder**; the selection toolbar has **Add to library folder…**. Both open one picker (`#LibraryFolderPicker`, with **New library folder…**) instead of a submenu per folder, so deep trees stay usable. The result ("Added 2 videos to library folder "Music". Files on disk were not moved.") or the error shows above the list with the shared `LogActions` (Copy result / Copy log / Open log folder). Guard test: `BatchOperationServiceTests.MoveToFolder_ShouldNotChangePathsOrFiles`.

**Problem:** I can see my library folders but cannot put videos in them.

**Acceptance criteria**
- Video context menu (list and gallery): **Add to library folder ▸** with the folder tree as submenu items and **Remove from library folder**.
- Selection mode toolbar: **Add to library folder…** opens a picker and moves every selected video (`MoveToFolderCommand`); progress shows in the existing batch status line.
- A video is in at most one library folder (`Video.FolderId`); moving replaces it.
- Files, `FilePath`, thumbnails, `.info.json`, subtitles and the channel's `DownloadFolder` are unchanged.
- Folder counts in the sidebar update after a move.

**Files**
- `Views/LibraryView.axaml`: context menu items in both templates (next to "Remove from library…") and a toolbar button next to Delete / Re-Download.
- `ViewModels/LibraryViewModel.cs`: bind `MoveToFolderCommand` (`:1209`); add `RemoveFromFolderCommand`; refresh `FolderTreeViewModel` counts (`UpdateFolderStatisticsAsync`).
- New `Views/LibraryFolderPickerDialog.axaml` (a `FolderTreeControl` in pick mode) or reuse the tree with a `IsPickMode` flag.
- `Services/BatchOperationService.cs`: unchanged, reused.

**Tests (first)**
- Unit: `Services/BatchOperationServiceTests.cs`: add **guard test** `MoveToFolder_ShouldNotChangePathsOrFiles` (seed a video whose `FilePath`, `ThumbnailFilePath`, `InfoJsonPath` and a subtitle exist in a temp folder; after the move the paths and files are identical).
- Unit: `ViewModels/LibraryViewModelBatchTests.cs`: move and remove for several videos; counts refresh.
- CLI: `LibraryTests.AddToLibraryFolder_ShouldMoveSelectedVideos`: select two rows, toolbar button, pick folder, click folder, two rows shown; context-menu path for one video.

**Risks:** Do not reuse the word "Move" alone in the UI: "Move videos of X into its folder" (v0.3.15 `MisplacedVideoMover`) moves real files. Use "Add to library folder".

---

## 3.4 Drag videos onto a library folder — M (#52, U7) ✅ Done

**Done:** the drag uses the Library's own pointer events (`Views/LibraryView.DragDrop.cs`) instead of Avalonia's system `DragDrop`, so it behaves the same on every platform and the CLI `drag <from> <to>` command (`PointerInput.DragToAsync`) drives it with real pointer events. The drop logic lives in `FolderTreeViewModel` and `LibraryViewModel` and is unit tested.

**Problem:** Tartube lets me drag videos into folders; doing it through a menu for each batch is slow.

**Acceptance criteria**
- Dragging one video, or the current selection, from the list or gallery onto a folder in the Library folders tree adds them to it (same as 3.3). The target folder highlights while dragging over it.
- Dragging a folder onto another folder nests it (`FolderTreeViewModel.MoveFolderAsync`); dropping a folder on its own descendant is refused with a message.
- Keyboard and menu ways from 3.3 still work (drag is an extra).

**Files**
- `Views/LibraryView.axaml.cs`, `Views/Controls/FolderTreeControl.axaml.cs`: Avalonia `DragDrop` handlers (first in the app).
- `Automation/UiDriver.cs`, `PointerInput.cs`: add a `drag <from> <to>` command so the CLI tests can drive it.

**Tests (first)**
- Unit: `FolderTreeViewModelTests`: refuse move into a descendant; drop data format parsing.
- CLI: `CommandTests` for the new `drag` command; `LibraryTests.DragVideo_ShouldAddItToTheFolder`, `DragFolder_ShouldNestIt`.

**Risks:** Drag and drop on macOS/Linux under Avalonia 11.3 differs; test on all three in the release check. The automation `drag` must use real pointer events (`PointerInput`), not call the view model, or the test proves nothing. If the harness work grows, split it into its own S story first.

---

## 3.5 Tag videos — S (C25) ✅ Done

**Done:** the tag editor is a dialog in the Library (`LibraryOrganizeDialogs.axaml`) opened from the video menu, the selection toolbar and video info; the hidden `tags` screen is gone and its steps moved into the Library tour.

**Problem:** I want to tag videos ("tutorial", "to keep") across channels and see a video's tags.

**Acceptance criteria**
- The video info dialog shows the video's tags as chips with an "Add tag..." box (autocomplete from existing tags, Enter creates a new tag) and a remove button on each chip.
- Video context menu: **Tags…** opens the same editor for that video.
- Selection toolbar: **Tag…** adds chosen tags to every selected video (`AddTagsCommand`).
- Tags show as small chips in the list row (first three, then "+N").

**Files**
- `Views/VideoInfoDialog.axaml`: add `controls:TagInputControl` with a `TagSelectionViewModel` (exists, already supports one or many videos: `InitializeForVideoAsync`, `InitializeForVideosAsync`).
- `Views/LibraryView.axaml`: context menu item, toolbar button, chips in the row template (`TagChipControl`). `LoadPageAsync` already `Include(v => v.Tags)` on the combined path; make it so on every path (3.1).
- `ViewModels/LibraryViewModel.cs`: bind `AddTagsCommand` (`:1173`).
- `Automation/ScreenCatalog.cs`: remove the hidden `tags` screen.

**Tests (first)**
- Unit: `ViewModels/TagSelectionViewModelTests.cs` (new): add, create, remove, common tags across several videos, duplicate name with different case is the same tag (`Tag.Name` has a unique index).
- CLI: `LibraryTests.TagVideo_ShouldShowChip`: open video info, type tag, Enter, chip in the row; remove it. Move the `tags` steps out of `Tour.HiddenScreensAsync` into the Library tour.

**Risks:** Loading tags for every row: one `Include` per page of 25–100 rows is fine; do not load all tags of all videos.

---

## 3.6 Filter by tag and manage tags — S (C25) ✅ Done

**Done:** the Tags section (`LibraryTagsSection.axaml`) is collapsed by default; the tag manager is a dialog inside the Library rather than a separate window.

**Problem:** Tagging is only useful if I can show all videos with a tag, and rename or delete tags.

**Acceptance criteria**
- The sidebar has a **Tags** section listing tags with counts (top 20 by use, then "Show all"), with a filter box (existing `TagSearchQuery` / `FilteredTags`).
- Clicking a tag filters the Library (combines with other filters); clicking a chip in a row does the same.
- **Manage tags…** opens a dialog to rename, recolour and delete tags (`TagManagerViewModel`); deleting a tag removes it from videos only.

**Files**
- `ViewModels/LibraryViewModel.cs`: load `AllTags` (never loaded today) from `ITagRepository.GetMostUsedTagsAsync`/`GetAllAsync`; `ManageTagsCommand` (`:1002`) opens the dialog; `LibraryFilter.TagId`.
- New `Views/TagManagerDialog.axaml(.cs)` bound to `TagManagerViewModel`.
- `Views/LibraryView.axaml`: Tags section.

**Tests (first)**
- Unit: `ViewModels/TagManagerViewModelTests.cs` (new): rename, duplicate name refused, delete keeps the videos.
- Unit: `VideoRepositoryFilterTests`: tag filter.
- CLI: `LibraryTests.TagFilter_ShouldShowTaggedVideos`, `ManageTags_ShouldRenameAndDelete`. Tour: Tags section, Manage tags dialog.

**Risks:** None beyond UI space; keep the Tags section collapsed by default (progressive disclosure).

---

## 3.7 Collections — M (C25) ✅ Done

**Done:** collections section in `LibraryCollectionsSection.axaml`; the collection editor and picker are dialogs inside the Library.

**Problem:** I want hand-picked lists ("Watch with kids", "Best talks") that mix videos from any channel, separate from folders (a video can be in many collections).

**Acceptance criteria**
- Sidebar **Collections** section: list with counts, **New collection**, rename, delete (videos are kept).
- Video context menu **Add to collection ▸** (list + "New collection…") and **Remove from this collection** when viewing one; selection toolbar **Add to collection…** (`AddToCollectionCommand`).
- Clicking a collection shows its videos, combinable with `Show` and search.

**Files**
- `Views/LibraryView.axaml`: section, menu items, toolbar button.
- New `Views/CollectionDialog.axaml` (name, description, colour) using `CollectionViewModel`.
- `ViewModels/LibraryViewModel.cs`: collections list from `ICollectionRepository`; bind `AddToCollectionCommand` (`:1137`); `LibraryFilter.CollectionId`.
- `Data/Repositories/VideoRepository.cs`: collection filter via the `CollectionVideo` join.

**Tests (first)**
- Unit: `Data/Repositories/CollectionRepositoryTests.cs` (exists; extend): create, add twice is one row, remove, delete keeps videos, count.
- Unit: `LibraryViewModelBatchTests`: add selection to a collection.
- CLI: `LibraryTests.Collection_ShouldCollectAndShowVideos`. Tour: section, dialog, menus.

**Risks:** Folders, tags and collections overlap for users. Help text in the empty state of each section says what it is for: library folder = one place per video, tags = labels, collections = hand-picked lists.

---

## 3.8 Channels and playlists in library folders — M (C11) ✅ Done

**Done:** `Channels.LibraryFolderId` and `Playlists.LibraryFolderId` are added by `SchemaRepair`, indexed by `LibraryIndexSetup`. No `DownloadFolder` use was added; library folders never move files.

**Problem:** In Tartube I keep channels in folders ("Music", "Science"). Here only single videos can go in library folders, so a folder of channels has to be rebuilt video by video and goes stale when new videos arrive.

**Acceptance criteria**
- Channel and playlist context menus (Library sidebar and Subscriptions) have **Add to library folder ▸** / **Remove from library folder**.
- A library folder shows its own videos plus every video of the channels and playlists in it (and in its subfolders when "Include subfolders" is on); new downloads of those channels appear without any action.
- The folder tree shows channels and playlists inside folders, under the subfolders.
- `Channel.DownloadFolder`, `Playlist.DownloadFolder`, Open folder buttons, `LibraryFolderRepair`, `MisplacedVideoMover` and per-channel checks ("Check", own operation, Download All) work unchanged.

**Files**
- `Models/Data/Channel.cs`, `Playlist.cs`: add `int? LibraryFolderId` (nullable, no FK cascade: set null when the folder is deleted, handled in `FolderRepository.DeleteAsync`).
- `Data/MakeItOfflineDbContext.cs`: relation and index; `Data/LibraryIndexSetup.cs`: `CREATE INDEX IF NOT EXISTS IX_Channels_LibraryFolderId`, same for Playlists.
- `Data/Repositories/FolderRepository.cs`: counts include channel/playlist videos; delete clears `LibraryFolderId`.
- `Data/Repositories/VideoRepository.cs`: folder filter = `FolderId in ids OR ChannelId in channels-in-folders OR video in playlists-in-folders`.
- `ViewModels/FolderTreeViewModel.cs`, `FolderViewModel.cs`: child channel/playlist nodes.
- `Views/LibraryView.axaml`, `Views/SubscriptionsView.axaml`: menu items.

**Tests (first)**
- Unit: `Data/SchemaRepairTests`-style upgrade test: an existing database gets `Channels.LibraryFolderId` and the index; data kept.
- Unit: `VideoRepositoryFilterTests`: folder with a channel shows the channel's videos, including one added after the channel was put in the folder.
- Unit: `FolderRepositoryTests`: deleting a folder clears `LibraryFolderId` and keeps the channel.
- Unit: `MisplacedVideoMoverTests`, `LibraryFolderRepairTests`: unchanged and passing.
- CLI: `LibraryTests.ChannelInLibraryFolder_ShouldShowItsVideos`; `SubscriptionTests.ChannelMenu_ShouldAddToLibraryFolder` (and existing Open folder / Edit URLs tests still pass). Tour: both menus.

**Risks:** **Schema change** (two columns plus indexes) through `SchemaRepair` + `LibraryIndexSetup`, not an EF migration (see decisions). The OR filter must stay index-friendly: build it as a `UNION` of id subqueries if `EXPLAIN QUERY PLAN` shows a scan on 100k rows. Name confusion with `DownloadFolder` is highest here: code review must check no `DownloadFolder` use was added.

---

## 3.9 Full-text search index (FTS5) — M (#44) ✅ Done

> **Done:** `LibraryIndexSetup` owns `videos_fts` (the DDL in the plan) and the triggers `videos_fts_ai`, `videos_fts_ad` and `videos_fts_au` (`AFTER UPDATE OF Title, Description, Uploader` with a `WHEN` that skips unchanged text). A library of up to 2,000 videos is indexed on start (well under a second); a larger one is indexed after the splash by `InitializationService` as the status-bar job "Building search index" (`DatabaseService.SearchIndexPending`, `LibraryIndexSetup.BuildSearchIndexAsync`). The table and triggers are made in one transaction, so a search uses the index only when it is complete, and a table made by an older or different definition (or with a trigger missing) is dropped and rebuilt. "Search index ready" = the table exists (`LibraryIndexSetup.IsSearchIndexReadyAsync`). Settings → Data Management → **Rebuild search index** (`ViewModels/Settings/SearchIndexSettingsViewModel.cs`) shows the result, and a failure with `LogActions`. `SearchService` uses the Library's query (`VideoRepository.QueryAsync`) instead of its own `MATCH` on the test-only `video_id` column; its duration filter now runs in SQL on `DurationSeconds`. CI-safe plan test: `Data/SearchQueryPlanTests` (20k rows). Benchmark `Search_100k_FirstPage_Under100ms`: page + count medians 19–80 ms on 100k videos.

**Problem:** Searching my library scans every row with `LIKE`, which gets slow on large libraries, and the app's search service already expects a full-text index that is never created, so it logs a warning and falls back on every search.

**Acceptance criteria**
- On start, `LibraryIndexSetup` creates an FTS5 table `videos_fts` (external content: `content='Videos'`, `content_rowid='Id'`) over `Title`, `Description`, `Uploader`, with tokenizer `unicode61 remove_diacritics 2` and `prefix='2 3'`, plus triggers: `AFTER INSERT`, `AFTER DELETE`, and **`AFTER UPDATE OF Title, Description, Uploader`** only.
- The first time (table just created) it fills the index with `INSERT INTO videos_fts(videos_fts) VALUES('rebuild')` **in the background after startup**, shown as a background job in the status bar ("Building search index"). Until it finishes, searches use `LIKE` as today. Startup time is not increased (the <2 s target).
- A test helper and the production code use the same DDL: `SearchServiceTests` and `SearchPerformanceBenchmarks` call `LibraryIndexSetup` instead of their own `InitializeFts5Tables`.
- `SearchService` reads ids from `rowid` (not the test-only `video_id` column) and no longer logs a fallback warning when the index exists.
- A `RebuildSearchIndexAsync` (exists, `SearchService.cs:654`) is reachable from Settings → Data Management → **Rebuild search index**, with result shown; failures show the error with Copy log / Open log folder.
- Search on a 100k-video library returns the first page in **< 100 ms** (benchmark), and a CI test proves the query uses the index.

**Files**
- `Data/LibraryIndexSetup.cs`: DDL, triggers, `IsSearchIndexReady` flag, background rebuild.
- `Services/Search/SearchService.cs`: `rowid`; replace `LIMIT 1000` + in-memory filter with a paged query (shares `VideoRepository.Query`, 3.1).
- `Services/InitializationService.cs`: start the background build after the splash (next to the player warm-up at `:185`), using `BackgroundJobService`.
- `Views/SettingsView.axaml`, `ViewModels/MainWindowViewModel.cs` (or the settings view model): **Rebuild search index** button next to Export Data.
- `tests/MakeItOffline.Tests/Services/SearchServiceTests.cs`, `Performance/SearchPerformanceBenchmarks.cs`: use the production setup.

**Tests (first)**
- Unit: `Data/LibraryIndexSetupTests`: creates table and triggers; idempotent; insert/update title/delete keep the index in sync; **updating `FilePath` does not touch the index** (check `videos_fts` change count, or that the update trigger's `WHEN` is not fired); an upgrade database with 1,000 videos is fully indexed after the rebuild.
- Unit (CI-safe, in `Data/`, not `Performance/`): `SearchQueryPlanTests` with 20k generated rows: `EXPLAIN QUERY PLAN` for the Library search contains `VIRTUAL TABLE INDEX` and no `SCAN Videos`.
- Performance: `SearchPerformanceBenchmarks.Search_100k_FirstPage_Under100ms` (100k rows inserted with raw SQL in one transaction, 5 warm runs, median). Runs locally and in the release check, not in PR CI.
- CLI: `SettingsTests.RebuildSearchIndex_ShouldReportDone`. Tour: the new button.

**Risks**
- **No EF migration:** a virtual table and triggers cannot come from `SchemaRepair` (`GenerateCreateScript` does not know them) or from a migration (stale snapshot). `LibraryIndexSetup` owns them. If the tokenizer or columns change later, create `videos_fts_v2`, rebuild, then drop the old table.
- **Bulk updates:** `MisplacedVideoMover`, `LibraryFolderRepair`, the file scanner and downloads update `Videos` often (paths, status). Triggers limited to `UPDATE OF Title, Description, Uploader` keep these cheap; a test guards it.
- **Index size:** descriptions are long; expect the database to grow by roughly 30–60 % on large libraries. Log the size after the build. The `trigram` tokenizer would allow mid-word matches but is several times larger; not chosen.
- **Non-Latin text:** `unicode61` splits Arabic, Cyrillic etc. on spaces correctly. Chinese/Japanese have no spaces: when the query contains CJK characters, use the `LIKE` path (3.10) and say so in the search help.
- FTS5 is compiled into the `e_sqlite3` library shipped with `Microsoft.EntityFrameworkCore.Sqlite` 9.0.9 on all three platforms; the setup test runs in CI on Windows, macOS and Linux to prove it.
- External-content tables go out of sync if rows are changed with triggers disabled (for example a raw import). The Tartube import writes through EF, so triggers fire; the rebuild button is the recovery path.

---

## 3.10 Library search uses the index, with ranking and syntax — S (#44) ✅ Done

> **Done:** `Services/Search/LibrarySearchQuery.cs` replaces `SearchQueryParser` (deleted; nothing else used it). Every term is emitted as a quoted FTS token (`"word"*`, `"exact phrase"`, `Title : "word"*`), so no input can break `MATCH`; `AND`, `OR`, `NOT`, `-word`, `title:`, `description:`/`desc:`, `uploader:`/`channel:` and `tag:` work. The search is composed into the Library query as `Id IN (SELECT rowid FROM videos_fts WHERE videos_fts MATCH @q)` through `SqlQuery<int>`; exclusions are a second `NOT IN`. Relevance joins `bm25(videos_fts, 10.0, 1.0, 5.0)` (title 10, description 1, uploader 5) and reads the page's ids first, then loads those rows. `LIKE` is used before the index is ready, for Chinese/Japanese, and if the index fails (the `SqliteException` is logged, then the search runs again without it); without the index, Relevance puts title matches first, then uploader. The "?" button beside the search box shows the syntax. `Relevance` appears in Sort by only while searching. `SearchPagedAsync` / `GetSearchCountAsync` now call the same path. Code: `Data/Repositories/VideoRepository.Search.cs` (partial class), `ViewModels/LibraryViewModel.Search.cs`.

**Problem:** The Library search box should be instant on big libraries, find partial words, put the best matches first, and let me search for phrases or one field.

**Acceptance criteria**
- The `Search videos...` box uses `videos_fts` when the index is ready (`rowid IN (SELECT rowid FROM videos_fts WHERE videos_fts MATCH @q)`, composed with the other filters through EF Core `SqlQuery<int>`), and `LIKE` otherwise (index not built yet, CJK, or a query that fails to parse).
- Each word matches as a prefix ("seed" finds "seeded"). `"exact phrase"`, `-word`, `title:`, `uploader:`, `description:` work. `tag:` filters by tag through the join (tags are not in the FTS table).
- When a search is active the sort list offers **Relevance** (bm25, title weighted 10, uploader 5, description 1) and selects it; clearing the search returns to the previous sort.
- Any user text is safe: quotes, `*`, `:`, `(`, `NEAR`, `-` alone never cause an error (the input is escaped into quoted FTS tokens by `SearchQueryParser`).
- A small "?" next to the box shows the syntax (reuse the help text from `SearchView`).

**Files**
- `Services/Search/SearchQueryParser.cs`: produce escaped prefix tokens; unit-safe for all input.
- `Data/Repositories/VideoRepository.cs`: `LibraryFilter.SearchText` path; remove the `ToLower().Contains` copies in `SearchPagedAsync`, `GetSearchCountAsync` and `LibraryViewModel.BuildFilteredQuery`.
- `Data/Repositories/VideoSortBy` (enum) + `Views/LibraryView.axaml` sort list: `Relevance`.
- `ViewModels/LibraryViewModel.cs`: switch to Relevance on search.

**Tests (first)**
- Unit: `Services/SearchQueryParserTests.cs` (extend or new): table of hostile inputs never throws and yields valid FTS (check by running `MATCH` on an empty FTS table).
- Unit: `VideoRepositoryFilterTests`: prefix match, phrase, exclude, field, tag, CJK falls back, ranking order (title match above description match), combined with channel + status.
- CLI: existing `LibraryTests.Search_ShouldShowOnlyMatchingVideos` passes unchanged; add `Search_ShouldFindPartialWordsAndPhrases`, `Search_ShouldSortByRelevance`. Tour: help button.

**Risks:** `SqlQuery<int>` composition needs EF Core 8+ (9.0.9 is used). Keep the 100 ms target by never `Include`-ing descriptions in the list query (they are not shown in rows).

---

## 3.11 Advanced filters in the Library — M (#45) ✅ Done

> **Done:** New `ViewModels/LibraryFiltersViewModel.cs` and `Views/Controls/LibraryFiltersPanel.axaml` (uploader, length min/max in minutes, file size min/max in MB, downloaded after/before, uploaded after/before, quality, format; Apply, Reset filters, Save search…). `SearchViewModel`, `SearchView` and its hidden `search` screen are removed, with `SearchViewModelTests`; the CLI test became `LibraryTests.AdvancedFilters_ShouldNarrowTheList` / `ResetFilters_ShouldShowAll`. Differences from the plan: the panel has no Status field (the `Show` list already filters by status, and two status controls would disagree) and no Tags field (tags are being wired by stories 3.5/3.6; `tag:` works in the search box). The Filters button reads "Filters (n)". `Video.DurationSeconds` is set by the `Duration` setter, so every writer keeps it in step; `LibraryIndexSetup` backfills old rows with one SQL `UPDATE` that parses `[d.]hh:mm:ss[.fffffff]` and adds `IX_Videos_DurationSeconds`, `IX_Videos_FileSizeBytes`, `IX_Videos_UploadDate`. "Before" dates include the day chosen.

**Problem:** I want to narrow the Library by upload or download date, duration, file size, format, quality and uploader. A search screen with these filters exists, but nothing opens it and it does not show results.

**Acceptance criteria**
- A **Filters** button next to the search box opens a panel above the list with the filters from `SearchView` (status, uploader, duration min/max, size min/max, downloaded after/before, uploaded after/before, quality, format). The button shows the number of active filters.
- Results appear in the normal Library list (paging, sort, gallery, selection, context menus all work). **Apply** and **Reset filters** as in `SearchView`.
- All filters run in SQL (no in-memory filtering), so they work with paging and 100k rows.
- The standalone `SearchView` and its hidden `search` screen are removed; nothing else used them.

**Files**
- New `Views/Controls/LibraryFiltersPanel.axaml`: the filter part of `Views/SearchView.axaml` (lines for advanced filters), bound to `SearchViewModel` (rename to `LibraryFiltersViewModel` if it reads better; keep `SearchViewModel` tests working).
- `ViewModels/SearchViewModel.cs`: `SearchAsync` (`:253`) raises `FiltersChanged(LibraryFilter)` instead of only setting text; drop its own search box and suggestions (the Library box is the one search box).
- `ViewModels/LibraryViewModel.cs`: owns a `Filters` child view model; `LibraryFilter` gains the advanced fields.
- `Models/Data/Video.cs`: add `int? DurationSeconds` (indexed) kept equal to `Duration`; `LibraryIndexSetup` backfills it once with one SQL `UPDATE` that parses the stored `TimeSpan` text, and adds `IX_Videos_DurationSeconds`, `IX_Videos_FileSizeBytes`, `IX_Videos_UploadDate`.
- Remove `Views/SearchView.axaml(.cs)`, its `ScreenCatalog` entry and `Tour` steps; move `HiddenScreenTests.Search_ShouldSuggestFilterSaveAndReset` into `LibraryTests` as `AdvancedFilters_ShouldNarrowTheList`.

**Tests (first)**
- Unit: `VideoRepositoryFilterTests`: each advanced filter in SQL, including duration across hours and over 24 h.
- Unit: `LibraryIndexSetupTests`: `DurationSeconds` backfill for `hh:mm:ss`, `hh:mm:ss.fffffff`, `d.hh:mm:ss`, and null.
- Unit: `SearchViewModelTests`: Apply raises the filter; Reset clears it; active count.
- CLI: `AdvancedFilters_ShouldNarrowTheList` (uploader "Even uploader", duration, date; row count matches database), `ResetFilters_ShouldShowAll`. Tour: panel open, every field.

**Risks**
- **Schema change:** `Video.DurationSeconds` column through `SchemaRepair`; backfill and indexes through `LibraryIndexSetup`. Every place that sets `Duration` (download metadata, file scanner, Tartube import, subscription checks) must keep `DurationSeconds` in step: make the `Duration` setter set it, and add a test for each writer that exists in the test suite.
- EF Core SQLite stores `TimeSpan` as text, which does not compare correctly in SQL past 24 h; that is why the integer column is needed (the current `SearchService` filters in memory for the same reason).

---

## 3.12 Saved searches in the Library — S (#45, L8) ✅ Done

> **Done:** `SavedSearchService` takes `IDbContextFactory` (one short-lived context per call) and is registered in DI; it gained `RenameAsync`. `Models/Search/SavedLibrarySearch.cs` stores the whole `LibraryFilter` in `FiltersJson` as `{"Version":2,"Filter":{...}}`; rows of the old search screen (`SearchFilter` JSON, or only a query) still load, and their comma-separated tags become `tag:"…"` terms. The sidebar has a **Saved searches** section (click applies; menu: Rename…, Pin to top / Unpin, Delete) and a name dialog that refuses empty or taken names. Applying restores channel, playlist or library folder, Show, search text and advanced filters (and keeps tag and collection ids for when their filters land); missing parts are left out with "Some parts of this search no longer exist (…)". "Favourite" is labelled **Pin to top**, since favourites already mean videos in this app.

**Problem:** I repeat the same searches and filter sets ("long talks not watched"). I want to save and re-run them in one click.

**Acceptance criteria**
- **Save search…** in the filters panel stores the whole `LibraryFilter` (text, advanced filters, Show, library folder, tag, collection, watch state) under a name.
- The sidebar has a **Saved searches** section; clicking one applies it; context menu: rename, favourite (pinned to top), delete.
- Saved searches from older versions (query + filters only) still load.

**Files**
- `Services/SavedSearchService.cs`: take `IDbContextFactory` instead of a long-lived `MakeItOfflineDbContext`; register in DI.
- `Models/Search/SavedSearch.cs`: store the filter as JSON (`System.Text.Json`) in the existing filter column; version field for old rows.
- `Views/LibraryView.axaml`, `ViewModels/LibraryViewModel.cs`: section and commands.

**Tests (first)**
- Unit: `Services/SavedSearchServiceTests.cs`: round-trip of a full `LibraryFilter`; old-format row loads; concurrent use from two view models (factory).
- CLI: `LibraryTests.SavedSearch_ShouldReapplyFilters`. Tour: section and its menu.

**Risks:** A saved search that refers to a deleted folder, tag or collection: apply what still exists and show "Some parts of this search no longer exist".

---

## 3.13 Watched and unwatched in the Library — S (C17) ✅ Done

> **Done:** `Services/VideoStateService.cs` (`IVideoStateService`, factory-based, registered in DI). Rows and gallery cards show a "Watched" mark and a thin progress bar for videos started but not finished (0–90 %). **Mark as watched** / **Mark as unwatched** in the video menu and the selection toolbar; `Show` gained **Unwatched**, **Watched** and **Continue watching** (most recently played first). The page reloads after the player window closes. Unwatched keeps the player's position.

**Problem:** The player remembers what I watched, but the Library does not show it, so I cannot see what is left to watch.

**Acceptance criteria**
- Rows and gallery cards show a "Watched" mark for watched videos and a thin progress bar for partly watched ones (`WatchHistory.PercentComplete`).
- Video context menu and selection toolbar: **Mark as watched** / **Mark as unwatched** (uses `SetWatchedAsync`, which the player already uses).
- `Show` combo gains **Unwatched**, **Watched** and **Continue watching** (started, not finished, newest first).
- Watching in the player updates the row when the player closes.

**Files**
- New `Services/VideoStateService.cs` (`IVideoStateService`): factory-based methods for watched, and later new / watch later / bookmark (3.14, 3.15); logs each change. Wraps `WatchHistoryRepository` logic so the Library does not need a scoped context.
- `Data/Repositories/VideoRepository.cs`: watch-state filters as `EXISTS` on `WatchHistories`; page query projects `IsWatched` and `PercentComplete` (new `Video` `[NotMapped]` display properties or a row DTO).
- `Views/LibraryView.axaml`: mark, progress bar, menu items, toolbar buttons, `Show` items.
- `ViewModels/LibraryViewModel.cs`: commands; refresh after the player window closes.

**Tests (first)**
- Unit: `Services/VideoStateServiceTests.cs`: mark watched creates history if missing; unwatched keeps position; logging.
- Unit: `VideoRepositoryFilterTests`: Unwatched includes videos with no history row; Continue watching order.
- CLI: `LibraryTests.MarkWatched_ShouldShowMarkAndFilter`: mark row 1, `set Show Watched`, one row; `set Show Unwatched`, row gone. Tour: menu items, toolbar buttons.

**Risks:** No schema change. Index `IX_WatchHistories_VideoId` (unique) already exists, so `EXISTS` is cheap.

---

## 3.14 New videos — M (C13, C17) ✅ Done

> **Done:** `Video.IsNew` / `NewSince` (`SchemaRepair`, index in `LibraryIndexSetup`). `DownloadService` marks a video new at its one completion point (`VideoMarks.MarkNew`), so every route is covered. The rules live in `Models/Data/VideoMarks.cs`: watching clears new, in `VideoStateService.SetWatchedAsync` (Library) and in `WatchHistoryRepository.SetWatchedAsync` (the player, at 90 % or by hand); marking unwatched does not bring it back. **Mark as not new** is in the video menu and in the selection toolbar's **More marks…** menu; **Mark all as not new** appears under the sidebar's Library section while the New view shows videos (it clears every new video of the current filter, on all pages). `Show` → **New**; rows and cards show a "New" badge; channel rows in the sidebar show their number of new videos. Existing videos are not new after the upgrade.

**Problem:** After a check downloads twenty videos across my channels I cannot tell which ones arrived since I last looked. Tartube marks them "new" until watched.

**Acceptance criteria**
- A video becomes **new** when its download completes (any route: Add Download, channel check with Download All, auto-download, re-download).
- It stops being new when it is watched (player at 90 % or Mark as watched), or with **Mark as not new** (one, selection, or **Mark all as not new** for the current view).
- `Show` combo gains **New**; rows show a "New" badge.
- Channel rows in the Library sidebar show the number of new videos. The Subscriptions "New today" count is unchanged (it counts found videos, a different thing).
- On upgrade, existing videos are not new (no flood).

**Files**
- `Models/Data/Video.cs`: `bool IsNew`, `DateTime? NewSince`. `Data/LibraryIndexSetup.cs`: `IX_Videos_IsNew_NewSince`.
- `Services/DownloadService.cs` / `DownloadQueueManager.cs`: where a download is marked `Complete`, set `IsNew` (single place; do not change `OrganizeOutputPath`, the channel-folder logic, or `DownloadItem.Source`).
- `Services/VideoStateService.cs`: new methods; `MarkWatched` also clears new.
- `ViewModels/VideoPlayerViewModel.cs`: after `SetWatchedAsync(id, true)` (`:336`, `:474`) call the state service to clear new.
- `Views/LibraryView.axaml`, `ViewModels/LibraryViewModel.cs`: badge, filter, commands, sidebar count.

**Tests (first)**
- Unit: `Services/DownloadServiceTests` (with `tests/FakeYtDlp`): completed download sets `IsNew`; failed does not; channel-check download still lands in the channel's folder (existing `DownloadOutputPathTests` pass).
- Unit: `VideoPlayerServiceTests`/`VideoStateServiceTests`: watching clears new.
- Unit: upgrade test: column added with `0` for existing rows.
- CLI: `QueueTests` or `LibraryTests.FinishedDownload_ShouldBeNewUntilWatched` (FakeYtDlp download, `set Show New`, mark watched, gone); `MarkAllNotNew_ShouldClearTheView`. Tour: badge, menu, toolbar.

**Risks:** **Schema change** (2 columns, 1 index) through `SchemaRepair` + `LibraryIndexSetup`. `DownloadService.cs` is the most-edited file of recent releases (v0.3.13–0.3.16); keep the change to one line at the completion point plus a test, and rebase on the latest release branch before starting.

---

## 3.15 Watch later and bookmarks — S (C13, C16) ✅ Done

> **Done:** `Video.IsWatchLater` / `WatchLaterSince`, `IsBookmarked` / `BookmarkedAt` and two indexes. Video menu: **Add to watch later** / **Remove from watch later** (the tooltip says Tartube calls it Waiting), **Bookmark** / **Remove bookmark**; the same four in the selection toolbar's **More marks…** menu. `Show` → **Watch later** (oldest added first) and **Bookmarks**. Rows and cards show small read-only icons (also for archived). Watching removes a video from watch later and keeps its bookmark. The marks never touch the download status.

**Problem:** Tartube lets me put videos in "Waiting" (watch later) and "Bookmarks". I want the same: a queue of things to watch next, and a list of videos I want to find again.

**Acceptance criteria**
- Video context menu and selection toolbar: **Watch later** / **Remove from watch later**, **Bookmark** / **Remove bookmark**. Rows show small icons for both.
- `Show` combo gains **Watch later** (oldest added first) and **Bookmarks**.
- Watching a video (90 % or Mark as watched) removes it from watch later; bookmarks stay.
- These flags are independent from download status: "watch later" never queues a download.

**Files**
- `Models/Data/Video.cs`: `IsWatchLater`, `WatchLaterSince`, `IsBookmarked`, `BookmarkedAt`. `LibraryIndexSetup`: `IX_Videos_IsWatchLater_WatchLaterSince`, `IX_Videos_IsBookmarked_BookmarkedAt`.
- `Services/VideoStateService.cs`, `ViewModels/LibraryViewModel.cs`, `Views/LibraryView.axaml`.

**Tests (first)**
- Unit: `VideoStateServiceTests`: toggles, timestamps, watched clears watch later only.
- Unit: upgrade test for the four columns and two indexes.
- CLI: `LibraryTests.WatchLater_ShouldListAndClearOnWatched`, `Bookmark_ShouldList`. Tour: menu items, toolbar buttons, icons.

**Risks:** **Schema change** (4 columns, 2 indexes), same route. UI wording: Tartube says "Waiting"; use "Watch later" (clearer) and mention "Waiting" in the tooltip for Tartube users.

---

## 3.16 System views in the sidebar — S (C13) ✅ Done

> **Done:** a collapsible **Library** section above Channels (open by default; open/closed is saved as `AppSettings.LibrarySystemViewsOpen`) with All videos, New, Continue watching, Watch later, Bookmarks, Favorites, Unwatched, Recent (downloaded in the last 7 days) and Unsorted (no channel and no library folder), each with its count. One source of truth: `LibraryViewModel.Show` (a `LibraryShow` enum; `LibraryShowFilter.Apply` turns it into `LibraryFilter` parts), set by the `Show` combo and by the sidebar, and the combo follows. A system view shows the whole library, like Tartube's system folders: it clears the chosen channel, playlist or library folder (the search stays); the combo keeps them. Counts come from one `SELECT SUM(CASE …)` (`VideoRepository.GetSystemViewCountsAsync`) after every page load, when the Library is opened, and when a download finishes. The automation names are "<view> view" (for example `button:New view`) and the existing "All Videos" button got `AutomationProperties.Name="All Videos"`, so the selectors stay apart. `Performance/SystemViewCountsBenchmarks` measures the counts on 100k videos at about 60 ms (performance tests do not run in CI).

**Problem:** The new views are buried in the `Show` list. Tartube shows them as system folders at the top of the tree with counts, so I can see at a glance that I have 12 new and 5 waiting videos.

**Acceptance criteria**
- The top of the Library sidebar has a **Library** section: All videos, New (n), Continue watching (n), Watch later (n), Bookmarks (n), Favourites (n), Unwatched (n), Recent (downloaded in the last 7 days), Unsorted (no channel and no library folder).
- Clicking one sets the same filter as the `Show` combo (one source of truth: `LibraryFilter.View`); the combo shows the same choice.
- Counts update after downloads complete and after mark actions, using one grouped count query (no per-view query storm).
- The section can be collapsed; its state is remembered.

**Files**
- `Views/LibraryView.axaml`: section above Channels.
- `Data/Repositories/VideoRepository.cs`: `GetSystemViewCountsAsync()` (one `SELECT SUM(CASE …)` over `Videos` with the `EXISTS` for watch state).
- `ViewModels/LibraryViewModel.cs`: counts, refresh on `DownloadQueueManager` completion events.

**Tests (first)**
- Unit: `VideoRepositoryFilterTests.SystemViewCounts_ShouldMatchEachFilter` (each count equals that filter's `CountAsync`).
- Performance: counts on 100k rows < 100 ms (benchmark project).
- CLI: `LibraryTests.SystemView_ShouldSetShowAndCount`. Tour: every item.

**Risks:** Sidebar crowding with Channels, Library folders, Tags, Collections and Saved searches: all sections except Library and Channels start collapsed.

---

## 3.17 Keep Tartube's new, watch-later, bookmark, favourite and archive flags on import — S (#15, #23, I1) ✅ Done

> **Done** with plan 01 story 1.7 (see its notes): `fav_flag` → `IsFavorite`, `bookmark_flag` → `IsBookmarked`, `waiting_flag` → `IsWatchLater` (no longer its own status branch), `new_flag` → `IsNew` (new videos only), `archive_flag` → `IsArchived`. The wizard has "Import favourites, bookmarks, watch-later and archive marks" (on), and steps 2 and 4 list the marks kept.

**Problem:** When I import my Tartube database, my favourites, bookmarks, "waiting" videos and new markers are lost, and "waiting" videos are wrongly queued for download.

**Acceptance criteria**
- `FavFlag` → `IsFavorite`, `BookmarkFlag` → `IsBookmarked`, `WaitingFlag` → `IsWatchLater`, `NewFlag` → `IsNew`, `ArchiveFlag` → `IsArchived`.
- `WaitingFlag` no longer sets `Status = Queued`; status comes from the file and download flags as for other videos.
- The import summary lists how many of each flag were kept.

**Files**
- `Services/Import/TartubeDataMapper.cs` (`:318`, `:347`), import summary in `ImportWizardView` view model.

**Tests (first)**
- Unit: `Services/Import/TartubeDataMapperTests.cs` (new; only `TartubeLocatorTests` exists there): each flag; waiting video not queued.
- CLI: extend the existing import test (`Tour` "Import folder" steps) with a fixture video carrying each flag.

**Risks:** Coordinate with the Tartube import plan (gap #10, folders and flags). If that plan takes flags, drop this story there and keep only the dependency on 3.14/3.15.

---

## Fits with existing work

What each story reuses or must not break, from `main` v0.3.10–v0.3.15 and `release/v0.3.16-beta`.

| Recent work | Where | Stories that touch it | Rule |
|---|---|---|---|
| Channel and playlist download folders | `Channel/Playlist.DownloadFolder`, `Data/LibraryFolderRepair.cs`, `Services/Import/TartubeLocator`, `VideoRepository.GetChannelFolderAsync`, `DownloadService.OrganizeOutputPath` (v0.3.7, 0.3.13, 0.3.14) | 3.2, 3.3, 3.4, 3.8 | Library folders are virtual and never read or write these. UI says "library folder"; code uses `LibraryFolderId`. Guard test in 3.3; review check in 3.8 |
| Moving misplaced videos with their side files | `Data/MisplacedVideoMover.cs` (v0.3.15): moves video, subtitles, thumbnails, `.info.json` and records them | 3.3, 3.9 | "Add to library folder" never moves files and never says "Move videos…". FTS update trigger fires only on Title/Description/Uploader, so the mover's path updates stay cheap. `MisplacedVideoMoverTests` must stay green |
| Several URLs per channel | `Channel.ExtraUrls`, `Channel.AllUrls` (v0.3.12) | 3.8 | Adding `LibraryFolderId` to `Channel` follows the same `SchemaRepair` route that `ExtraUrls` used; the Edit channel URLs dialog is untouched |
| Each channel check as its own operation with Download All | `TerminalService`, `QueueView` (v0.3.11) | 3.14 | `IsNew` is set when a download completes, not when a check finds videos, so checks and their terminals are unchanged |
| Update yt-dlp button | `SettingsView.axaml` (v0.3.10) | 3.9 | "Rebuild search index" goes in Data Management, not in the Updates section; do not reorder the Updates controls |
| Downloads list shows channel and playlist | `DownloadItem` source fields, `DownloadQueueManager`, `QueueView` (v0.3.16) | 3.14 | The completion hook sets `IsNew` only; it does not change how the source is filled |
| Open folder buttons in Subscriptions | `SubscriptionsView.axaml` (`OpenLibraryFolderCommand`, `OpenChannelFolderCommand`) | 3.8 | New channel menu items sit beside them; existing labels kept so `SubscriptionTests` pass |
| LogActions control and AppLog | `Views/Controls/LogActions.axaml`, `Services/AppLog.cs` (merged in `release/v0.3.16-beta`) | 3.3, 3.13 (done), 3.9 (rebuild failure), any error surface | Reuse it; never add a second copy |
| CLI test harness and CoverageTests | `tests/MakeItOffline.Cli.Tests`, `Automation/ScreenCatalog.cs`, `Tour.cs` | all | Every new control reached in `Tour`; hidden `folders`, `tags` and `search` screens removed in 3.2, 3.5 and 3.11 as they move into the Library; existing selectors kept (decision 5). 3.4 adds a `drag` command to the harness |
| Schema repair at start | `Data/SchemaRepair.cs`, `DatabaseService.InitializeAsync` | 3.1, 3.8, 3.9, 3.11, 3.14, 3.15 | Columns via the model + `SchemaRepair`; indexes, FTS and triggers via `LibraryIndexSetup`; no `dotnet ef migrations add` while the snapshot is stale |
| Favourites | `Video.IsFavorite`, heart toggle, `Show` → Favorites | 3.13–3.16 | New flags copy its pattern; the Favorites filter and heart button keep their labels |

## Schema changes in this epic (summary)

| Story | Change | Route |
|---|---|---|
| 3.8 ✅ | `Channels.LibraryFolderId`, `Playlists.LibraryFolderId` + indexes | `SchemaRepair` columns, `LibraryIndexSetup` indexes |
| 3.9 | `videos_fts` virtual table + 3 triggers, background rebuild | `LibraryIndexSetup` |
| 3.11 | `Videos.DurationSeconds` + backfill; indexes on `DurationSeconds`, `FileSizeBytes`, `UploadDate` | `SchemaRepair` column, `LibraryIndexSetup` backfill and indexes |
| 3.14 | `Videos.IsNew`, `NewSince` + index | `SchemaRepair`, `LibraryIndexSetup` |
| 3.15 | `Videos.IsWatchLater`, `WatchLaterSince`, `IsBookmarked`, `BookmarkedAt` + 2 indexes | `SchemaRepair`, `LibraryIndexSetup` |
| 3.12 | `SavedSearches` filter stored as JSON in the existing column | none (data format, versioned) |

Every one of these is additive. A user going back to v0.3.16 keeps a working database: the old app ignores the extra columns; the FTS table and triggers stay and keep working, because they need nothing from the app.
