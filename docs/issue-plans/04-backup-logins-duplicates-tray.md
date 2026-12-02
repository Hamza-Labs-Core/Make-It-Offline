# Issue plan 04: Backups, site logins, duplicate warnings, tray and notifications

**Source:** `docs/feature-parity-report.md` gaps L16, I2–I4, D18, D39, L21, U8, U9 (report items 5, 11, 12).
**Code checked:** `release/v0.3.16-beta` at `73b60a2`, plus the unmerged v0.3.16 work that adds `Services/AppLog.cs` and `Views/Controls/LogActions.axaml` (T3 checkpoint `1c8d7e2`; not yet on any branch head). Read only; no real user data was opened.
**Format:** one epic and 13 stories, each meant to be one PR. Sizes: S = up to 2 days, M = up to a week, L = longer.

---

## Epic: Keep the library safe, sign in to sites, warn about duplicates, live in the tray

**Problem.** A Tartube user expects four things this app does not give them yet:

1. **Backups.** Tartube copies its database when it saves it (never / one backup / daily / every save). Make-It-Offline has no backups at all, and its own self-update runs database migrations with no copy taken first. The "Export Data" button writes a file that nothing can read back.
2. **Site logins.** Tartube lets you set a username and password for sites that need them. Here, `CredentialService` and `SiteCredentialRepository` exist, but `ICredentialService` is never registered, so `DownloadService._credentialService` is always `null` (`Services/DownloadService.cs:1042`). The stored passwords are also encrypted with a key anyone can rebuild (see L1).
3. **Duplicate warnings.** `DuplicateDetectionService` and the queue's warning logic (`ViewModels/QueueViewModel.cs:277-300`, `SkipDuplicate`, download-anyway) are written, but `MainWindowViewModel` passes `null` (`ViewModels/MainWindowViewModel.cs:366`) and `QueueView.axaml` has no warning UI.
4. **Tray and notifications.** Tartube has a tray icon with a menu, close-to-tray, and desktop notifications. Here there is no `TrayIcon`, and notifications are only in-app toasts (`Services/NotificationService.cs`).

**Goal.** Close L16, I3/I4, D18, D39, L21, U8 and U9 by wiring in the existing code first and writing new code only where nothing exists.

**Out of scope.** Multiple databases (L17), cloud sync, CSV/plain-text export (I3 is left for the export UI story to add later), two-factor login prompts, livestream notifications (belongs with D25).

**Stories**

| # | Story | Size | Depends on |
|---|---|---|---|
| B1 | ✅ Automatic database backups at startup | M | none |
| B2 | ✅ Backups section in Settings: mode, count, Back up now, Open backups folder | S | B1 |
| B3 | ✅ Restore the database from a backup | M | B1, B2 |
| B4 | ✅ One export format that includes folders and extra URLs | M | none |
| B5 | ✅ Restore the library from an export file | M | B4 |
| L1 | ✅ Keep site passwords in the operating system's secret store | M | none |
| L2 | ✅ Use site logins when downloading, without exposing the password | S | L1 |
| L3 | ✅ Site logins in Settings, and a "needs login" prompt on failed downloads | M | L2 |
| D1 | ✅ Warn before adding a video that is already in the library or queue | S | none |
| D2 | ✅ Find duplicate videos in the library | M | D1 |
| N1 | ✅ Error toasts get Copy / Copy log / Open log folder | S | v0.3.16 LogActions merged |
| T1 | ✅ System tray icon with a menu, minimise and close to tray | M | none |
| T2 | ✅ Operating-system notifications for finished, failed and new videos | M | N1, T1 (only for the "only when hidden" rule) |

✅ = done (B1–B3 on branch `feat/backups`, the others on `feat/safety-logins-tray`).

Suggested order: D1 and N1 first (cheap, mostly wiring), then L1 → L2 → L3, B1 → B2 → B3, B4 → B5, T1 → T2, D2 last.

---

## Fits with existing work (v0.3.10 to v0.3.16)

Every story must build on these and must not break them. Each story's "Must not break" line points back here.

