# Navigation Flows - UI Use Cases

This document describes all navigation and view switching scenarios in the Make-It-Offline application.

## UC-NAV-001: Launch Application

**Preconditions:**
- Application is installed
- User has not launched the application yet in this session

**User Actions:**
1. User double-clicks the Make-It-Offline application icon or launches from command line

**Expected System Response:**
1. Application window appears centered on screen
2. Window dimensions: 1280x720 pixels
3. Dark theme is applied (background #1E1E1E)
4. Settings are loaded from persistent storage
5. Database connection is established
6. Queue manager initializes
7. Sample downloads are displayed (in development/demo mode)

**Expected UI State:**
- Title bar shows: "Make-It-Offline"
- Menu bar is visible with "File" and "Help" menus
- Left sidebar is visible with navigation buttons:
  - Downloads (active/selected by default)
  - Queue
  - Library
  - Subscriptions
  - Settings
  - "+ Add Download" button (primary action)
- Main content area shows "Downloads" view with header "Downloads" and item count
- Downloads view displays sample download items (4 items in various states)

**Success Criteria:**
- Application launches within 2 seconds
- No error messages displayed
- All UI elements render correctly
- Memory usage is under 200MB

**Alternative Flows:**

**ALT-001A: First Launch**
- If no settings file exists, default settings are created
- Default download folder is set to ~/Videos/Make-It-Offline
- Max concurrent downloads is set to 3
- yt-dlp and FFmpeg paths are set to system defaults

**ALT-001B: Settings Load Failure**
- If settings fail to load, error is logged
- Application continues with default settings
- No error dialog shown to user (graceful degradation)

**ALT-001C: Database Initialization Failure**
- If database cannot be initialized, error is logged
- Queue view becomes unavailable
- User sees warning message in queue view

---

## UC-NAV-002: Navigate to Downloads View

**Preconditions:**
- Application is running
- User is on any view other than Downloads

**User Actions:**
1. User clicks "Downloads" button in left sidebar

**Expected System Response:**
1. Downloads button becomes visually active/highlighted
2. Main content area transitions to Downloads view
3. CurrentView property changes to "Downloads"
4. Downloads list is displayed

**Expected UI Changes:**
- Sidebar: "Downloads" button appears selected (different background color)
- Content area header shows: "Downloads"
- Subheader shows: "X items" (where X is count of DownloadItems)
- Download items list is displayed with:
  - Thumbnail placeholder (movie icon)
  - Video title
  - Progress bar
  - Progress text
  - Action buttons (Cancel, Retry, Remove)

**Success Criteria:**
- View switches instantly (< 100ms)
- No flickering or layout shifts
- Previous view is cleanly unmounted

**Alternative Flows:**
None - this is a simple navigation action

---

## UC-NAV-003: Navigate to Queue View

**Preconditions:**
- Application is running
- Queue management is initialized successfully
- User is on any view other than Queue

**User Actions:**
1. User clicks "Queue" button in left sidebar

**Expected System Response:**
1. Queue button becomes visually active/highlighted
2. Main content area transitions to Queue view
3. CurrentView property changes to "Queue"
4. QueueViewModel is set as CurrentContentViewModel

**Expected UI Changes:**
- Sidebar: "Queue" button appears selected
- Content area header shows: "Download Queue"
- Subheader shows: "Manage your download queue - X items"
- Toolbar with buttons:
  - "+ Add URL" (primary button)
  - "+ Add Multiple" (secondary button)
  - Separator
  - "Start" button
  - "Stop" button
  - Separator
  - "Pause All" button
  - "Resume All" button
  - "Clear Completed" button
  - "Retry Failed" button
  - Max Concurrent: NumericUpDown (1-10)
- Queue items list displayed in scrollable container
- Statistics bar at bottom showing:
  - Total items
  - Queued items
  - Downloading items
  - Completed items
  - Failed items
  - Average speed

**Success Criteria:**
- View switches instantly
- Statistics update every second
- Queue items are displayed with correct status icons and colors

**Alternative Flows:**

**ALT-003A: Queue Manager Not Available**
- If queue manager failed to initialize during startup
- Warning is logged to console
- Queue view button may still be clickable but shows empty state
- Error message: "Queue management is not available"

---

## UC-NAV-004: Navigate to Library View

**Preconditions:**
- Application is running
- Database is initialized
- User is on any view other than Library

**User Actions:**
1. User clicks "Library" button in left sidebar

**Expected System Response:**
1. Library button becomes visually active/highlighted
2. Main content area transitions to Library view
3. CurrentView property changes to "Library"
4. LibraryViewModel is set as CurrentContentViewModel
5. Library loads first page of videos (50 items)
6. Total video count is retrieved from database

**Expected UI Changes:**
- Sidebar: "Library" button appears selected
- Content area shows:
  - Header row with search box, sort dropdown, status filter dropdown, refresh button
  - Scrollable video list with virtualization
  - Each video item shows:
    - Thumbnail (140x80px, async loaded)
    - Duration overlay (if available)
    - Title (14pt, bold, max 2 lines)
    - Uploader name (if available)
    - File size, status, and download date
    - Action buttons: Play, Folder, Delete
  - Footer showing: "Showing X of Y videos"
  - "Load More" button (if more videos available)

**Success Criteria:**
- Initial load completes within 1 second for libraries with < 10,000 videos
- Scrolling is smooth (60fps)
- Thumbnails load asynchronously without blocking UI
- Memory usage remains stable during scrolling

**Alternative Flows:**

**ALT-004A: Empty Library**
- If no videos in library, show empty state message
- Message: "No videos in your library yet. Start downloading to see them here!"

**ALT-004B: Database Query Timeout**
- If database query takes > 5 seconds, show loading indicator
- If query fails, show error message
- User can retry by clicking refresh button

---

## UC-NAV-005: Navigate to Subscriptions View

**Preconditions:**
- Application is running
- Subscription service is initialized
- User is on any view other than Subscriptions

**User Actions:**
1. User clicks "Subscriptions" button in left sidebar

**Expected System Response:**
1. Subscriptions button becomes visually active/highlighted
2. Main content area transitions to Subscriptions view
3. CurrentView property changes to "Subscriptions"
4. SubscriptionsViewModel is set as CurrentContentViewModel
5. Subscription data is loaded (channels and playlists)
6. Statistics are loaded

**Expected UI Changes:**
- Sidebar: "Subscriptions" button appears selected
- Content area header shows: "Subscriptions"
- Header buttons: "Check All Now", "Add Subscription"
- Statistics bar showing:
  - Channels: X / Y (subscribed / total)
  - Playlists: X / Y (subscribed / total)
  - New Today: X
  - New This Week: X
- Tab control with two tabs:
  - "Channels" tab (default selected)
  - "Playlists" tab
- Channel list (if any subscriptions exist)
- Each channel item shows:
  - Circular thumbnail placeholder (80x80px)
  - Channel name
  - Channel URL
  - Video count
  - Auto-download status
  - Buttons: Toggle Auto-download, Unsubscribe

**Success Criteria:**
- View loads within 500ms
- Statistics are accurate
- Tab switching is instant
- Subscription data is current

**Alternative Flows:**

**ALT-005A: No Subscriptions**
- If no channel subscriptions, show message:
  - "No channel subscriptions yet. Click 'Add Subscription' to get started!"
- Same for playlists tab

**ALT-005B: Check All Now In Progress**
- If user clicks "Check All Now", button becomes disabled
- Loading indicator appears
- IsCheckingSubscriptions property is true
- Button re-enables when check completes

---

## UC-NAV-006: Navigate to Settings

**Preconditions:**
- Application is running
- User is on any view

**User Actions:**
1. User clicks "Settings" button in left sidebar

**Expected System Response:**
1. Settings window opens as a new window
2. Settings window is positioned centered relative to main window
3. Current settings values are loaded and displayed
4. Main window remains open in background

**Expected UI Changes:**
- New window appears: "Settings - Make-It-Offline"
- Window size: 800x600 pixels
- Window contains:
  - Left sidebar with settings categories:
    - General (selected by default)
    - Downloads
    - Formats
    - Advanced
    - About
  - Main content area with scrollable settings:
    - "General Settings" header
    - Download Folder: textbox with Browse button
    - Concurrent Downloads: numeric up/down (1-10)
    - Preferred Video Quality: dropdown (Best Available, 1080p, 720p, 480p, 360p)
    - Subtitles: checkbox "Automatically download subtitles"
    - Appearance: checkbox "Dark mode (restart required)"
    - External Tools section:
      - yt-dlp Path: textbox
      - FFmpeg Path: textbox
  - Bottom buttons: "Reset to Defaults", "Save Changes"

**Success Criteria:**
- Settings window opens within 200ms
- All current settings values are correctly displayed
- Settings window can be moved independently
- User can continue using main window while settings is open

**Alternative Flows:**

**ALT-006A: Settings Already Open**
- If settings window is already open, bring it to front
- Do not open a second settings window

---

## UC-NAV-007: Switch Between Channels and Playlists Tabs

**Preconditions:**
- User is on Subscriptions view
- TabControl is visible

**User Actions:**
1. User clicks "Playlists" tab header

**Expected System Response:**
1. Tab control switches to Playlists tab
2. ActiveTab property changes to "Playlists"
3. Playlist list is displayed

**Expected UI Changes:**
- "Playlists" tab header appears selected (highlighted)
- "Channels" tab header appears unselected
- Content area shows playlist items instead of channel items
- Each playlist item shows:
  - Rectangular thumbnail placeholder (120x80px)
  - Playlist name
  - Playlist URL
  - Video count
  - Auto-download status
  - Buttons: Toggle Auto-download, Unsubscribe

**Success Criteria:**
- Tab switch is instant (< 50ms)
- No layout flicker
- Scroll position is preserved when switching back

**Alternative Flows:**

**ALT-007A: Switch Back to Channels**
- User clicks "Channels" tab
- Same behavior but shows channels list
- Previous scroll position is restored

---

## UC-NAV-008: Access Menu Commands

**Preconditions:**
- Application is running
- Menu bar is visible

**User Actions:**
1. User clicks "File" menu in menu bar

**Expected System Response:**
1. File menu drops down
2. Menu items are displayed

**Expected UI Changes:**
- File menu expands showing:
  - "Import from Tartube..." menu item
  - Separator line
  - "Exit" menu item

**Success Criteria:**
- Menu opens instantly
- Menu items are clickable
- Menu closes when clicking outside or selecting an item

**Alternative Flows:**

**ALT-008A: Access Help Menu**
- User clicks "Help" menu
- Help menu drops down showing:
  - "View Logs" menu item
  - Separator line
  - "About" menu item

**ALT-008B: Click Outside Menu**
- If user clicks anywhere outside menu, menu closes
- No action is taken

---

## UC-NAV-009: Return to Main Window from Settings

**Preconditions:**
- Settings window is open
- User has finished viewing/editing settings

**User Actions:**
1. User clicks window close button (X) on settings window
OR
1. User clicks "Save Changes" button

**Expected System Response:**
1. Settings window closes
2. If "Save Changes" was clicked:
   - Settings are persisted to storage
   - DownloadService is recreated with new settings
   - Success message is logged
3. Main window is brought to focus
4. Focus returns to main window

**Expected UI Changes:**
- Settings window disappears
- Main window becomes active
- If settings were saved, changes take effect:
  - Download folder path is updated
  - Max concurrent downloads is updated
  - Quality preference is updated
  - Tool paths are updated

**Success Criteria:**
- Settings window closes smoothly
- Settings are saved successfully
- Main window continues functioning normally
- No settings are lost

**Alternative Flows:**

**ALT-009A: Close Without Saving**
- If user closes window without clicking "Save Changes"
- Changes are discarded
- Settings remain at previous values
- No confirmation dialog is shown

---

## UC-NAV-010: View Application Logs

**Preconditions:**
- Application is running
- Logs directory exists

**User Actions:**
1. User opens Help menu
2. User clicks "View Logs" menu item

**Expected System Response:**
1. System file explorer opens
2. Explorer navigates to logs directory
3. Logs directory path: `%LocalAppData%/Make-It-Offline/logs` (Windows) or `~/.local/share/Make-It-Offline/logs` (Linux/Mac)

**Expected UI Changes:**
- File explorer window appears
- Logs directory is displayed
- Log files are visible (format: `log-YYYYMMDD.txt`)
- User can open, read, or copy log files

**Success Criteria:**
- File explorer opens within 500ms
- Correct directory is opened
- User can access all log files

**Alternative Flows:**

**ALT-010A: Logs Directory Not Found**
- If logs directory does not exist
- Warning is logged
- Error message might appear (OS-dependent)
- User sees "folder not found" message from OS

**ALT-010B: Permission Denied**
- If user lacks permission to access logs directory
- OS shows permission error
- User cannot view logs without elevated permissions

---

## Summary of Navigation Patterns

### View Switching Flow
All navigation follows this pattern:
1. User clicks navigation button in sidebar
2. Button becomes visually active
3. CurrentView property updates
4. CurrentContentViewModel changes
5. Content area re-renders with new view
6. View-specific initialization occurs (data loading, etc.)

### Navigation Performance Requirements
- View switches: < 100ms
- Data loading: < 1 second for typical datasets
- No UI blocking during data loads
- Smooth animations/transitions

### Sidebar Button States
- Default: Dark gray background (#2A2A2A)
- Hover: Lighter gray (#3A3A3A)
- Active/Selected: Blue accent or different background
- Disabled: Grayed out with reduced opacity (if applicable)
