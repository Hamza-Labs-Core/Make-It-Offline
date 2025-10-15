# Settings Management - UI Use Cases

This document describes all settings-related workflows in the Make-It-Offline application.

## UC-SET-001: Open Settings Window

**Preconditions:**
- Application is running
- User is on any view
- Settings service is initialized

**User Actions:**
1. User clicks "Settings" button in left sidebar

**Expected System Response:**
1. NavigateToSettingsCommand is executed
2. New SettingsWindow instance is created
3. MainWindowViewModel is set as DataContext
4. Window.Show() is called
5. Current settings values are bound to UI controls

**Expected UI Changes:**
- New window opens: "Settings - Make-It-Offline"
- Window size: 800x600 pixels
- Window position: Centered on screen
- Dark theme applied (#1E1E1E background)
- Window contains:
  - Left sidebar (200px) with settings categories
  - Main content area (600px) with settings controls
- All settings show current values:
  - Download Folder: displays Settings.DownloadFolder
  - Max Concurrent: displays Settings.MaxConcurrentDownloads
  - Preferred Quality: displays Settings.PreferredQuality
  - Auto Download Subtitles: displays Settings.AutomaticallyDownloadSubtitles
  - Dark Mode: displays Settings.DarkMode
  - yt-dlp Path: displays Settings.YtDlpPath
  - FFmpeg Path: displays Settings.FFmpegPath
- Main window remains open in background

**Success Criteria:**
- Settings window opens within 200ms
- All values are correctly displayed
- Window is independently movable
- Both windows remain responsive

**Alternative Flows:**

**ALT-001A: Settings Window Already Open**
- If settings window exists and is open
- Bring existing window to front
- Do not create second window

**ALT-001B: Settings Load Failed During Startup**
- Settings window still opens
- Shows default values
- User can modify and save new settings

---

## UC-SET-002: Modify Download Folder

**Preconditions:**
- Settings window is open
- User is viewing General Settings section

**User Actions:**
1. User clicks in "Download Folder" textbox
2. User manually types or edits path: "C:\MyVideos\Downloads"
3. User clicks elsewhere or tabs to next field

**Expected System Response:**
1. TextBox.Text binding updates Settings.DownloadFolder property
2. New value is stored in Settings object (in memory)
3. No validation occurs immediately
4. Settings are not persisted yet (wait for Save)

**Expected UI Changes:**
- Textbox shows new path value
- Cursor remains in textbox until focus changes
- No visual feedback about validity of path
- "Save Changes" button remains enabled (if settings changed)

**Success Criteria:**
- Path is stored in Settings object
- UI reflects new value
- No file system validation yet
- Original settings remain unchanged until Save

**Alternative Flows:**

**ALT-002A: Browse Button (Future Enhancement)**
- Currently Browse button is non-functional
- Future: Opens folder picker dialog
- User selects folder visually
- Path is automatically populated in textbox

**ALT-002B: Invalid Path Characters**
- If user types invalid path characters (OS-dependent)
- No immediate validation feedback
- Error may occur on Save or when creating directory
- User will need to correct path

**ALT-002C: Relative Path**
- User can enter relative path (e.g., "./downloads")
- Path is stored as-is
- May cause issues when resolving at download time
- Better UX: Always use absolute paths

---

## UC-SET-003: Adjust Max Concurrent Downloads

**Preconditions:**
- Settings window is open
- NumericUpDown control is visible

**User Actions:**
1. User clicks up arrow on NumericUpDown control
OR
1. User types number directly in control
OR
1. User clicks down arrow

**Expected System Response:**
1. NumericUpDown value changes
2. Value binding updates Settings.MaxConcurrentDownloads
3. Value is constrained between Minimum (1) and Maximum (10)
4. New value stored in Settings object (in memory)

**Expected UI Changes:**
- NumericUpDown displays new value
- If typing: Value updates as user types
- If clicking arrows: Value increments/decrements by 1
- Valid range: 1-10
- Attempting to enter value < 1 or > 10 is prevented

**Success Criteria:**
- Value is within valid range
- Setting is stored in memory
- No immediate effect on running downloads
- Effect takes place after Save and application restart or when queue starts

**Alternative Flows:**

**ALT-003A: Type Invalid Number**
- If user types 0 or negative number
- NumericUpDown prevents entry or resets to minimum (1)

**ALT-003B: Type Number > Maximum**
- If user types value > 10
- NumericUpDown prevents entry or resets to maximum (10)

**ALT-003C: Non-Numeric Input**
- If user types letters or special characters
- NumericUpDown rejects input
- Previous valid value remains

---

## UC-SET-004: Change Preferred Video Quality

**Preconditions:**
- Settings window is open
- Quality ComboBox is visible

**User Actions:**
1. User clicks on "Preferred Video Quality" ComboBox
2. Dropdown opens showing options:
   - Best Available
   - 1080p
   - 720p
   - 480p
   - 360p
3. User clicks on desired option (e.g., "720p")

**Expected System Response:**
1. ComboBox selection changes
2. SelectedItem binding updates Settings.PreferredQuality
3. New value stored in Settings object
4. Dropdown closes

**Expected UI Changes:**
- ComboBox displays selected option
- Dropdown menu closes
- Selected item is highlighted in dropdown

**Success Criteria:**
- Quality preference is saved in memory
- Will be used for future downloads after Save
- Existing downloads not affected

**Alternative Flows:**

**ALT-004A: Click Outside Dropdown**
- If user clicks outside dropdown without selecting
- Dropdown closes
- Previous selection remains unchanged

**ALT-004B: Press Escape**
- Dropdown closes
- No change to selection

---

## UC-SET-005: Toggle Subtitle Download

**Preconditions:**
- Settings window is open
- Subtitle checkbox is visible

**User Actions:**
1. User clicks "Automatically download subtitles" checkbox

**Expected System Response:**
1. Checkbox state toggles (checked ↔ unchecked)
2. IsChecked binding updates Settings.AutomaticallyDownloadSubtitles
3. New boolean value stored in Settings object

**Expected UI Changes:**
- Checkbox shows checked state (checkmark) or unchecked state (empty)
- Label remains unchanged
- No other UI changes

**Success Criteria:**
- Setting is toggled correctly
- Future downloads will include/exclude subtitles based on this setting (after Save)

**Alternative Flows:**
None - checkbox toggle is straightforward

---

## UC-SET-006: Toggle Dark Mode

**Preconditions:**
- Settings window is open
- Dark Mode checkbox is visible

**User Actions:**
1. User clicks "Dark mode (restart required)" checkbox

**Expected System Response:**
1. Checkbox state toggles
2. IsChecked binding updates Settings.DarkMode
3. New boolean value stored in Settings object
4. Note: Theme change requires application restart

**Expected UI Changes:**
- Checkbox shows new state
- No immediate theme change
- Label indicates: "(restart required)"

**Success Criteria:**
- Setting is saved
- After restart, application uses selected theme
- Current session remains in current theme

**Alternative Flows:**

**ALT-006A: Theme Applied Without Restart (Future)**
- Future enhancement could apply theme immediately
- Would require re-rendering entire UI
- Currently: restart is required

---

## UC-SET-007: Modify yt-dlp Path

**Preconditions:**
- Settings window is open
- External Tools section is visible

**User Actions:**
1. User clicks in "yt-dlp Path" textbox
2. User types or edits path: "/usr/local/bin/yt-dlp"
3. User clicks elsewhere or tabs to next field

**Expected System Response:**
1. TextBox.Text binding updates Settings.YtDlpPath
2. New path stored in Settings object
3. No validation at this time
4. Path will be validated when used for download

**Expected UI Changes:**
- Textbox shows new path
- No visual feedback about validity

**Success Criteria:**
- Path is stored correctly
- Will be used for future downloads after Save
- DownloadService will be recreated with new path

**Alternative Flows:**

**ALT-007A: Empty Path**
- If user clears textbox completely
- Empty string is stored
- Downloads may fail with "yt-dlp not found" error
- Better UX: Validate on Save, show warning if empty

**ALT-007B: Invalid Path**
- If path does not exist or is not executable
- No immediate feedback
- Error occurs when attempting download
- Error: "Failed to start yt-dlp: file not found"

**ALT-007C: Relative Path**
- User can enter "yt-dlp" (searches PATH)
- Or "./yt-dlp" (relative to app directory)
- Or full absolute path
- All formats are accepted

---

## UC-SET-008: Modify FFmpeg Path

**Preconditions:**
- Settings window is open
- FFmpeg Path textbox is visible

**User Actions:**
1. User clicks in "FFmpeg Path" textbox
2. User types or edits path: "/usr/bin/ffmpeg"
3. User moves focus to another control

**Expected System Response:**
1. TextBox.Text binding updates Settings.FFmpegPath
2. New path stored in Settings object
3. No validation performed yet

**Expected UI Changes:**
- Textbox displays new path
- No validation feedback

**Success Criteria:**
- Path is stored correctly
- Will be used for media processing after Save

**Alternative Flows:**

**ALT-008A: Empty Path**
- Empty string stored
- Media processing (format conversion, etc.) may fail
- Downloads without conversion may still work

**ALT-008B: Invalid Path**
- No immediate validation
- Error occurs when FFmpeg is needed
- Error message indicates FFmpeg not found

---

## UC-SET-009: Save Settings

**Preconditions:**
- Settings window is open
- User has modified one or more settings
- User wants to persist changes

**User Actions:**
1. User clicks "Save Changes" button

**Expected System Response:**
1. SaveSettingsCommand is executed
2. SettingsService.SaveSettingsAsync(Settings) is called
3. Settings are serialized to JSON
4. JSON is written to settings file:
   - Windows: `%AppData%\Local\Make-It-Offline\settings.json`
   - Linux: `~/.local/share/Make-It-Offline/settings.json`
   - Mac: `~/Library/Application Support/Make-It-Offline/settings.json`
5. RecreateDownloadService() is called:
   - Old DownloadService is disposed
   - New DownloadService is created with updated settings
6. Success message is logged with all setting values
7. Settings window may close (implementation dependent)

**Expected UI Changes:**
- "Save Changes" button may show brief feedback (e.g., "Saved!")
- Button may become temporarily disabled
- Settings window may close automatically
- If window remains open, continue showing new values
- Main window: Downloads will use new settings immediately

**Success Criteria:**
- Settings file is written successfully
- File contains valid JSON
- All settings are persisted correctly
- DownloadService uses new settings
- No data loss
- Future app launches load saved settings

**Alternative Flows:**

**ALT-009A: Save Fails (Permission Denied)**
- If unable to write to settings file
- Exception is caught in try-catch
- Error is logged: "Failed to save settings"
- User may see error message (depending on error handling)
- Settings remain in memory but not persisted
- User can try again or restart app

**ALT-009B: Save Fails (Disk Full)**
- Similar to permission denied
- Error logged
- Settings not persisted
- User should free disk space and retry

**ALT-009C: Invalid Download Folder**
- Settings are saved regardless of path validity
- Error will occur when attempting to download
- Better UX: Validate paths before saving

**ALT-009D: Settings Window Remains Open**
- After saving, user can continue modifying settings
- Multiple saves are allowed
- Each save overwrites previous settings file

---

## UC-SET-010: Reset Settings to Defaults

**Preconditions:**
- Settings window is open
- User wants to restore default settings

**User Actions:**
1. User clicks "Reset to Defaults" button

**Expected System Response:**
1. ResetSettingsCommand is executed
2. SettingsService.ResetToDefaultsAsync() is called
3. Settings file is deleted or overwritten with defaults
4. New AppSettings object is created with default values:
   - DownloadFolder: ~/Videos/Make-It-Offline
   - MaxConcurrentDownloads: 3
   - PreferredQuality: "best"
   - AutomaticallyDownloadSubtitles: false
   - DarkMode: true
   - YtDlpPath: "yt-dlp"
   - FFmpegPath: "ffmpeg"
   - SubscriptionPollingIntervalMinutes: 30
   - LogLevel: "Information"
5. Settings are reloaded from file
6. Settings property in ViewModel is updated
7. RecreateDownloadService() is called with defaults
8. Success logged: "Settings reset to defaults"

**Expected UI Changes:**
- All UI controls update to show default values:
  - Download Folder textbox: default path
  - Max Concurrent: 3
  - Quality dropdown: "Best Available"
  - Subtitles checkbox: unchecked
  - Dark Mode checkbox: checked
  - Tool paths: default values
- Changes are immediately visible
- "Save Changes" button may show as disabled (settings already saved)

**Success Criteria:**
- All settings return to defaults
- Settings file contains defaults
- UI reflects all default values
- DownloadService is recreated
- Application functions normally with defaults

**Alternative Flows:**

**ALT-010A: Reset Confirmation (Future Enhancement)**
- Before resetting, show confirmation dialog
- "Are you sure you want to reset all settings to defaults?"
- User can cancel to avoid accidental reset
- Currently: No confirmation, immediate reset

**ALT-010B: Reset Fails**
- If unable to delete/recreate settings file
- Error is logged
- User may see error message
- Settings remain at current values
- User can try again

**ALT-010C: Partial Reset**
- Some settings reset successfully, others fail
- Current implementation: all-or-nothing
- Future: Could track which settings reset successfully

---

## UC-SET-011: Close Settings Without Saving

**Preconditions:**
- Settings window is open
- User has modified settings but not clicked Save
- User wants to cancel changes

**User Actions:**
1. User clicks window close button (X)
OR
1. User presses Alt+F4 (Windows) or Cmd+W (Mac)

**Expected System Response:**
1. Window.Close() is triggered
2. Settings window closes immediately
3. No settings are persisted
4. Changes are discarded
5. Settings object in memory retains old values (or may reload from file)
6. Main window is brought to focus

**Expected UI Changes:**
- Settings window disappears
- Main window becomes active
- If settings window is reopened, shows previous saved values (changes are lost)

**Success Criteria:**
- Window closes immediately
- No settings are saved
- Changes are discarded
- No data corruption
- Main application continues normally

**Alternative Flows:**

**ALT-011A: Unsaved Changes Warning (Future Enhancement)**
- Before closing, detect if settings were modified
- Show confirmation dialog: "You have unsaved changes. Discard changes?"
- User can choose: "Discard", "Save", "Cancel"
- Currently: No warning, changes are silently discarded

**ALT-011B: Close After Saving**
- If user saved before closing
- Changes are already persisted
- Close is clean with no discards

---

## UC-SET-012: Switch Settings Categories (Future)

**Preconditions:**
- Settings window is open
- Multiple category buttons exist in sidebar (General, Downloads, Formats, Advanced, About)
- Currently only General is implemented

**User Actions:**
1. User clicks "Downloads" category button in sidebar

**Expected System Response:**
1. (Future implementation)
2. Downloads category becomes active
3. Content area switches to Downloads-specific settings

**Expected UI Changes:**
- (Future) Sidebar: "Downloads" button highlighted
- (Future) Content area shows Downloads settings:
  - File naming patterns
  - Output template
  - Archive file options
  - Rate limiting
  - Retry settings
  - etc.

**Success Criteria:**
- Category switches instantly
- Settings values are preserved
- User can switch between categories freely

**Alternative Flows:**
Currently not implemented - all settings are on "General" page

---

## UC-SET-013: Validate Settings Input (Future Enhancement)

**Preconditions:**
- Settings window is open
- User has entered invalid value

**User Actions:**
1. User enters invalid download folder path with illegal characters
2. User clicks "Save Changes"

**Expected System Response:**
1. (Future) Validation runs before save
2. (Future) Invalid settings are detected:
   - Download folder has illegal characters
   - yt-dlp path does not exist
   - Max concurrent is outside valid range
3. (Future) Validation error message appears
4. (Future) Settings are not saved until errors are corrected

**Expected UI Changes:**
- (Future) Error message appears near invalid control
- (Future) Invalid control is highlighted (red border)
- (Future) Save button may be disabled until valid
- (Future) Tooltip or message explains what's wrong

**Success Criteria:**
- Invalid settings are caught before save
- User is guided to correct errors
- Only valid settings can be saved
- No application crashes due to bad settings

**Alternative Flows:**
Currently not implemented - invalid settings can be saved and cause runtime errors

---

## Settings File Structure

```json
{
  "DownloadFolder": "C:\\Users\\User\\Videos\\Make-It-Offline",
  "MaxConcurrentDownloads": 3,
  "PreferredQuality": "best",
  "AutomaticallyDownloadSubtitles": false,
  "DarkMode": true,
  "YtDlpPath": "yt-dlp",
  "FFmpegPath": "ffmpeg",
  "SubscriptionPollingIntervalMinutes": 30,
  "LogLevel": "Information"
}
```

## Settings File Locations

### Windows
- `%LocalAppData%\Make-It-Offline\settings.json`
- Example: `C:\Users\Username\AppData\Local\Make-It-Offline\settings.json`

### Linux
- `~/.local/share/Make-It-Offline/settings.json`
- Example: `/home/username/.local/share/Make-It-Offline/settings.json`

### macOS
- `~/Library/Application Support/Make-It-Offline/settings.json`
- Example: `/Users/Username/Library/Application Support/Make-It-Offline/settings.json`

## Settings Default Values

| Setting | Default Value | Valid Range/Options |
|---------|--------------|---------------------|
| DownloadFolder | ~/Videos/Make-It-Offline | Any valid directory path |
| MaxConcurrentDownloads | 3 | 1-10 |
| PreferredQuality | "best" | best, 1080p, 720p, 480p, 360p |
| AutomaticallyDownloadSubtitles | false | true/false |
| DarkMode | true | true/false |
| YtDlpPath | "yt-dlp" | Any valid executable path |
| FFmpegPath | "ffmpeg" | Any valid executable path |
| SubscriptionPollingIntervalMinutes | 30 | 1-1440 (1 day) |
| LogLevel | "Information" | Debug, Verbose, Information, Warning, Error, Fatal |

## Settings Impact on Application

### Immediate Effect (After Save)
- MaxConcurrentDownloads: Affects new downloads immediately
- YtDlpPath: Used for next download
- FFmpegPath: Used for next media processing
- PreferredQuality: Applied to new downloads
- AutomaticallyDownloadSubtitles: Applied to new downloads

### Requires Restart
- DarkMode: Theme change requires app restart
- LogLevel: May require restart to change log verbosity

### Background Effect
- SubscriptionPollingIntervalMinutes: Background service picks up change
- DownloadFolder: New downloads use new path