| Recent work | Where | Stories that touch it | Rule |
|---|---|---|---|
| Channel and playlist download folders | `Channel.DownloadFolder`, `Playlist.DownloadFolder`, `Data/LibraryFolderRepair.cs`, `Import/TartubeLocator`, `VideoRepository.GetChannelFolderAsync`, `DownloadService.OrganizeOutputPath` | B1, B3, B4, B5, D1, D2 | Backups copy them as part of the database. Exports must now carry `DownloadFolder` for channels and playlists (today `ExportChannel`/`ExportPlaylist` in `Models/LibraryExport.cs` drop them). A restore must never empty a folder that is set. `LibraryFolderRepair.FillMissingFoldersAsync` runs at startup (`InitializationService.cs:202`) **after** B1's backup and **after** B3's swap, so a restored database gets its folders filled the same way. |
| `MisplacedVideoMover` (moves videos and their side files; records subtitles, thumbnails, info files) | `Data/MisplacedVideoMover.cs`, `SubscriptionsViewModel.CreateMover` | B3, B5, D2 | A restore or import never starts the mover by itself; file paths in an old backup may no longer match the disk. D2 never deletes or moves files; "remove duplicate" only removes the library row unless the user ticks "also delete files", and then it removes the side files the mover records (`Video.ThumbnailFilePath`, `InfoJsonPath`, `SubtitleFiles`) the same way the mover finds them. |
| Several URLs per channel | `Channel.ExtraUrls`, `Channel.AllUrls` | B4, B5, D1 | Export and import carry `ExtraUrls`. Duplicate checks match a channel by any of `AllUrls`. |
| Each channel check is its own operation with Download All | `SubscriptionsViewModel`, `BackgroundJobService` | D1, T1, T2 | D1's warning is for the Add Download dialog only; Download All keeps its own "already downloaded" rule and is not slowed by a per-video prompt. T2 notifies once per finished check ("12 new videos in Channel X"), not per video. The tray's "Check all subscriptions" starts the same per-channel operations. |
| Update yt-dlp button | Settings, v0.3.10 | B2, L3 | New Settings sections go below it; do not move it. L3's "test login" uses the same `YtDlpPath`. |
| Downloads list shows channel and playlist | `DownloadItem.Source`, `DownloadQueueManager`, `VideoRepository` lookup | D1, T2 | D1's warning names the match's channel and playlist with the same lookup. T2's notification text uses `DownloadItem.Source` ("Title — Channel: X"). |
| Open folder buttons in Subscriptions | `SubscriptionsViewModel`, `SystemShell` | B2, D1, D2 | "Open backups folder" and "Open folder" on duplicate matches use the same open-nearest-existing-parent behaviour and `SystemShell.Start`. |
| Shared `LogActions` control and `AppLog` | `Views/Controls/LogActions.axaml`, `Services/AppLog.cs` (unmerged v0.3.16 work) | N1, B1–B5, L2, L3, T2 | Every error or result message these stories add shows `LogActions` (Copy / Copy log / Open log folder). Do not write new copy-log or open-log code. |
| CLI test harness and `CoverageTests` | `tests/MakeItOffline.Cli.Tests/{AppFixture,Tour,CoverageTests}.cs` | all UI stories | Every new control in `Views/**/*.axaml` must be reached by `Tour` or a CLI test. Do not add entries to `CoverageTests.Unreachable` to get green. |
| `SystemShell` suppresses external programs in tests | `Services/SystemShell.cs`, `MAKEITOFFLINE_NO_EXTERNAL` | B2, L1, T1, T2 | OS secret-store CLIs (`security`, `secret-tool`), OS notifications and the tray must not run when `SystemShell.IsSuppressed`; record what would have happened (like `SystemShell.LastOpened`) so tests can assert it. |
| Test data isolation | `AppPaths.DataRootVariable` (`MAKEITOFFLINE_DATA_ROOT`) | B1–B5, L1 | Backups, staged restores and the fallback key file live under `AppPaths.LocalRoot`, so tests never touch real data. |
| Self-update | `AppUpdateService`, `AppUpdateApplier` | B1, B3 | B1 backs up before migrations so an update cannot lose the library. B3 reuses the updater's relaunch approach. |

---

## Backups and restore

### B1. Automatic database backups at startup — **M** — ✅ Done

**As built.** `Services/BackupService.cs` (`IBackupService`), `Models/BackupSettings.cs`. `PrepareDatabaseAsync` runs in `InitializationService.InitializeDatabaseAsync` before `DatabaseService` is resolved, so before any `DbContext` opens the file. "Before a schema change" means a pending migration (found by comparing the `[Migration]` ids in the assembly with `__EFMigrationsHistory`) **or** a table/column `SchemaRepair` would add (`SchemaRepair.FindMissingPartsAsync`, a dry run against a model-only context, `MakeItOfflineDbContext.CreateModelOnly`). Names: `...-before-<Migration>.db` or `...-before-schema-change.db`. The mode's own backup (`RunScheduledBackupAsync`) runs in the background after the database is open. `Back up now` backups are named `...-manual.db` and are kept up to `KeepCount`. Failures show an error toast with "Open log folder" and stay in Settings → Backups with `LogActions`; the toast itself gets `LogActions` with N1.

**Problem.** If the database is damaged, or an update's migration goes wrong, the whole library (channels, folders, history) is lost. Tartube users are used to an automatic backup copy.

