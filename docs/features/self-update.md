# Application Self-Update Specification & Design

Make-It-Offline checks GitHub Releases for newer versions of the application, downloads and verifies the matching platform archive, stages the release safely, and replaces the running installation across Windows, macOS, and Linux with automatic backup and rollback.

## 1. Goals & Non-Goals

### Goals
- **Cross-platform self-update** for all four published targets:
  - Windows x64 (`MakeItOffline-Windows-x64.zip`)
  - Linux x64 (`MakeItOffline-Linux-x64.tar.gz`)
  - macOS Intel (`MakeItOffline-macOS-x64.tar.gz`)
  - macOS Apple Silicon (`MakeItOffline-macOS-arm64.tar.gz`)
- **Semantic Versioning 2.0 comparison** including prerelease identifiers (e.g., `0.3.3-beta < 0.3.4-beta < 0.3.4 < 0.4.0-beta < 1.0.0`).
- **Release channel awareness**: optionally include prerelease (`-alpha`, `-beta`, `-rc`) builds via `UpdateSettings.IncludePrereleases` (enabled by default while the application is in beta).
- **Cryptographic integrity verification**: verify downloaded archives against `SHA256SUMS.txt` (generated in `.github/workflows/release.yml`) and/or GitHub Release asset `digest` before extraction.
- **Safe extraction**: reject path traversal (Zip Slip / Tar Slip) and unsafe symlinks/hardlinks; preserve Unix executable permissions.
- **Zero-shell transactional replacement**: invoke the newly staged self-contained binary in `--apply-update` mode so file replacement, backup, rollback, and relaunch run in tested cross-platform C# with zero shell-quoting hazards.
- **Full observability**: structured Serilog file logging (`LogEvents.AppUpdate*`), a dedicated `Make-It-Offline update` terminal session for live progress and error inspection, and a dedicated post-shutdown `updater.log` file.
- **Non-intrusive UX**: check asynchronously on startup (configurable), allow manual checks and downloads from Settings, never kill active downloads without user confirmation (**Restart & Update**), and report post-restart success or rollback failure via toast notification.

### Non-Goals
- Binary delta / bsdiff patching (full release archives are downloaded).
- Updating OS package-manager installations (e.g., read-only `/usr/bin` or `C:\Program Files` without write permissions); instead, detect read-only install folders early and offer a direct **Open Release Page** fallback.
- Mandatory forced updates or background restarts without user action.

---

## 2. Architecture

### Component Overview

```
┌─────────────────────────────────────────────────────────────────────────┐
│ UI Layer                                                                │
│  • SettingsView (slide-over Settings → Updates)                         │
│  • UpdateSettingsPanel (dedicated update-settings screen)               │
│  • NotificationHostView (Update Available / Ready / Updated / Error)    │
│  • Queue → Terminal ("Make-It-Offline update" standalone session)       │
└───────────────────────────────┬─────────────────────────────────────────┘
                                │
                                ▼
┌─────────────────────────────────────────────────────────────────────────┐
│ Orchestration & Discovery                                               │
│  • InitializationService (post-update marker check + startup check)     │
│  • IAppUpdateService / AppUpdateService                                 │
│     ├─ SemanticVersion (SemVer 2.0 parse & compare)                     │
│     ├─ GitHub Releases API client (/repos/.../releases)                 │
│     ├─ Platform asset selector (RID → archive filename)                 │
│     ├─ Streamed downloader with progress & cancellation                 │
│     ├─ SHA-256 verifier (SHA256SUMS.txt / asset digest)                 │
│     └─ UpdateArchiveExtractor (.zip & .tar.gz with traversal guard)     │
└───────────────────────────────┬─────────────────────────────────────────┘
                                │ Launch staged binary with --apply-update
                                ▼
┌─────────────────────────────────────────────────────────────────────────┐
│ Out-of-Process Applier (Program.cs --apply-update → AppUpdateApplier)   │
│  1. Log every step to {LocalRoot}/Make-It-Offline/logs/updater.log      │
│  2. Wait for parent PID to exit (up to 30s)                             │
│  3. Backup existing target files that will be replaced                  │
│  4. Copy staged files into target install dir (preserving Unix modes)   │
│  5. On error → rollback from backup, record failure marker              │
│  6. On success → record success marker                                  │
│  7. Relaunch updated executable detached and exit                       │
└─────────────────────────────────────────────────────────────────────────┘
```

