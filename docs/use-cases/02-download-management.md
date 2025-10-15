# Download Management - UI Use Cases

This document describes all download-related workflows in the Make-It-Offline application, covering the simple Downloads view and the advanced Queue management.

## UC-DL-001: Add Single Download via Dialog

**Preconditions:**
- Application is running
- User is on Downloads view or any other view
- "+ Add Download" button is visible in sidebar

**User Actions:**
1. User clicks "+ Add Download" button in left sidebar

**Expected System Response:**
1. ShowAddDownloadDialogCommand is executed
2. IsAddDownloadDialogOpen property becomes true
3. Add Download dialog appears as overlay

**Expected UI Changes:**
- Semi-transparent black overlay (#AA000000) covers entire application window
- Dialog box appears centered on screen:
  - Width: 600px
  - Height: 450px
  - Background: #252525
  - Border: 1px solid #3A3A3A
  - Corner radius: 12px
  - Padding: 32px
- Dialog contains:
  - Header: "Add Download" (24pt, bold)
  - Subheader: "Enter a video URL to download"
  - URL textbox with watermark: "https://www.youtube.com/watch?v=..."
  - "Save to" label
  - Download folder path textbox (shows current download folder)
  - "Browse..." button (non-functional in current implementation)
  - Two action buttons:
    - "Cancel" (secondary button, left side)
    - "Download" (primary button, right side)
- NewDownloadUrl is cleared to empty string
- Focus is set to URL textbox

**Success Criteria:**
- Dialog appears instantly (< 50ms)
- Dialog is modal (blocks interaction with main window)
- URL textbox is ready for input
- Previous URL input is cleared

**Alternative Flows:**
None - dialog always opens when button is clicked

---

## UC-DL-002: Submit Download from Dialog

**Preconditions:**
- Add Download dialog is open
- User has entered a valid URL in the URL textbox

**User Actions:**
1. User enters video URL: "https://www.youtube.com/watch?v=dQw4w9WgXcQ"
2. User clicks "Download" button

**Expected System Response:**
1. AddDownloadCommand is executed
2. NewDownloadUrl is validated (not empty/whitespace)
3. New DownloadItem is created with:
   - Url: entered URL
   - Title: "Fetching video info..."
   - Status: Queued
   - ProgressInfo: "Fetching info..."
   - QueueId: new Guid
   - AddedDate: DateTime.Now
4. DownloadItem is added to DownloadItems collection
5. Dialog closes (IsAddDownloadDialogOpen = false)
6. NewDownloadUrl is cleared
7. Background task starts:
   - Fetch video info via yt-dlp
   - Update DownloadItem with video metadata (title, thumbnail, duration, etc.)
   - Start actual download
8. If on Downloads view, new item appears in list immediately

**Expected UI Changes:**
- Dialog disappears
- Main window becomes fully visible again
- If on Downloads view:
  - New download item appears at bottom of list with:
    - Placeholder thumbnail (movie icon)
    - Title: "Fetching video info..."
    - Progress bar at 0%
    - Progress text: "Fetching info..."
    - Action buttons visible
- Item status progresses through states:
  1. Queued → "Fetching info..."
  2. Downloading → Progress bar fills, speed shown
  3. Complete → "Complete - XX MB"

**Success Criteria:**
- Dialog closes immediately
- Download item appears in list
- Background fetch starts within 500ms
- Video info is retrieved within 5 seconds (network dependent)
- Download begins automatically after info fetch

**Alternative Flows:**

**ALT-002A: Empty URL Submitted**
- If NewDownloadUrl is empty or whitespace
- AddDownloadCommand returns early (no action)
- Dialog remains open
- No validation message shown (user can try again)

**ALT-002B: Invalid URL**
- If URL is invalid (not a supported site)
- DownloadItem is created and added to list
- Background task attempts to fetch info
- Fetch fails with error
- DownloadItem status changes to Failed
- ErrorMessage is set: "Failed to fetch video info: [error details]"
- User sees failed item in list with error message

**ALT-002C: Network Error During Fetch**
- If network is unavailable
- Background task catches exception
- DownloadItem status set to Failed
- ErrorMessage: "Network error: Unable to connect"
- User can retry download later

**ALT-002D: Download Already Exists**
- Current implementation does not check for duplicates
- Duplicate URL will be added as separate item
- Both downloads will proceed independently

---

## UC-DL-003: Cancel Download Dialog

**Preconditions:**
- Add Download dialog is open
- User may or may not have entered URL

**User Actions:**
1. User clicks "Cancel" button
OR
1. User clicks outside the dialog (on the overlay)
OR
1. User presses Escape key

**Expected System Response:**
1. CloseAddDownloadDialogCommand is executed
2. IsAddDownloadDialogOpen is set to false
3. Dialog closes
4. NewDownloadUrl is left as-is (will be cleared on next open)

**Expected UI Changes:**
- Dialog disappears
- Overlay disappears
- Main window becomes fully interactive
- No download is added to list
- User returns to previous view

**Success Criteria:**
- Dialog closes instantly
- No side effects (no download created)
- Focus returns to main window

**Alternative Flows:**
None - cancel is always successful

---

## UC-DL-004: Cancel Active Download

**Preconditions:**
- At least one download is in Downloading or Queued state
- User is viewing Downloads view or Queue view
- Download item is visible in list

**User Actions:**
1. User locates downloading item in list
2. User clicks cancel button (❌ icon) for that item

**Expected System Response:**
1. CancelDownloadCommand is executed with DownloadItem parameter
2. DownloadItem.Status is set to Cancelled
3. DownloadItem.ProgressInfo is set to "Cancelled"
4. Download process is interrupted (if in progress)
5. Partial file may remain in download folder

**Expected UI Changes:**
- Item's status icon changes to cancelled indicator
- Progress bar stops updating
- Progress text shows: "Cancelled"
- Download speed disappears
- Cancel button may become disabled or hidden
- Retry button becomes available
- Remove button remains available

**Success Criteria:**
- Download stops within 1 second
- Status updates immediately in UI
- Network activity ceases
- Resources are cleaned up

**Alternative Flows:**

**ALT-004A: Cancel Queued Download**
- If download is Queued (not yet started)
- Status immediately changes to Cancelled
- No network activity to stop
- Item remains in list for user review

**ALT-004B: Cancel Completed Download**
- If download is already Complete
- Cancel button should be disabled or hidden
- No action taken if somehow clicked
- Alternative: Remove button should be used instead

---

## UC-DL-005: Retry Failed Download

**Preconditions:**
- At least one download is in Failed or Cancelled state
- User is viewing Downloads view or Queue view
- Failed download item is visible in list

**User Actions:**
1. User locates failed/cancelled item in list
2. User clicks retry button (🔄 icon) for that item

**Expected System Response:**
1. RetryDownloadCommand is executed with DownloadItem parameter
2. DownloadItem properties are reset:
   - Status: Queued
   - Progress: 0
   - ProgressInfo: "Retrying..."
   - ErrorMessage: cleared
3. Background task is started:
   - Attempt to download video again
   - Use same URL and settings as original attempt
4. Download proceeds through normal lifecycle

**Expected UI Changes:**
- Item's status changes from Failed/Cancelled to Queued
- Progress bar resets to 0%
- Progress text shows: "Retrying..."
- Error message (if visible) disappears
- Status color changes from red/gray to blue
- Retry button may become disabled during download
- Cancel button becomes available

**Success Criteria:**
- Download restarts within 1 second
- Progress updates appear as download proceeds
- If retry succeeds, item shows Complete status
- If retry fails again, item returns to Failed with new error message

**Alternative Flows:**

**ALT-005A: Retry Permanently Failed URL**
- If URL is invalid or permanently removed
- Retry will fetch info and fail again
- Same error may appear
- User can remove item if it cannot be recovered

**ALT-005B: Retry with Network Restored**
- If previous failure was network-related
- Retry should succeed once network is available
- Download completes normally

**ALT-005C: Multiple Retry Attempts**
- User can retry as many times as desired
- Each retry resets progress and attempts download
- RetryCount could be tracked (currently not implemented)

---

## UC-DL-006: Remove Download from List

**Preconditions:**
- At least one download exists in DownloadItems list
- User is viewing Downloads view
- Download item is visible (any status)

**User Actions:**
1. User locates download item in list
2. User clicks remove button (🗑️ icon) for that item

**Expected System Response:**
1. RemoveDownloadCommand is executed with DownloadItem parameter
2. DownloadItem is removed from DownloadItems collection
3. No database deletion (Downloads view is in-memory only)
4. Downloaded file remains on disk (if download completed)

**Expected UI Changes:**
- Item disappears from list immediately
- List re-flows to fill space
- Item count in header decreases by 1
- If item was last in list, list may show empty state

**Success Criteria:**
- Item is removed instantly
- No visual glitches or layout issues
- Other downloads continue unaffected
- No data loss for other items

**Alternative Flows:**

**ALT-006A: Remove Active Download**
- If download is currently Downloading
- Remove button removes from list but download may continue in background
- Better UX: Cancel download first, then remove
- Current implementation: removes immediately without canceling

**ALT-006B: Remove Last Item**
- If this is the only item in list
- List becomes empty
- Empty state message could be shown (not currently implemented)

**ALT-006C: Remove from Queue View**
- If using Queue Management
- Use RemoveCommand from QueueViewModel instead
- Removal also deletes from database queue table
- More thorough cleanup

---

## UC-DL-007: Monitor Download Progress

**Preconditions:**
- At least one download is in Downloading state
- User is viewing Downloads view
- Download is actively transferring data

**User Actions:**
1. User observes download item in list (no interaction required)

**Expected System Response:**
1. DownloadService updates DownloadItem properties in real-time:
   - Progress: 0-100 (percentage)
   - DownloadedBytes: increments as data transfers
   - TotalBytes: set after info fetch
   - DownloadSpeed: bytes per second
   - ProgressInfo: descriptive text
2. Updates occur every 100-500ms during download
3. ObservableObject notifications trigger UI updates

**Expected UI Changes:**
- Progress bar fills from left to right (0% → 100%)
- Progress text updates continuously:
  - Format: "XX% - XXX MB / XXX MB - XX MB/s"
  - Example: "45.2% - 150 MB / 332 MB - 2.5 MB/s"
- Download speed changes based on network conditions
- ETA calculated and displayed (if implemented)
- Visual indicators:
  - Blue progress bar during download
  - Smooth animation as progress increases
  - Speed and bytes update several times per second

**Success Criteria:**
- Progress updates are smooth (no jumping or stuttering)
- Percentages are accurate
- File size calculations are correct
- Speed measurements are reasonable
- UI remains responsive during updates

**Alternative Flows:**

**ALT-007A: Slow Download**
- If download speed is very slow (< 100 KB/s)
- Progress bar moves very slowly
- Speed shows accurate low value
- Download continues normally

**ALT-007B: Variable Speed**
- If network speed fluctuates
- Speed value changes accordingly
- Progress bar speed varies
- Average speed could be shown (not currently implemented)

**ALT-007C: Stalled Download**
- If download appears stuck (no progress for > 30 seconds)
- Progress bar stops moving
- Speed may drop to 0
- Current implementation: no automatic timeout
- User should cancel and retry

---

## UC-DL-008: Add Download to Queue (Queue Management)

**Preconditions:**
- Application is running
- User has navigated to Queue view
- Queue management is initialized

**User Actions:**
1. User clicks "+ Add URL" button in toolbar

**Expected System Response:**
1. ShowAddUrlDialogCommand is executed
2. IsAddUrlDialogOpen property becomes true
3. Add URL dialog appears as overlay

**Expected UI Changes:**
- Dialog overlay appears over Queue view
- Dialog box (600x300px) contains:
  - Header: "Add URL to Queue"
  - Subheader: "Enter a video URL to add to the download queue"
  - URL textbox with watermark
  - "Cancel" and "Add to Queue" buttons
- NewUrl property is cleared
- Focus is on URL textbox

**Success Criteria:**
- Dialog opens instantly
- Previous input is cleared
- Dialog is modal

**Alternative Flows:**
None - dialog always opens

---

## UC-DL-009: Submit URL to Queue

**Preconditions:**
- Add URL dialog is open (Queue view)
- User has entered valid URL

**User Actions:**
1. User types URL in textbox
2. User clicks "Add to Queue" button

**Expected System Response:**
1. AddUrlCommand is executed
2. URL is validated (not empty/whitespace)
3. QueueManager.AddToQueueAsync() is called with URL
4. DownloadQueueItem is created in database:
   - URL: entered URL
   - Status: Queued
   - Priority: Normal
   - QueuedDate: DateTime.Now
   - Order: next available
5. DownloadItem is created and added to QueueItems collection
6. Dialog closes
7. Success is logged

**Expected UI Changes:**
- Dialog closes immediately
- New item appears in queue list at bottom
- Item shows:
  - Status icon: Queued (gray)
  - Priority badge: "Normal" (gray)
  - URL text
  - Title: "Fetching info..." or URL
  - Progress: 0%
  - Action buttons visible
- Queue statistics update:
  - Total items +1
  - Queued items +1
- Item count in header updates

**Success Criteria:**
- Item appears in queue within 100ms
- Database insert succeeds
- Queue order is maintained
- Statistics are accurate

**Alternative Flows:**

**ALT-009A: Empty URL**
- If URL is empty/whitespace
- Warning is logged
- Dialog remains open
- No item added

**ALT-009B: Duplicate URL**
- Current implementation allows duplicates
- Both items will be queued separately
- Each will download independently

**ALT-009C: Invalid URL**
- URL is added to queue regardless of validity
- Validation occurs when download starts
- If invalid, item will fail with error message

---

## UC-DL-010: Add Multiple URLs to Queue

**Preconditions:**
- User is on Queue view
- Queue management is initialized

**User Actions:**
1. User clicks "+ Add Multiple" button in toolbar

**Expected System Response:**
1. ShowAddMultipleDialogCommand is executed
2. IsAddMultipleDialogOpen becomes true
3. Add Multiple dialog appears

**Expected UI Changes:**
- Dialog overlay appears (700x500px)
- Dialog contains:
  - Header: "Add Multiple URLs"
  - Subheader: "Enter one URL per line to add multiple videos to the queue"
  - Large multiline textbox (260px height)
  - Watermark shows 3 example URLs
  - Text wrapping enabled
  - "Cancel" and "Add All to Queue" buttons
- MultipleUrls property is cleared
- Focus is on textbox

**Success Criteria:**
- Dialog opens instantly
- Textbox accepts multiple lines
- Scrolling works if many URLs entered

**Alternative Flows:**
None

---

## UC-DL-011: Submit Multiple URLs

**Preconditions:**
- Add Multiple dialog is open
- User has entered multiple URLs (one per line)

**User Actions:**
1. User types or pastes multiple URLs:
   ```
   https://www.youtube.com/watch?v=dQw4w9WgXcQ
   https://www.youtube.com/watch?v=9bZkp7q19f0
   https://www.youtube.com/watch?v=yCNwCrhAKV0
   ```
2. User clicks "Add All to Queue" button

**Expected System Response:**
1. AddMultipleCommand is executed
2. MultipleUrls text is split by newlines
3. Empty lines and whitespace are removed
4. Valid URLs are collected into list
5. QueueManager.AddBatchToQueueAsync() is called with URL list
6. For each URL:
   - DownloadQueueItem created in database
   - DownloadItem added to QueueItems collection
7. Dialog closes
8. Success logged with count

**Expected UI Changes:**
- Dialog closes
- Multiple new items appear in queue list
- Items appear in order entered
- Each item shows Queued status
- Queue statistics update:
  - Total items +N
  - Queued items +N
- Header item count updates

**Success Criteria:**
- All valid URLs are added
- Items appear in correct order
- Dialog closes after completion
- Batch operation is transactional (all or none)

**Alternative Flows:**

**ALT-011A: Empty Input**
- If MultipleUrls is empty/whitespace
- Warning logged
- Dialog remains open
- No items added

**ALT-011B: No Valid URLs**
- If all lines are empty after trimming
- Warning logged
- Dialog remains open
- Message: "No valid URLs found in input"

**ALT-011C: Mixed Valid/Invalid URLs**
- Valid URLs are added to queue
- Invalid URLs may fail during download
- All URLs are attempted (no pre-validation)

**ALT-011D: Partial Database Failure**
- If some URLs fail to insert
- Successful insertions remain
- Error is logged
- User sees partial success

---

## UC-DL-012: Start Queue Processing

**Preconditions:**
- User is on Queue view
- Queue contains items in Queued status
- Queue is not currently running

**User Actions:**
1. User clicks "Start" button (▶) in toolbar

**Expected System Response:**
1. StartQueueCommand is executed
2. QueueManager.StartQueueAsync() is called
3. Queue processing begins:
   - Up to MaxConcurrentDownloads items start downloading
   - Items are processed by priority and order
   - High priority items start first
4. Items transition from Queued to Downloading
5. Success logged

**Expected UI Changes:**
- Items begin showing download progress
- Status icons change from gray (Queued) to blue (Downloading)
- Progress bars appear and start filling
- Download speeds appear
- Statistics update:
  - Queued items decreases
  - Downloading items increases
  - Average speed begins calculating
- "Start" button may become disabled
- "Stop" button becomes enabled

**Success Criteria:**
- Downloads begin within 1 second
- Correct number of concurrent downloads (respects MaxConcurrentDownloads)
- Priority order is respected
- Progress updates appear immediately

**Alternative Flows:**

**ALT-012A: Queue Already Running**
- If queue is already processing
- Command may be no-op or restart queue
- No duplicate downloads started

**ALT-012B: No Queued Items**
- If all items are Complete, Failed, or Downloading
- Start command has no effect
- User sees no change
- Log message indicates nothing to start

**ALT-012C: Concurrent Limit Reached**
- If MaxConcurrentDownloads items already downloading
- New items remain Queued
- As downloads complete, queued items start automatically

---

## UC-DL-013: Stop Queue Processing

**Preconditions:**
- Queue is currently processing
- One or more items are Downloading
- User is on Queue view

**User Actions:**
1. User clicks "Stop" button (⏸) in toolbar

**Expected System Response:**
1. StopQueueCommand is executed
2. QueueManager.StopQueueAsync() is called
3. Queue processing stops:
   - Currently downloading items may continue or pause
   - No new items start downloading
   - Queue is marked as stopped
4. Success logged

**Expected UI Changes:**
- Currently downloading items may:
  - Continue to completion (graceful stop)
  - OR pause immediately (hard stop)
- No additional items start downloading
- "Stop" button may become disabled
- "Start" button becomes enabled
- Statistics continue updating for active downloads

**Success Criteria:**
- Queue stops accepting new items
- Active downloads handled gracefully
- No data corruption
- Queue can be restarted

**Alternative Flows:**

**ALT-013A: No Active Downloads**
- If queue is running but no items downloading
- Stop still marks queue as stopped
- Prevents future items from starting

**ALT-013B: Stop During Batch Add**
- If items are being added while stop is clicked
- New items are added but not started
- Remain in Queued state

---

## UC-DL-014: Pause All Downloads

**Preconditions:**
- Queue is processing
- Multiple items are Downloading
- User is on Queue view

**User Actions:**
1. User clicks "Pause All" button (⏸) in toolbar

**Expected System Response:**
1. PauseAllCommand is executed
2. QueueManager.PauseAllAsync() is called
3. All Downloading items transition to Paused:
   - Downloads are suspended
   - Network transfers stop
   - Progress is saved
   - Items remain in queue
4. Success logged

**Expected UI Changes:**
- All downloading items show Paused status
- Status icons change to pause indicator (orange)
- Progress bars stop updating
- Download speeds disappear
- Resume buttons become available on each item
- "Resume All" button becomes available in toolbar

**Success Criteria:**
- All downloads pause within 2 seconds
- Progress is preserved
- Downloads can be resumed later
- No data loss

**Alternative Flows:**

**ALT-014A: No Active Downloads**
- If no items are Downloading
- Command has no effect
- Log message indicates nothing to pause

**ALT-014B: Some Items Already Paused**
- Previously paused items remain paused
- Only currently downloading items are affected

---

## UC-DL-015: Resume All Downloads

**Preconditions:**
- One or more items are in Paused state
- User is on Queue view

**User Actions:**
1. User clicks "Resume All" button (▶) in toolbar

**Expected System Response:**
1. ResumeAllCommand is executed
2. QueueManager.ResumeAllAsync() is called
3. All Paused items transition to Downloading:
   - Downloads resume from saved progress
   - Network transfers restart
   - Progress continues from pause point
4. Respects MaxConcurrentDownloads limit
5. Success logged

**Expected UI Changes:**
- Paused items transition to Downloading
- Status icons change to downloading (blue)
- Progress bars resume updating
- Download speeds reappear
- Resume buttons become Pause buttons
- Statistics update

**Success Criteria:**
- Downloads resume within 2 seconds
- Progress continues from pause point
- Concurrent download limit respected
- No duplicate downloads

**Alternative Flows:**

**ALT-015A: Exceeds Concurrent Limit**
- If resuming all would exceed MaxConcurrentDownloads
- Only up to limit items resume immediately
- Remaining paused items wait in queue
- Resume by priority order

**ALT-015B: Network Unavailable**
- If network is down during resume attempt
- Items may transition to Downloading then quickly fail
- Or remain in Paused state with error

---

## Summary of Download States

### DownloadStatus Enum Values
1. **Queued**: Waiting to start, not yet downloading
2. **Downloading**: Actively transferring data
3. **Complete**: Successfully downloaded
4. **Failed**: Error occurred during download
5. **Cancelled**: User manually cancelled
6. **Paused**: User manually paused

### State Transitions
- Queued → Downloading: When download starts
- Downloading → Complete: Download finishes successfully
- Downloading → Failed: Error occurs
- Downloading → Cancelled: User cancels
- Downloading → Paused: User pauses
- Paused → Downloading: User resumes
- Failed → Queued: User retries
- Cancelled → Queued: User retries

### Priority Levels
1. **Low**: Processed last
2. **Normal**: Default priority
3. **High**: Processed first
