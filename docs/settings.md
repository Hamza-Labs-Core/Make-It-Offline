# Settings

Settings is one panel with a list of pages on the left and the chosen page on the right. A search box above
both filters every page at once. In a window narrower than 640 px the page list becomes a drop-down and each
control moves under its text.

## Pages, in order

| # | Page (`SettingsSection`) | What is on it |
|---|---|---|
| 1 | General (`General`) | Theme; *Notifications*: tray icon, minimise / close to tray, system notifications with a switch per event (download finished, download failed, new videos found by a check, backup failed, livestream started or ended, low disk space or auto-delete), only when the window is hidden; *Clipboard*: watch, add without asking, ignore repeats, title and thumbnail, hide after N seconds, check all the time + interval |
| 2 | Downloads (`Downloads`) | Download folder (Browse / Open); downloads at the same time; downloads from one site at the same time; pause between downloads (seconds); resume unfinished downloads at start; *Saved with each video*: thumbnail, description, video details (.info.json), dubbed audio tracks; *Advanced*: keep unfinished (.part) files |
| 3 | Quality & formats (`Quality`) | Video quality; *SponsorBlock*: mode and segments; *Download profiles* (built-in and own, editor) |
| 4 | Subtitles (`Subtitles`) | The subtitle model of `MainWindowViewModel.Subtitles`: save subtitles, languages, machine-made captions, format, embed |
| 5 | Subscriptions (`Subscriptions`) | Check for new videos every N minutes; stop checking a channel after N known videos; *Stop each batch*: after N videos, N MB/GB, N minutes; *Livestreams*: watch upcoming and live streams, check interval, notify when a stream starts / ends, stop watching after N hours, record automatically, record from the beginning, recordings at once, when a stream ends |
| 6 | Network (`Network`) | *Signing in*: cookies from a browser, browser profile; *Accounts*: site logins; *Speed limit*: on/off, maximum KB/s with presets, only between certain hours; *Proxy*: on/off, kind, server, port, user name, password; *Proton VPN*: setup, import, blocked servers, server list, countries; *Advanced*: manual external gateways |
| 7 | Library & storage (`Library`) | Export / import the library; data folder; rebuild the search index; *Backups* (mode, how many, back up now, open folder, restore); *Storage*: drives and free space, pause downloads below N GB free, library size (Analyze), auto-delete master switch (asks before it turns on) with its defaults (older than N days, only if watched, keep favourites), Preview per item, Delete now (asks first) |
| 8 | Tools & updates (`Tools`) | yt-dlp program, installed version + Update yt-dlp, check at start, install without asking; FFmpeg program; app version, check for updates, check at start, beta versions |
| 9 | Advanced (`Advanced`) | Log detail; SponsorBlock server; *Splunk logging*; reset all settings |

## How a page is built

- `Views/SettingsView.axaml` holds the search box, the page list and one `SettingsPage` per section. A
  `SettingsPage` shows the page title, its description and a **Reset to defaults** button.
- Each page's fields live in their own file: `Views/Settings/Sections/<Name>Section.axaml`. Its `DataContext`
  is the `MainWindowViewModel`; the Settings logic is `MainWindowViewModel.SettingsScreen`
  (`ViewModels/Settings/SettingsViewModel.cs`).
- Every field is a `SettingRow` (`Views/Settings/SettingRow.cs`): `Title`, a one-line `Description`, optional
  `Keywords` for search, and the control as its content. Use the `Stacked` class for wide controls (paths, lists),
  `Nested` for an option that depends on the row above, and wrap rarely needed rows in
  `<Expander Classes="SettingsAdvanced" Header="Advanced: …">`. Group rows under
  `<TextBlock Classes="SettingsGroupTitle" Text="…"/>`.
- Give every control `AutomationProperties.Name` (usually the row title); the CLI tests find controls by it.
- Toggles are `ToggleSwitch` with empty `OnContent`/`OffContent`; numbers are `NumericUpDown` with the unit as a
  `TextBlock Classes="Meta"` next to it; folders and programs get a TextBox plus **Browse…**.

## Saving, checking and resetting

- Settings save by themselves 0.4 s after a change and when the panel closes (`SettingsAutoSaver`). The header
  says *All changes saved*, *Not saved: N fields need fixing* or that saving failed (with **Try again** and the
  error to copy). Every save is logged with the names of the changed settings, never their values.
- All pages bind to the application's single `AppSettings` object; no page keeps a copy of its own.
- `SettingsValidator` checks values; a problem appears under its row through
  `Problem="{Binding SettingsScreen.Problems.<Field>}"`. Errors hold the save, warnings do not. To check a new
  field, add a constant to `SettingsFields`, a check to `SettingsValidator`, and a property to `SettingsProblems`.
- `SettingsDefaults.Reset(settings, section)` decides what each page's **Reset to defaults** touches. Add a new
  setting there, under its page.

## Adding a setting

1. Add the property to `AppSettings` (or its nested settings class).
2. Add one `SettingRow` to the page's section file.
3. Add its default to `SettingsDefaults` under the same page, and a check to `SettingsValidator` if it can be
   wrong.
4. Test the logic in `tests/MakeItOffline.Tests`; reach the control from `tests/MakeItOffline.Cli.Tests/Tour.cs`
   (`SettingsAsync`) so `CoverageTests` passes, and add a CLI test that it is saved and used.

Some settings belong to one channel, playlist or library folder and are not on a Settings page: its download
profile, VPN route, library folder and **Auto-delete…** (switch and own days) are in its menus in Subscriptions and
the Library. Auto-delete there only works while the Settings switch is on.

## Where new settings go

Settings of v0.3.19 that followed this table: notifications and tray (General → *Notifications*), storage and
auto-delete (Library & storage → *Storage*), livestreams, stop after known videos and batch limits
(Subscriptions), site logins (Network → *Accounts*). Rules and schedules are tabs of the Subscriptions screen,
not settings.

| Setting | Page | Where on the page |
|---|---|---|
| Tray icon, close to tray, OS notifications | General | New *Notifications* group under Theme (or a new `Notifications` page after General if it grows past ~5 rows) |
| File naming / output template | Downloads | Row after Download folder |
| Disk-space limit, delete old videos automatically | Library & storage | New *Storage* group after *Your library* |
| Library export / restore | Library & storage | *Your library* group (export is there already) |
| Download profile per channel (default profile) | Quality & formats | Row after Video quality |
| Subtitle languages / format per channel | Subtitles | New *Per channel* group at the end |
| SponsorBlock per channel | Quality & formats | Under the SponsorBlock group |
| Site logins (accounts, cookies files) | Network | New *Accounts* group after *Signing in* (or an `Accounts` page after Network if it grows) |
| Download rules, schedules | Subscriptions | New *Rules* and *Schedules* groups after the check interval |
| Extra yt-dlp arguments | Advanced | Row after Log detail |

A new page needs a value in `SettingsSection` (the order of the enum is the order of the list), an entry in
`SettingsViewModel.Categories`, a `SettingsPage` in `SettingsView.axaml`, a case in `SettingsDefaults.Reset`, and
its section file.