### Data & Staging Layout
All updater files live beneath `AppPaths.LocalRoot` so test runs using `MAKEITOFFLINE_DATA_ROOT` remain completely isolated from real user data:

```text
{AppPaths.LocalRoot}/Make-It-Offline/
├── logs/
│   ├── makeitoffline-YYYYMMDD.log   # Main app structured Serilog file
│   └── updater.log                  # Post-shutdown applier trace log
└── updates/
    ├── update-result.json           # Post-restart status marker (consumed & deleted on startup)
    └── staging-{version}-{id}/
        ├── archive.{zip|tar.gz}     # Downloaded archive
        ├── extracted/               # Verified extracted release tree
        └── backup/                  # Pre-update backup created during --apply-update
```

---

## 3. Detailed Design

### 3.1 Version Resolution & SemVer 2.0 (`SemanticVersion`)
- `IUpdateService.GetAppVersion()` reads `AssemblyInformationalVersionAttribute` and strips `+buildMetadata` (e.g., `0.3.4-beta+abc123` → `0.3.4-beta`), falling back to `Assembly.GetName().Version`.
- `SemanticVersion.TryParse(string)` parses `v?MAJOR.MINOR.PATCH[-PRERELEASE][+BUILD]`.
- Comparison follows SemVer 2.0 precedence:
  1. Compare `Major`, `Minor`, `Patch` numerically.
  2. A stable release has higher precedence than a prerelease of the same core version (`0.3.4 > 0.3.4-beta`).
  3. Prerelease dot-separated identifiers compare numerically if both are integers, lexicographically otherwise; shorter sets have lower precedence when all preceding identifiers match.

### 3.2 Release Discovery & Asset Selection (`AppUpdateService`)
- Endpoint: `https://api.github.com/repos/Hamza-Labs-Core/Make-It-Offline/releases?per_page=20` (overridable via constructor or `MAKEITOFFLINE_APP_UPDATE_URL` environment variable for deterministic local E2E testing).
- Filter rules:
  1. Skip `draft == true`.
  2. If `!settings.Update.IncludePrereleases`, skip `prerelease == true`.
  3. Parse `tag_name` via `SemanticVersion.TryParse`; skip non-SemVer tags.
  4. Select the release with the highest `SemanticVersion` strictly greater than the installed version.
- Platform asset mapping:
  - Windows x64 → `MakeItOffline-Windows-x64.zip`
  - Linux x64 → `MakeItOffline-Linux-x64.tar.gz`
  - macOS x64 → `MakeItOffline-macOS-x64.tar.gz`
  - macOS Arm64 → `MakeItOffline-macOS-arm64.tar.gz`
- If a newer release exists on GitHub but lacks an asset for the current OS/architecture, return a clear error/manual-download result rather than failing silently.

### 3.3 Checksum Verification & Release Pipeline
- `.github/workflows/release.yml` computes `SHA256SUMS.txt` in `create-release` over all `.zip` and `.tar.gz` release archives using `sha256sum` (basenames) and uploads `SHA256SUMS.txt` alongside the archives.
- When `AppUpdateService` downloads a release:
  1. If `SHA256SUMS.txt` is present in release assets, fetch it and resolve the expected hex SHA-256 for the selected archive filename.
  2. Otherwise, if the selected asset JSON includes a `digest` field prefixed with `sha256:`, use that digest.
  3. Stream the archive download directly to disk while reporting byte-accurate progress (`0–80%`), checking cancellation between chunks.
  4. Compute SHA-256 of the downloaded file. When an expected hash is present, a mismatch aborts immediately, deletes the bad archive, logs the expected vs. actual hashes, and reports failure.
  5. Extract the archive (`80–95%`) using `UpdateArchiveExtractor`:
     - `.zip` via `System.IO.Compression.ZipArchive`.
     - `.tar.gz` via `System.IO.Compression.GZipStream` + `System.Formats.Tar.TarReader`.
     - Reject any entry whose normalized destination path escapes the extraction root (Zip Slip / Tar Slip protection) and reject symlinks/hardlinks.
     - Restore Unix file mode bits on Linux/macOS and guarantee owner execute (`+x`) on the main executable.
  6. Verify the expected executable (`MakeItOffline.Avalonia.exe` on Windows, `MakeItOffline.Avalonia` on Unix) exists in `extracted/` (`100%`).

