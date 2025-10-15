# Dialog Interactions - UI Use Cases

This document describes all dialog-based interactions in the Make-It-Offline application, including modal overlays, error dialogs, and wizard workflows.

## UC-DLG-001: Add Download Dialog (Simple)

**Preconditions:**
- Application is running
- User has clicked "+ Add Download" from any view

**User Actions:**
1. Dialog opens (see UC-DL-001)
2. User interacts with dialog

**Expected System Response:**
Dialog is displayed as modal overlay

**Expected UI Changes:**
- Modal overlay covers entire window
- Background is dimmed (semi-transparent black #AA000000)
- Dialog centered on screen
- Click outside dialog area: No action (dialog remains open)
- Escape key: Could close dialog (not currently implemented)

**Success Criteria:**
- Dialog is modal (blocks main window interaction)
- Dialog is visually centered
- Background is appropriately dimmed
- Focus is trapped within dialog

**Alternative Flows:**
See UC-DL-002 (Submit) and UC-DL-003 (Cancel)

---

## UC-DLG-002: Add URL to Queue Dialog

**Preconditions:**
- User is on Queue view
- User has clicked "+ Add URL" button

**User Actions:**
1. Dialog opens (see UC-DL-008)
2. User types URL
3. User submits or cancels

**Expected System Response:**
Similar to Add Download Dialog but specific to Queue management

**Expected UI Changes:**
- Modal overlay over Queue view only
- Dialog: 600x300px
- Header: "Add URL to Queue"
- Simpler interface (no "Save to" field)
- Buttons: "Cancel" and "Add to Queue"

**Success Criteria:**
- Dialog opens instantly
- Modal behavior within Queue view
- URL validation on submit

**Alternative Flows:**
See UC-DL-009 (Submit URL)

---

## UC-DLG-003: Add Multiple URLs Dialog

**Preconditions:**
- User is on Queue view
- User has clicked "+ Add Multiple" button

**User Actions:**
1. Dialog opens (see UC-DL-010)
2. User enters/pastes multiple URLs
3. User submits or cancels

**Expected System Response:**
Larger dialog with multiline textbox

**Expected UI Changes:**
- Modal overlay appears
- Dialog: 700x500px
- Large multiline textbox (260px height)
- Text wrapping enabled
- Scrolling enabled for long lists
- Watermark shows example format
- Buttons: "Cancel" and "Add All to Queue"

**Success Criteria:**
- Multiline input works correctly
- Paste operations work
- Scrolling works for long URL lists
- Line breaks preserved

**Alternative Flows:**
See UC-DL-011 (Submit Multiple URLs)

---

## UC-DLG-004: Add Subscription Dialog

**Preconditions:**
- User is on Subscriptions view
- User has clicked "Add Subscription" button

**User Actions:**
1. User clicks "Add Subscription" button
2. Dialog opens

**Expected System Response:**
1. ShowAddSubscriptionDialogCommand is executed
2. IsAddSubscriptionDialogOpen becomes true
3. Dialog appears as overlay

**Expected UI Changes:**
- Modal overlay covers Subscriptions view
- Dialog box appears (500x250px):
  - Background: SystemChromeLowColor
  - Corner radius: 8px
  - Padding: 20px
  - Box shadow for depth
- Dialog contains:
  - Header: "Add Subscription" (20pt, bold)
  - URL textbox with watermark: "Enter channel or playlist URL"
  - Checkbox: "Auto-download new videos" (unchecked by default)
  - Buttons: "Cancel" and "Add Subscription"
- NewSubscriptionUrl is cleared
- NewSubscriptionAutoDownload is set to false
- Focus is on URL textbox

**Success Criteria:**
- Dialog opens instantly
- Previous input is cleared
- Auto-download checkbox is reset
- Dialog is modal

**Alternative Flows:**
None

---

## UC-DLG-005: Submit Subscription

**Preconditions:**
- Add Subscription dialog is open
- User has entered valid URL

**User Actions:**
1. User types channel or playlist URL
2. User optionally checks "Auto-download new videos"
3. User clicks "Add Subscription" button

**Expected System Response:**
1. AddSubscriptionCommand is executed
2. URL is validated (not empty)
3. URL is analyzed to determine type:
   - Contains "/playlist?list=" → Playlist
   - Contains "/watch?v=" and "&list=" → Playlist
   - Otherwise → Channel
4. Appropriate subscription method is called:
   - SubscribeToPlaylistAsync() for playlists
   - SubscribeToChannelAsync() for channels
5. Subscription is created in database
6. Channel/Playlist object is returned
7. Item is added to appropriate collection (Channels or Playlists)
8. ActiveTab switches to matching tab (Channels or Playlists)
9. Dialog closes
10. Statistics are reloaded

**Expected UI Changes:**
- Dialog closes immediately
- If channel:
  - Channels tab becomes active
  - New channel item appears in list
- If playlist:
  - Playlists tab becomes active
  - New playlist item appears in list
- Statistics update (subscription counts increase)
- Success is silent (no confirmation message)

**Success Criteria:**
- Subscription is created in database
- Item appears in correct list
- Auto-download setting is preserved
- Tab switches to show new item
- Statistics are accurate

**Alternative Flows:**

**ALT-005A: Empty URL**
- If URL is empty/whitespace
- AddSubscriptionCommand returns early
- Dialog remains open
- No action taken

**ALT-005B: Invalid URL**
- If URL is not a valid YouTube/supported site URL
- Subscription attempt is made
- Service throws exception
- Error is logged: "Error adding subscription. URL: [url]"
- Dialog remains open (currently - no user feedback)
- Future: Show error message in dialog

**ALT-005C: Already Subscribed**
- If user is already subscribed to this channel/playlist
- Behavior depends on service implementation
- May add duplicate (current behavior)
- Or reject with "Already subscribed" error
- Better UX: Check for duplicates before adding

**ALT-005D: Network Error**
- If unable to fetch channel/playlist info
- Service throws exception
- Error logged
- Dialog may close but subscription incomplete
- User should see error feedback

---

## UC-DLG-006: Cancel Subscription Dialog

**Preconditions:**
- Add Subscription dialog is open

**User Actions:**
1. User clicks "Cancel" button
OR
1. User clicks outside dialog area
OR
1. User presses Escape key (if implemented)

**Expected System Response:**
1. CloseAddSubscriptionDialogCommand is executed
2. IsAddSubscriptionDialogOpen set to false
3. Dialog closes
4. Input is preserved (not cleared)

**Expected UI Changes:**
- Dialog disappears
- Overlay disappears
- Subscriptions view becomes fully visible
- No subscription is added
- User returns to previous tab (Channels or Playlists)

**Success Criteria:**
- Dialog closes immediately
- No side effects
- View remains in same state as before dialog opened

**Alternative Flows:**
None - cancel is always successful

---

## UC-DLG-007: Error Dialog Display

**Preconditions:**
- Application encounters a MakeItOfflineException
- GlobalExceptionHandler is configured
- Error tracking service is available

**User Actions:**
1. User performs action that causes exception
2. Exception is caught and processed

**Expected System Response:**
1. MakeItOfflineException is thrown
2. ErrorTrackingService.TrackErrorAsync() is called
3. Error is logged to database and log files
4. ErrorDialog is created with ErrorDialogViewModel
5. ErrorDialogViewModel is initialized:
   - ErrorMessageProvider.GetMessageInfo() provides user-friendly details
   - Title, Message, Suggestions, and TechnicalDetails are set
6. ErrorDialog.ShowDialog() is called as modal dialog

**Expected UI Changes:**
- Modal error dialog appears centered on parent window
- Dialog: 500x400px, non-resizable
- Dialog contains:
  - Error icon (red triangle with exclamation) + Title
  - User-friendly error message
  - Suggestions box (light gray background):
    - Header: "What you can try:"
    - Bullet points with actionable suggestions
  - Expander: "Technical Details" (collapsed by default)
    - When expanded shows:
      - Exception type
      - Exception message
      - Stack trace
    - Monospace font for technical details
  - Buttons: "Copy Error" and "Close"
- Parent window is disabled (modal)

**Success Criteria:**
- Error information is clear and user-friendly
- Technical details are available for debugging
- User can copy error for reporting
- Dialog is modal (blocks parent window)

**Alternative Flows:**

**ALT-007A: Copy Error to Clipboard**
- User clicks "Copy Error" button
- CopyErrorCommand is executed
- Error text is formatted:
  ```
  [Title]

  [Message]

  Technical Details:
  [TechnicalDetails]
  ```
- Text is copied to system clipboard
- No visual confirmation (silent success)
- User can paste into bug report or email

**ALT-007B: Close Error Dialog**
- User clicks "Close" button
- Dialog closes
- User returns to parent window
- Error is already logged, no further action needed

**ALT-007C: Expand Technical Details**
- User clicks "Technical Details" expander
- Expander opens showing technical info
- Scrollbar appears if content is long
- User can read full stack trace
- Useful for developers and advanced users

---

## UC-DLG-008: Import Wizard - Step 1 (File Selection)

**Preconditions:**
- User has opened File menu
- User has clicked "Import from Tartube..." menu item

**User Actions:**
1. Import wizard window opens
2. User is on Step 1: File Selection

**Expected System Response:**
1. ImportWizardView opens as new window
2. ImportWizardViewModel is initialized
3. CurrentStep is set to 1
4. Default Tartube downloads path is detected based on OS
5. Auto-detection searches common Tartube database locations

**Expected UI Changes:**
- Import Wizard window appears (size: typically 800x600)
- Step indicator shows: Step 1 of 4
- Window title: "Import from Tartube - Make-It-Offline"
- Step 1 content shows:
  - Header: "Select Tartube Database"
  - Instructions: "Choose your Tartube database file to import"
  - File path textbox (shows SelectedFilePath)
  - "Browse..." button
  - "Auto-Detect" button
  - Tartube downloads path textbox (with default path)
  - Error message area (if any)
- Navigation buttons:
  - "Back" button (disabled on Step 1)
  - "Next" button (disabled until file selected)
  - "Cancel" button

**Success Criteria:**
- Wizard opens successfully
- Step 1 is displayed
- Default paths are populated
- User can interact with controls

**Alternative Flows:**

**ALT-008A: Auto-Detect Success**
- User clicks "Auto-Detect" button
- AutoDetectCommand is executed
- TartubeImportCoordinator.AutoDetectTartubeDatabase() is called
- Searches common locations:
  - ~/tartube-data/tartube.db
  - ~/.tartube/tartube.db
  - ~/Documents/tartube-data/tartube.db
- If found: SelectedFilePath is set to detected path
- ErrorMessage is cleared
- "Next" button becomes enabled
- Success logged

**ALT-008B: Auto-Detect Failure**
- User clicks "Auto-Detect"
- No database file found in common locations
- ErrorMessage is set with helpful text:
  - "No Tartube database found in common locations."
  - Lists paths that were checked
- SelectedFilePath remains empty
- "Next" button remains disabled
- User must manually browse for file

**ALT-008C: Manual File Selection**
- User clicks "Browse..." button
- File picker dialog opens
- User navigates to Tartube database file
- User selects file (tartube.db or tartube.json)
- SetSelectedFile() is called with chosen path
- SelectedFilePath is updated
- ErrorMessage is cleared
- "Next" button becomes enabled

---

## UC-DLG-009: Import Wizard - Step 2 (Preview and Options)

**Preconditions:**
- User is on Import Wizard Step 1
- User has selected valid Tartube database file
- User clicks "Next" button

**User Actions:**
1. User clicks "Next" button from Step 1

**Expected System Response:**
1. GoNextCommand is executed
2. LoadPreviewStatisticsAsync() is called
3. ImportOptions are created from current settings
4. TartubeImportCoordinator.GetPreviewAsync() is called
5. Tartube database is loaded and analyzed
6. PreviewStatistics are calculated:
   - TotalChannels
   - TotalPlaylists
   - TotalVideos
   - Subscribed channels count
   - Subscribed playlists count
7. Warnings are collected (if any issues found)
8. CurrentStep changes to 2
9. Preview data is displayed

**Expected UI Changes:**
- Step indicator shows: Step 2 of 4
- Step 2 content shows:
  - Header: "Preview and Configure Import"
  - Preview statistics section:
    - "Found X channels (Y subscribed)"
    - "Found X playlists (Y subscribed)"
    - "Found X videos"
  - Import options checkboxes:
    - ☑ "Skip duplicate videos" (checked by default)
    - ☑ "Mark channels as subscribed" (checked by default)
    - ☐ "Preserve auto-download settings" (unchecked by default)
    - ☑ "Import playlists" (checked by default)
    - ☑ "Import videos" (checked by default)
  - Tartube downloads path textbox (editable)
  - Warnings section (if any warnings)
- Navigation buttons:
  - "Back" button (enabled)
  - "Next" button replaced with "Start Import" button
  - "Cancel" button

**Success Criteria:**
- Preview loads within 5 seconds
- Statistics are accurate
- Options are clearly presented
- User can modify options before import
- No data is imported yet (preview only)

**Alternative Flows:**

**ALT-009A: Preview Load Failure**
- If database file is corrupted or invalid
- Error is caught
- ErrorMessage is set with details
- PreviewStatistics remains null
- "Start Import" button is disabled
- User must go back and select different file

**ALT-009B: Empty Tartube Database**
- If database has no channels, playlists, or videos
- Preview shows: "Found 0 channels, 0 playlists, 0 videos"
- Warning: "Tartube database appears to be empty"
- User can still proceed (import will complete quickly with no data)

**ALT-009C: Large Database**
- If database has > 10,000 videos
- Warning message: "Large database detected (X videos). Import may take several minutes."
- Progress will be tracked during import

**ALT-009D: Modify Options**
- User can check/uncheck any option
- Changes update corresponding ViewModel properties
- Options will be used during actual import
- No preview recalculation (options don't affect preview counts)

---

## UC-DLG-010: Import Wizard - Step 3 (Progress)

**Preconditions:**
- User is on Import Wizard Step 2
- Preview loaded successfully
- User clicks "Start Import" button

**User Actions:**
1. User clicks "Start Import" button

**Expected System Response:**
1. StartImportCommand is executed
2. IsImporting is set to true
3. CurrentStep changes to 3
4. Progress<ImportProgress> is created
5. TartubeImportCoordinator.ImportFromTartubeAsync() is called
6. Import process begins:
   - Phase 1: Loading - Read Tartube database
   - Phase 2: Validating - Check data integrity
   - Phase 3: ImportingChannels - Create Channel records
   - Phase 4: ImportingPlaylists - Create Playlist records
   - Phase 5: ImportingVideos - Create Video records
   - Phase 6: CreatingRelationships - Link videos to channels/playlists
   - Phase 7: Complete
7. Progress updates are sent every few seconds
8. ProgressPercent and ProgressMessage are updated
9. On completion:
   - ImportResult contains statistics
   - Warnings and Errors are collected
   - ImportSuccessful is set to true/false
   - CurrentStep changes to 4

**Expected UI Changes:**
- Step indicator shows: Step 3 of 4
- Step 3 content shows:
  - Header: "Importing Data..."
  - Large progress bar (indeterminate or showing percentage)
  - Progress percentage: "XX%"
  - Progress message: "Loading Tartube data..." (changes by phase)
  - Current phase indicator
- Navigation buttons:
  - All buttons disabled during import
  - Cancel button enabled but shows warning if clicked
- Window cannot be closed during import

**Success Criteria:**
- Progress updates smoothly
- Each phase completes in reasonable time
- User can see what's happening
- Import cannot be interrupted accidentally
- On completion, moves to Step 4 automatically

**Alternative Flows:**

**ALT-010A: Slow Import (Large Database)**
- If database has many items (> 10,000 videos)
- Import may take 5-10 minutes
- Progress bar shows accurate percentage
- Phase messages update regularly
- User sees continuous progress (not frozen)

**ALT-010B: Import Error**
- If error occurs during any phase
- Exception is caught
- ImportSuccessful is set to false
- ErrorMessage is set with error details
- Import stops at current phase
- Partial data may be imported
- User advances to Step 4 to see results

**ALT-010C: Cancel During Import (Future)**
- If user clicks Cancel during import
- Show confirmation: "Import in progress. Are you sure you want to cancel?"
- If confirmed: Cancel token is triggered
- Import stops gracefully
- Partial data may remain in database
- Currently: Cancel is disabled during import

---

## UC-DLG-011: Import Wizard - Step 4 (Results)

**Preconditions:**
- Import has completed (success or failure)
- CurrentStep has changed to 4
- ImportResult is available (or ErrorMessage if failed)

**User Actions:**
1. Import completes and user is automatically on Step 4

**Expected System Response:**
1. Step 4 is displayed
2. Import results are shown
3. IsImporting is set to false
4. ImportComplete is set to true

**Expected UI Changes:**
- Step indicator shows: Step 4 of 4
- Step 4 content shows one of two states:

**Success State:**
- Header: "Import Complete!" (green text)
- Success icon (checkmark)
- Statistics:
  - "Successfully imported X items"
  - "X channels imported"
  - "X playlists imported"
  - "X videos imported"
  - "X duplicates skipped"
- Warnings section (if any):
  - Yellow warning icon
  - List of warning messages
- Buttons:
  - "View Library" (navigates to Library view)
  - "Close" (closes wizard)

**Failure State:**
- Header: "Import Failed" (red text)
- Error icon (X)
- Error message with details
- Errors section:
  - Red error icon
  - List of error messages
- Partial success info (if applicable):
  - "X items were imported before error occurred"
- Buttons:
  - "View Logs" (opens log directory)
  - "Try Again" (returns to Step 1)
  - "Close"

**Success Criteria:**
- Results clearly indicate success or failure
- Import statistics are accurate
- Warnings are informative but don't block success
- User knows what was imported
- User can take next action (view library or retry)

**Alternative Flows:**

**ALT-011A: Partial Success**
- Some items imported, some failed
- ImportSuccessful may be true or false depending on threshold
- Show both:
  - Success statistics for imported items
  - Error list for failed items
- User can view what succeeded and investigate failures

**ALT-011B: Close Wizard**
- User clicks "Close" button
- ImportWizardViewModel.Close() is called
- Cleanup occurs
- Wizard window closes
- User returns to main application window
- Imported data is available in Library and Subscriptions

**ALT-011C: View Library**
- User clicks "View Library" button
- Wizard closes
- Main window activates
- Navigates to Library view
- User can see imported videos immediately

**ALT-011D: Try Again**
- If import failed
- User clicks "Try Again"
- CurrentStep resets to 1
- Previous selections are cleared
- User can select different file or options
- Previous partial imports remain in database (may cause duplicates)

---

## UC-DLG-012: Navigate Back in Wizard

**Preconditions:**
- User is on Step 2, 3, or 4 of Import Wizard
- "Back" button is enabled

**User Actions:**
1. User clicks "Back" button

**Expected System Response:**
1. GoBackCommand is executed
2. CurrentStep decrements by 1
3. Previous step is displayed

**Expected UI Changes:**
- Step indicator updates
- Content area shows previous step
- All data from previous step is preserved
- "Next" button state depends on validation

**Success Criteria:**
- Navigation backward is smooth
- No data loss
- User can review/modify previous choices

**Alternative Flows:**

**ALT-012A: Back from Step 2 to Step 1**
- File selection is preserved
- User can change file or use same file
- Can click Next again to return to Step 2
- Preview will reload

**ALT-012B: Back Disabled**
- On Step 1: Back button is disabled (no previous step)
- During import (Step 3): Back button is disabled
- User cannot go back during active import

---

## Dialog Design Patterns

### Modal Overlay Pattern
All dialogs use this pattern:
1. Semi-transparent black overlay (#AA000000 or #CC000000)
2. Centered dialog box
3. Rounded corners (8-12px)
4. Padding (20-32px)
5. Box shadow for depth
6. Modal behavior (blocks parent window)

### Dialog Actions
Standard button layout:
- Cancel/Back on left side (secondary button style)
- Confirm/Next/Save on right side (primary button style)
- Dangerous actions (Delete) use warning colors

### Focus Management
- Focus is set to first input control on open
- Tab order is logical (top to bottom, left to right)
- Enter key submits form (on primary button)
- Escape key closes dialog (if implemented)

### Validation Feedback
- Inline validation (as user types)
- Error messages below controls
- Red borders on invalid controls
- Prevent submission if invalid

### Progress Indication
- Loading spinners for async operations
- Progress bars for multi-step processes
- Percentage text for long operations
- Phase indicators for workflows