**Acceptance criteria**
- A `BackupService` writes a copy of `makeitoffline.db` to `<LocalRoot>/Make-It-Offline/backups/makeitoffline-YYYYMMDD-HHmmss.db`.
- The copy is made with SQLite's online backup API (`SqliteConnection.BackupDatabase`), never `File.Copy`, because the database runs in WAL mode (`DatabaseService.cs:70`) and a plain copy can miss committed pages.
- Modes, Tartube-style, in `AppSettings.Backup`: `Off`, `KeepOne` (default), `Daily` (one per day), `EveryStart`. `KeepCount` (default 5) prunes the oldest for `Daily`/`EveryStart`.
- A backup is always made before `MigrateAsync` when there are pending migrations, whatever the mode (except `Off`), named `...-before-<migration>.db`, and never pruned by `KeepCount` within 30 days.
- Runs in `InitializationService.InitializeDatabaseAsync` before `dbService.InitializeAsync()`; startup time grows by no more than the copy itself, and the daily copy runs in the background after the window shows.
- A failed backup never blocks startup: it logs an error and shows a warning toast with `LogActions`.
- Each backup is checked with `PRAGMA integrity_check` on the copy; a bad copy is deleted and reported.

**Files**
- New: `Services/BackupService.cs`, `Services/IBackupService.cs`, `Models/BackupSettings.cs`.
- Change: `Models/AppSettings.cs` (add `Backup`), `Services/InitializationService.cs`, `Services/DatabaseService.cs` (expose `HasPendingMigrationsAsync`), `App.axaml.cs` (register).
- Reuse: `MakeItOfflineDbContext.GetDatabasePath()`, `AppPaths.LocalRoot`, `ILoggerService`, `INotificationService`.

**Tests (write first)**
- `tests/MakeItOffline.Tests/Services/BackupServiceTests.cs`: backup of a temp SQLite file with WAL writes not yet checkpointed contains those rows; each mode creates or skips correctly given a fake clock; pruning keeps `KeepCount` newest and keeps before-migration backups; failure (read-only folder) returns a failed result and logs, no throw; integrity check rejects a truncated file.
- `InitializationServiceTests`: backup runs before migration; a pending migration forces a backup.
- `SettingsServiceTests`: an old `settings.json` without `Backup` loads with defaults.

**Risks.** Large libraries: the online backup copies the whole file, so run the daily copy off the UI thread. Disk space: show the backups folder size in B2. Backups contain site logins (encrypted by L1; they will not decrypt on another machine, which is intended).

### B2. Backups section in Settings — **S** — ✅ Done

**As built.** `ViewModels/Settings/BackupSettingsViewModel.cs`, exposed as `MainWindowViewModel.Backups`; section at the end of Data Management in `Views/SettingsView.axaml`. The summary line shows the last backup, how many there are and the folder size.

**Problem.** Users cannot see or change backup behaviour, or make a backup before a risky change.

**Acceptance criteria**
- Settings (`Views/SettingsView.axaml`, in Data Management, below Update yt-dlp) shows: Backup mode (ComboBox), Keep (NumericUpDown, hidden when mode is not Daily/EveryStart), last backup time and folder size, **Back up now**, **Open backups folder**.
- Back up now shows success or failure with `LogActions`.
- Open backups folder uses `SystemShell.Start`, like Subscriptions' Open folder.
- Settings survive Save (same pattern as `SettingsTests.Theme_ShouldApplyAndSurviveSave`).

**Files.** `Views/SettingsView.axaml`, `Views/SettingsView.axaml.cs` or the settings view model in `MainWindowViewModel`, `Services/BackupService.cs` (sizes, list).

**Tests**
- Unit: view model commands call `IBackupService` and set status text.
- CLI `tests/MakeItOffline.Cli.Tests/SettingsTests.cs`: `set "Backup mode" Daily` → Save → `ReadSettings().Backup.Mode == Daily`; `click button:"Back up now"` → a file appears under the fixture's `Local/Make-It-Offline/backups`; `click button:"Open backups folder"` → `SystemShell.LastOpened` names that folder.
- `Tour.SettingsAsync` visits every new control so `CoverageTests` passes.

### B3. Restore the database from a backup — **M** — ✅ Done

**As built.** `Views/RestoreBackupDialog.axaml` + `ViewModels/RestoreBackupViewModel.cs`; `BackupService.CheckAsync`/`StageRestoreAsync`/`ApplyPendingRestoreAsync`; `Services/AppRestart.cs` starts the app again with `--wait-for-exit <pid>` so the new instance waits until the old one has closed the database (`Program.Main`). If the current library cannot be backed up, or the swap fails, the old database is put back, the staged file is removed (no retry loop at every start) and the user is told. Under `SystemShell.IsSuppressed` the restart is only recorded and the app closes; the CLI test then starts it again on the same data root.

**Problem.** A backup is useless if the only way back is renaming files by hand while the app is closed.

**Acceptance criteria**
- Settings → Backups → **Restore from backup…** lists backups (date, size, app version or migration) and lets the user also pick any `.db` file.
- Before restoring, the chosen file is checked: `PRAGMA integrity_check`, it has `__EFMigrationsHistory`, and its newest migration is not newer than this app knows. A too-new or broken file is refused with a clear message.
- Confirmation says what will be replaced and that the app will restart.
- The restore is staged: the file is copied to `backups/pending-restore.db` and the app restarts. On the next start, before any `DbContext` opens, the current database is backed up as `...-before-restore.db`, then replaced (including removing `-wal`/`-shm`), then migrations run as usual, then `LibraryFolderRepair` runs.
- If the swap fails, the old database stays and the user is told on start, with `LogActions`.
- The download queue is paused before restart; the restored queue is what the backup had.