### 3.4 Transactional Apply & Rollback (`AppUpdateApplier`)
Invoked via:
```text
<staged-exe> --apply-update \
  --pid <parentPid> \
  --source <extractedDir> \
  --target <installDir> \
  --exe <executableName> \
  --version <newVersion> \
  --from-version <oldVersion> \
  --result-file <update-result.json> \
  --log <updater.log> \
  [--no-relaunch]
```
Execution steps:
1. Open append log at `--log` (`updater.log`) and log all parameters and timestamps.
2. Wait for `--pid` to exit (poll every 150ms up to 30s). If the parent process does not exit within the timeout, write a failure marker and exit non-zero without touching `--target`.
3. Enumerate every file under `--source` (relative paths).
4. For each file in `--source`:
   - If the corresponding file already exists in `--target`, copy it to `{stagingDir}/backup/{relPath}` (tracking replaced paths).
   - Otherwise, record it in `createdFiles` so rollback can remove newly added files.
   - Copy the new file into `--target/{relPath}` (with brief retry on transient Windows file-unlock lag after process exit), preserving Unix file mode on Linux/macOS.
5. **Rollback on any exception**:
   - Delete every file in `createdFiles`.
   - Restore every file from `{stagingDir}/backup/` back into `--target/`.
   - Write `{ "Success": false, "TargetVersion": "...", "FromVersion": "...", "ErrorMessage": "...", "LogPath": "...", "TimestampUtc": "..." }` to `--result-file`.
   - Relaunch the restored executable (unless `--no-relaunch`).
6. **On success**:
   - Write `{ "Success": true, "TargetVersion": "...", "FromVersion": "...", "StagingDirectory": "...", "TimestampUtc": "..." }` to `--result-file`.
   - Relaunch `<target>/<exe>` detached (unless `--no-relaunch`) with `WorkingDirectory = <target>` and exit `0`.

### 3.5 Install Directory Writability Check
Before launching `--apply-update`, `AppUpdateService` probes `<installDir>` by creating and deleting a temporary file (`.mio-update-probe-{guid}`). If access is denied (e.g., system-wide read-only directory), the service surfaces a clear actionable error and offers **Open Release Page** so the user can download manually.

---

## 4. Settings, UI & Startup Integration

### Settings (`UpdateSettings`)
Added properties (backwards-compatible JSON defaults):
- `CheckForAppUpdatesOnStartup` (`bool`, default `true`)
- `IncludePrereleases` (`bool`, default `true`)
- `LastAppUpdateCheck` (`DateTime?`)
- `LatestAppVersion` (`string?`)
- `SkippedAppVersion` (`string?`)

### UI Surfaces
1. **Settings Slide-Over (`Views/SettingsView.axaml` / `MainWindowViewModel`)**:
   - Under **Updates**:
     - App version display (`Make-It-Offline v{AppVersion}`) + live status (`Up to date`, `Update available: v...`, `Downloading...`, `Ready to restart`)
     - Progress bar while downloading/extracting
     - Buttons: **Check for App Updates**, **Download Update** (when update available), **Restart & Update** (when staged)
     - Checkboxes: `Check for app updates on startup`, `Include beta releases`
     - Existing `yt-dlp` update controls remain unchanged.
2. **Dedicated Update Settings Panel (`Views/Settings/UpdateSettingsPanel.axaml` / `UpdateSettingsViewModel`)**:
   - Replaces the placeholder `"Application updates are not yet available"` with full app update version info, status, progress bar, **Check for App Updates**, **Download Update**, **Restart & Update**, **Open Release Page**, and app update preference checkboxes.
3. **Toast Notifications & Terminal Output**:
   - On startup, if `update-result.json` exists:
     - Success → green Success toast `"Make-It-Offline Updated"` (`"Updated to version {TargetVersion}."`) + cleanup of old staging folders.
     - Failure → red Error toast `"App Update Failed"` with `"View update logs"` action opening the log folder/output.
   - On startup check finding a newer version:
     - Update toast `"Make-It-Offline Update Available"` with `"Download Update"` action.
   - Once download & verification finish:
     - Update toast `"Update Ready to Install"` with `"Restart & Update"` action.
   - On failure during download/verify/stage:
     - Red Error toast `"App update failed"` with `"View update output"` action opening the `Make-It-Offline update` terminal tab.
4. **About Dialog (`AboutDialogViewModel`)**:
   - Displays exact informational app version (e.g., `0.3.4-beta`) and points the **GitHub** button to `https://github.com/Hamza-Labs-Core/Make-It-Offline`.

---

## 5. Tracing & Logging

Structured events added to `LogEvents`:
- `AppUpdateCheckStarted`, `AppUpdateCheckCompleted`, `AppUpdateCheckFailed`
- `AppUpdateDownloadStarted`, `AppUpdateDownloadCompleted`, `AppUpdateDownloadFailed`
- `AppUpdateVerified`, `AppUpdateVerificationFailed`
- `AppUpdateStaged`, `AppUpdateApplyStarted`, `AppUpdateApplySucceeded`, `AppUpdateApplyFailed`, `AppUpdateRolledBack`

All events write to:
1. Serilog rolling file log (`{LocalRoot}/Make-It-Offline/logs/makeitoffline-YYYYMMDD.log`)
2. Standalone terminal session (`Make-It-Offline update`) in **Queue → Terminal**
3. Updater helper log (`{LocalRoot}/Make-It-Offline/logs/updater.log`) for post-shutdown steps

---

## 6. Verification & Testing Strategy (TDD)

1. **Unit Tests (`MakeItOffline.Tests`)**:
   - `SemanticVersionTests`: parsing (`v`-prefixed, prereleases, build metadata, invalid strings) and SemVer 2.0 ordering matrix.
   - `UpdateArchiveExtractorTests`: `.zip` and `.tar.gz` extraction, Zip-Slip / Tar-Slip rejection, symlink rejection, executable validation.
   - `AppUpdateServiceTests`: GitHub releases list parsing, prerelease vs stable filtering, draft skipping, platform asset selection, `SHA256SUMS.txt` & asset `digest` verification (valid + mismatch + missing entry), progress reporting, cancellation, staged-update state, read-only directory detection.
   - `AppUpdateApplierTests`: end-to-end replacement of target directory (updating existing files, adding new files, preserving unrelated files), PID wait handling, automatic rollback on simulated failure, `update-result.json` marker creation, and `updater.log` file trace output.
   - `UpdateSettingsViewModelTests`: check, download, stage, error handling, settings persistence.
2. **CLI E2E Tests (`MakeItOffline.Cli.Tests`)**:
   - `SettingsTests` updated to cover app update checkboxes & persistence.
   - New E2E test launching the app against a local HTTP test server (`MAKEITOFFLINE_APP_UPDATE_URL`) serving a mock release + zip archive + `SHA256SUMS.txt`, verifying check, download, SHA-256 verification, staging, and UI state transitions!
   - `Tour.cs` & `CoverageTests`: every new interactive control in `SettingsView` and `UpdateSettingsPanel` visited and verified.
3. **Visual Verification**:
   - Capture headless screenshots of `Settings` overlay and `update-settings` panel in both default and update-available/ready states via `mio.exe screenshot`.