**Files.** `Services/BackupService.cs` (`ValidateAsync`, `StageRestoreAsync`, `ApplyPendingRestoreAsync`), `Services/InitializationService.cs` (apply before database init), `App.axaml.cs` (restart helper; reuse how `AppUpdateService` relaunches the executable), `Views/SettingsView.axaml`, new `Views/RestoreBackupDialog.axaml`.

**Tests**
- Unit: validate accepts a good file, rejects truncated, rejects a file with an unknown newer migration; apply pending restore swaps files and keeps a before-restore copy; a failed swap leaves the original intact; `-wal`/`-shm` are removed.
- CLI: open the dialog, see listed backups made by B2's Back up now, cancel; a restore test that stages, restarts the fixture app and checks a channel added after the backup is gone. Tour opens the dialog for coverage.

**Risks.** Restarting in the CLI harness; if the fixture cannot relaunch, test `ApplyPendingRestoreAsync` by starting a fresh fixture instance on the same data root. Restored file paths may not match the disk: the Library already shows missing files; do not run `MisplacedVideoMover` automatically.

### B4. One export format that includes folders and extra URLs — **M** — ✅ Done

**As built.** `Services/LibraryExportService.cs` (format 2.0, registered in DI) is the only writer; `ViewModels/Settings/DataTransferViewModel.cs` runs Export Data from Settings → Data Management and shows the result with `LogActions`. `ExportChannel` carries `DownloadFolder`, `ExtraUrls`, `VpnRoute`; `ExportPlaylist` carries `DownloadFolder`, `VpnRoute`; new `Folders`, `DownloadRules`, `ScheduledDownloads` lists. Settings and site logins stay out. The old `ExportService` writer is gone; `Services/LegacyExportFormat.cs` only reads its files.

**Problem.** "Export Data" (`SettingsView.axaml.cs:95`, `ExportService`) writes a format nothing reads, while `LibraryExportService` writes a different one that can be imported but is unreachable. Neither keeps channel download folders or extra channel URLs, so an export cannot rebuild the library as it is now.

**Acceptance criteria**
- Export Data uses `ILibraryExportService.ExportLibraryAsync`; `LibraryExportService` is registered in DI.
- `ExportChannel` gains `DownloadFolder` and `ExtraUrls`; `ExportPlaylist` gains `DownloadFolder`. The export format version goes up and the importer accepts the old version.
- Anything `ExportService` exported that `LibraryExport` lacks (folders, download rules, scheduled downloads) is added, so no data is lost by switching.
- Site logins are never exported, not even encrypted.
- Success and failure show a message with the file path and `LogActions`; today success only logs.
- `ExportService` is removed once nothing uses it (keep a reader for its files in B5).

**Files.** `Models/LibraryExport.cs`, `Services/LibraryExportService.cs`, `Services/ExportService.cs` (remove writer), `Views/SettingsView.axaml(.cs)`, `App.axaml.cs`.

**Tests**
- `LibraryExportServiceTests`: round trip keeps `DownloadFolder`, `ExtraUrls`, playlist folder, folders, rules, schedules; export contains no `SiteCredential` data; a version-1 file still imports.
- CLI `SettingsTests`: click Export Data with a scripted save path (the harness's file-picker hook used by existing tests via `FilePickers`), then read the JSON and check a channel's `DownloadFolder`.

### B5. Restore the library from an export file — **M** — ✅ Done

**As built.** `Views/ImportDataDialog.axaml` + `ImportDataViewModel` (in `DataTransferViewModel.cs`): file summary from `GetExportMetadataAsync`, Skip existing / Update existing / Replace, `BackUpNowAsync` first (no backup, no import), counts with `LogActions`. Reads format 1.0, 2.0 and old `ExportService` files; channels match by `AllUrls`; a set folder is never blanked. The screens reload after an import.

**Problem.** Users who exported their library, or who move to a new computer, cannot bring it back.

**Acceptance criteria**
- Settings → Data Management → **Import Data…** opens a file, shows `GetExportMetadataAsync` (date, counts, app version) and asks how to merge: Skip existing (default), Update existing, Replace.
- Imports `LibraryExport` files (both versions) and files written by the old `ExportService`.
- Shows counts of imported, skipped, updated and failed items, with `LogActions`.
- A database backup (B1 `Back up now`) is made before the import starts.
- Channel matching uses `Channel.AllUrls`, so a channel known by an extra URL is not added twice; an existing `DownloadFolder` is never overwritten with an empty one.

**Files.** `Services/LibraryExportService.cs` (old-format adapter, `AllUrls` matching), new `Views/ImportDataDialog.axaml` and view model, `Views/SettingsView.axaml`.

**Tests**
- Unit: each merge strategy; old-format file; `ExtraUrls` match; folder not blanked; backup requested first.
- CLI: Import Data with a test file in the fixture root → channel visible in Subscriptions with its folder; Tour reaches the dialog.

---

## Site logins

### L1. Keep site passwords in the operating system's secret store — **M** — ✅ Done

**As built.** `Services/Secrets/`: `SecretStore` (scheme prefixes, fallback warning), `WindowsDpapiProtector`, `MacKeychainProtector` (Security framework P/Invoke), `LinuxSecretServiceProtector` (libsecret's `secret-tool`, the password on stdin, never on a command line, instead of a D-Bus library), `FileKeyProtector` (AES-GCM, key file 0600) and `LegacyCredentialCipher` (reads old values only). `CredentialService.MigrateLegacyPasswordsAsync` runs at startup (`InitializationService.PrepareSiteLoginsAsync`). Tests and isolated data roots always use the key file under their own root.

**Problem.** `CredentialService` encrypts with AES using a key and a fixed IV made from `MachineName + UserName` (`Services/CredentialService.cs:21-37`). Anyone who copies the database and knows those two names can read every password. This must be fixed before logins are shown to users.

**Acceptance criteria**
- New `ISecretProtector` with `Protect(string) → string` and `Unprotect(string) → string`, and one implementation per OS:
  - **Windows:** DPAPI, `ProtectedData.Protect` with `DataProtectionScope.CurrentUser` and an app-specific entropy (package `System.Security.Cryptography.ProtectedData`). Only the same Windows user can decrypt.
  - **macOS:** Keychain. The database keeps only a random reference; the password is a generic-password item (service `Make-It-Offline`, account = reference) written and read through the Security framework (P/Invoke `SecItemAdd`/`SecItemCopyMatching`), not by passing the secret on a `security` command line.
  - **Linux:** Secret Service (GNOME Keyring / KWallet) over D-Bus (`org.freedesktop.secrets`, e.g. via `Tmds.DBus.Protocol`), same reference scheme.
  - **Fallback** (Linux with no Secret Service, or any failure to reach the store): AES-GCM with a random 256-bit key in `<LocalRoot>/Make-It-Offline/keys/credentials.key` created with user-only permissions (`File.SetUnixFileMode` 0600 on Unix), a random nonce per value, and a one-time warning that passwords are protected less well.
- Stored values carry a scheme prefix (`dpapi:`, `keychain:`, `secretservice:`, `aesgcm:`). Values without a prefix are the old format: they are read once with the old key, re-protected with the new scheme, and saved (migration on first start).
- Deleting a login also deletes its Keychain / Secret Service item.
- Passwords are never logged, never put in exceptions, and are cleared from view models after saving.
- When `SystemShell.IsSuppressed` or the data root is overridden (tests), the fallback file protector is used, so tests never touch the real Keychain or keyring.

**Files.** New `Services/Secrets/ISecretProtector.cs`, `WindowsDpapiProtector.cs`, `MacKeychainProtector.cs`, `LinuxSecretServiceProtector.cs`, `FileKeyProtector.cs`, `SecretProtectorFactory.cs`. Change `Services/CredentialService.cs` (use the protector; keep the `ICredentialService` interface so `DownloadServiceAuthTests` still compile), `Models/Data/SiteCredential.cs` (doc comment), `App.axaml.cs`.

**Tests (write first)**
- `tests/MakeItOffline.Tests/Services/Secrets/FileKeyProtectorTests.cs`: round trip; two encryptions of one value differ; tampered value fails; key file created with 0600 on Unix.
- `WindowsDpapiProtectorTests` marked to run only on Windows; Keychain and Secret Service tests behind an opt-in trait (`[Trait("Category","OsSecretStore")]`) so CI does not touch real stores.
- `CredentialServiceTests`: old-format value is migrated and re-saved; password never appears in captured logs; delete removes the protector item.

**Risks.** A database restored on another machine or user cannot decrypt (DPAPI/Keychain are per user): show "Re-enter password for <site>" instead of failing downloads. Linux without a keyring falls back silently unless warned, so the warning is required. macOS P/Invoke needs testing on the signed app bundle.

### L2. Use site logins when downloading, without exposing the password — **S** — ✅ Done

**As built.** `ICredentialService` and `DownloadService` are registered with explicit factories. `DownloadService.ApplyAuthenticationOptions` writes a per-download `yt-dlp.conf` via `Services/LoginConfigFiles.cs` (`<LocalRoot>/Make-It-Offline/temp/logins/<id>`, user-only), passes `--config-locations` to the download, metadata and dub runs, and deletes it in `finally`; leftovers are removed at startup. yt-dlp output is redacted (`DownloadOutput.Secret`, `LoginConfigFiles.Redact`). A password that cannot be decrypted on this computer shows a one-time "Re-enter the password" notice.

**Problem.** Even with logins stored, downloads never use them, because `ICredentialService` is not registered.

**Acceptance criteria**
- `ICredentialService` is registered in `App.axaml.cs`; `DownloadService` (DI singleton) receives it. Check which of its two constructors DI picks, and make the DI one explicit with a factory so the credential service and VPN manager both arrive.
- The password is not passed as `--password` on the yt-dlp command line, where other local users can see it in the process list. Instead write a temporary yt-dlp config file containing `--username` and `--password` (user-only permissions, in a per-download temp folder under `LocalRoot`), pass `--config-locations <file>`, and delete it when the download ends, including on cancel and crash recovery at next start.
- Cookie-file logins keep using `options.Cookies` (`DownloadService.cs:1389-1406`); a login's cookies file wins over the global browser-cookies setting only for that site.
- Logs say "using login for <domain>" without the username's password; yt-dlp output lines are scanned and any echo of the password is replaced with `***` before logging.

**Files.** `App.axaml.cs`, `Services/DownloadService.cs` (`ApplyCredentialsAsync` region near 1363), `Services/IYtDlpRunner.cs` if the runner builds arguments.

**Tests**
- `DownloadServiceAuthTests`: password not in the argument list; config file exists during the run with the password and is deleted after success, failure and cancel; leftover files are removed at startup; cookies login sets `Cookies`.
- `tests/FakeYtDlp` records its arguments (`FAKE_YTDLP_LOG`); a CLI test adds a login through L3 (or seeds one in the fixture database) and checks the log has `--config-locations` and no password.

**Must not break.** Per-job VPN routes and `OrganizeOutputPath` arguments built in the same method.

### L3. Site logins in Settings, and a "needs login" prompt — **M** — ✅ Done

**As built.** `Views/Settings/SiteLoginsPanel.axaml` + `ViewModels/Settings/SiteLoginsViewModel.cs` (a block in `SettingsView.axaml`, for the settings overhaul to move). Failed rows with `AuthRequired` show **Add login** (`DownloadItem.NeedsLogin`), and `DownloadAlerts` raises an error toast with Add login and `LogActions`; both open the form with the domain filled in.

**Problem.** There is no way to add, change or remove a login, and when a download fails because a site needs one, the user is not told what to do.

**Acceptance criteria**
- Settings → **Site logins** lists logins: site, username, method (password / cookies file), enabled. Add, Edit, Remove, Enable toggle.
- The add/edit form has Site (accepts a URL; `ExtractDomain` turns it into the domain), Username, Password (`PasswordChar`, reveal toggle), or Cookies file (file picker). The saved password is never shown again; editing leaves it unchanged unless a new one is typed.
- When a download fails with `YtDlpErrorType.AuthRequired` (`DownloadService.cs:1871`), the queue row and the error toast say "This site needs a login" with an **Add login** button that opens the form with the site filled in, plus `LogActions`.
- If L1 had to fall back, the section shows the warning text.

**Files.** New `Views/Settings/SiteLoginsPanel.axaml(.cs)`, `ViewModels/Settings/SiteLoginsViewModel.cs`; change `Views/SettingsView.axaml`, `Views/QueueView.axaml`, `ViewModels/QueueViewModel.cs`, `Services/ErrorMessageProvider.cs`.

**Tests**
- Unit `SiteLoginsViewModelTests`: add with URL stores domain; edit without password keeps the old one; remove calls delete; validation messages for empty site or username.
- CLI `SettingsTests`: add a login, see it listed, the database row's password does not contain the plain text, remove it. `QueueTests`: FakeYtDlp returns the "account credentials" error → row shows "Add login" → clicking opens the form with the domain. Tour visits the panel and form.

---

## Duplicate warnings

### D1. Warn before adding a video that is already in the library or queue — **S** — ✅ Done

**As built.** `DuplicateDetectionService` (registered) checks the library by URL and video ID, the download queue, and channel `AllUrls`. The Add URL dialog in `QueueView.axaml` shows the warning with Download anyway / Skip / Open folder; the main window's Add Download dialog hands a duplicate to it. Batch add, Download All and playlists are unchanged.

**Problem.** Pasting a URL that was already downloaded, or is already waiting, downloads it again and wastes time and disk.

**Acceptance criteria**
- `IHashService`/`HashService` and `IDuplicateDetectionService` are registered; `MainWindowViewModel` passes the service to `QueueViewModel` instead of `null` (line 366).
- The Add Download dialog in `QueueView.axaml` shows the existing `DuplicateWarningMessage` with the match's title, its channel and playlist (same lookup as `DownloadItem.Source`), and where its file is, with **Download anyway**, **Skip** and **Open folder** (via `SystemShell`).
- The check also covers items already in the queue (`DownloadQueueManager`), matched by video ID, not only the URL text.
- The check takes under 100 ms for a library of 10,000 videos (index on video ID; no file hashing at this stage).
- Channel URLs are compared using `Channel.AllUrls`.

**Files.** `App.axaml.cs`, `ViewModels/MainWindowViewModel.cs`, `ViewModels/QueueViewModel.cs`, `Views/QueueView.axaml`, `Services/DuplicateDetectionService.cs` (queue lookup), `Data/Repositories/VideoRepository.cs` (find by video ID if missing).

**Tests**
- `DuplicateDetectionServiceTests`: matches by video ID across `youtu.be`/`watch?v=` forms; queued item counts as a duplicate; 10,000-video timing test in `Performance`.
- `QueueViewModelTests`: duplicate → warning shown and nothing queued; Download anyway queues; Skip clears.
- CLI `QueueTests`: seed a downloaded video in the fixture DB, add its URL → warning text names the channel; click Download anyway → queued; again → Skip → not queued; Open folder → `SystemShell.LastOpened`. Tour shows the warning once.

**Must not break.** Channel check Download All and playlist download keep their current behaviour (no prompts).

### D2. Find duplicate videos in the library — **M** — ✅ Done

**As built.** `Services/LibraryDuplicateFinder.cs`, `Views/DuplicatesView.axaml` + `ViewModels/DuplicatesViewModel.cs`, opened by Library → **Find duplicates**. Groups by video ID, and optionally by file hash (only files of a shared size without a stored hash; hashes are saved; cancellable). Remove from library, with Also delete files after a confirmation (video, thumbnail, info file, subtitles).

**Problem.** After importing from Tartube, the same video can sit in two channels or folders (L21). There is no way to find them.

**Acceptance criteria**
- Library → **Find duplicates** lists groups of videos with the same video ID, or the same `FileHash` when both have files. Hashing runs in the background with progress, only for files with no stored hash, and can be cancelled.
- Each group shows title, channel, folder and size, with **Open folder**, **Remove from library** and an opt-in **Also delete files**, which deletes the video and its recorded side files (thumbnail, `.info.json`, subtitles) the way `MisplacedVideoMover` lists them, after a confirmation.
- Results and errors use `LogActions`.

**Files.** `Services/DuplicateDetectionService.cs` (group query), `Services/HashService.cs`, new `Views/DuplicatesView.axaml` and view model, `Views/LibraryView.axaml`, `Data/Repositories/VideoRepository.cs`.

**Tests.** Unit: grouping by ID and hash; hashing skips hashed files; delete removes side files and nothing else, using temp folders. CLI: seed two rows with one video ID → dialog lists one group; remove one; Tour opens the view.

**Risks.** Hashing large libraries on network drives is slow: hash only on request and store results.

---

## Notifications and tray

### N1. Error toasts get Copy / Copy log / Open log folder — **S** — ✅ Done

**As built.** `AppNotification.Details`/`LogText`/`HasLogActions`; `ShowError`/`ShowWarning` overloads with details; `NotificationToastView.axaml` shows `LogActions` for errors and warnings.

**Problem.** An error toast tells the user something failed but gives no way to send the details. The v0.3.16 work added `LogActions` to dialogs and the queue but not to toasts.

**Acceptance criteria**
- `AppNotification` gains optional `Details` text. Error and warning toasts in the notification host show `LogActions` with `Text = Details ?? Message`.
- `ShowError`/`ShowWarning` overloads accept details (e.g. the exception message and log time).

**Files.** `Models/AppNotification.cs`, `Services/INotificationService.cs`, `Services/NotificationService.cs`, the notification host view (`ViewModels/NotificationHostViewModel.cs` and its `.axaml`).

**Tests.** `NotificationServiceTests` for details; CLI test triggers a known error (e.g. Update yt-dlp with the fake failing) and clicks Copy log in the toast. Tour already reaches `LogActions` elsewhere; make sure the toast instance is reached too.

**Depends on.** v0.3.16's `AppLog`/`LogActions` being merged.

### T1. System tray icon with a menu, minimise and close to tray — **M** — ✅ Done

**As built.** `Services/Tray/TrayIconController.cs` (Avalonia `TrayIcon` + `NativeMenu`, created from code, so no icon exists in tests or without a tray), `Services/Tray/AppTrayHost.cs`, `ViewModels/TrayViewModel.cs` (commands runnable as `vm run Tray.<Command>`), `Models/WindowSettings.cs` (`AppSettings.Window`). Closing or minimising hides the window only when a tray exists; File → Exit and tray Quit always quit. One-time "Still running in the tray" notice.

**Problem.** Downloads and subscription checks can run for hours, but the window must stay open on the taskbar. Tartube users expect a tray icon.

**Acceptance criteria**
- Avalonia `TrayIcon` (in `App.axaml` `TrayIcon.Icons`) with the app icon, a tooltip showing active downloads ("3 downloading, 12 queued"), and a `NativeMenu`: Show/Hide window, Add download…, Pause all, Resume all, Check all subscriptions, Open downloads folder, Quit.
- Settings → Appearance or a new "Window" group: Show tray icon (default on), Minimise to tray, Close to tray (default off). Close to tray hides the window instead of quitting; Quit from the tray runs the normal `OnShutdownRequested`.
- Clicking the tray icon shows and focuses the window.
- The first time the window is closed to the tray, a one-time notice says the app is still running.
- No tray icon is created in tests (`SystemShell.IsSuppressed`) or headless runs; the menu actions are view model commands the CLI can run by name.

**Files.** `App.axaml`, `App.axaml.cs` (`ShutdownMode` = `OnExplicitShutdown` when close-to-tray), `Views/MainWindow.axaml.cs` (`Closing`, `WindowState`), new `ViewModels/TrayViewModel.cs`, `Models/AppSettings.cs`, `Views/SettingsView.axaml`.

**Tests**
- Unit `TrayViewModelTests`: tooltip text from queue counts; commands call `DownloadQueueManager` pause/resume and the per-channel check; close-to-tray decision.
- CLI: set Close to tray, close the window via command, app still answers `tree`; run tray commands by name (`CoverageTests.EveryCommandWithoutAControl_ShouldBeRunnableByName` covers them); Tour toggles the new settings.

**Risks.** Linux needs a StatusNotifierItem host (GNOME needs the AppIndicator extension); if none, hide the setting's effect and never hide the window to a tray that does not exist. macOS shows it in the menu bar; keep the Dock icon.

### T2. Operating-system notifications for finished, failed and new videos — **M** — ✅ Done

**As built.** `Services/DesktopNotifications/`: `DesktopNotificationGate` (per-event switches, only-when-in-background, at most one per 5 s with merging, `LastNotified`, a click shows the window on its screen) and `DesktopNotifiers` (Windows toast via PowerShell/WinRT, macOS `osascript`, Linux `notify-send`; scripts and text on stdin; none when `SystemShell.IsSuppressed`). `NotificationService.ShowEvent` is the one entry point (reusable for livestream alerts); `Services/DownloadAlerts.cs` hooks `IDownloadQueueManager.DownloadEnded` and `ChannelCheckRunner.NewVideosFound` (one summary per check). `Models/NotificationSettings.cs` (`AppSettings.Notifications`).

**Problem.** When the window is hidden or another app is in front, the user does not know a download finished, failed, or that a channel has new videos. In-app toasts are invisible then.

**Acceptance criteria**
- New `IDesktopNotifier` used by `NotificationService`: one place raises a notification, it shows as a toast and, when enabled, as an OS notification.
  - **Windows:** toast notification via a library that works on plain `net9.0` (evaluate `DesktopNotifications.Avalonia`); fall back to the tray balloon from T1.
  - **macOS:** `UNUserNotificationCenter` when the app bundle is signed; otherwise `osascript -e 'display notification …'` through `SystemShell`.
  - **Linux:** `org.freedesktop.Notifications` over D-Bus (same D-Bus library as L1).
- Settings → Notifications: on/off, and per event: download finished, download failed, new videos found by a check, backup failed. Option "Only when the window is hidden or not focused" (default on).
- Text uses `DownloadItem.Source` ("Title — Channel: X"); a finished channel check sends one summary, not one per video. Clicking the notification shows the window on the Queue or Subscriptions screen.
- Failure notifications say to open the app for details; the in-app toast carries `LogActions` (N1).
- Suppressed when `SystemShell.IsSuppressed`; the notifier records `LastNotified` for tests.

**Files.** New `Services/DesktopNotifications/*.cs`, change `Services/NotificationService.cs`, `Services/DownloadQueueManager.cs` or `BackgroundJobService` (event hooks), `SubscriptionsViewModel`/`BackgroundPollingService` (check summary), `Models/AppSettings.cs`, `Views/SettingsView.axaml`.

**Tests**
- Unit: rules for when to notify (focus, per-event toggles); one summary per check; text includes `Source`.
- CLI: run a FakeYtDlp download with the window marked unfocused → `LastNotified` has the title and channel; per-event toggle off → nothing. Tour visits the Notifications settings.

**Risks.** The Windows toast library may require a Windows-specific target framework or an AUMID/shortcut; spike first and keep the tray balloon as fallback. Do not flood: rate-limit to one notification per 5 seconds, merging the rest.

---

## Cross-cutting definition of done

- Tests written first; `dotnet build` with no warnings; `dotnet test` green for `MakeItOffline.Tests` and `MakeItOffline.Cli.Tests`; `CoverageTests` green without new `Unreachable` entries.
- Logging at entry/exit of each new service method; no password, cookie value or full yt-dlp command line with secrets in logs.
- `CHANGELOG.md`, `docs/releases/<version>.md`, `docs/user-guide.md` updated; `docs/feature-parity-report.md` rows moved to Done.
- No TODO comments.
- Never tested against the real library, database, `O:\`/`Y:\` drives or download folders; only the fixture's `MAKEITOFFLINE_DATA_ROOT`.
