# Error Scenarios - UI Use Cases

This document describes error handling and recovery workflows in the Make-It-Offline application.

## UC-ERR-001: Download Fails - Network Error

**Preconditions:**
- Download is in progress or queued
- Network connection is lost or unstable

**User Actions:**
1. User has started a download
2. Network connection is interrupted during download

**Expected System Response:**
1. DownloadService detects network failure
2. Exception is thrown: IOException, WebException, or SocketException
3. Exception is caught in download task
4. DownloadItem.Status is set to Failed
5. DownloadItem.ErrorMessage is set: "Network error: Unable to connect"
6. Error is logged to application log
7. Download stops

**Expected UI Changes:**
- Download item status icon changes to red error icon (❌)
- Progress bar stops updating
- Progress text shows: "Failed"
- Error message appears below item (red text):
  - "Network error: Unable to connect"
- Retry button becomes available
- Cancel button may become disabled
- Remove button remains available

**Success Criteria:**
- Error is detected quickly (within 5 seconds of network loss)
- Error message is clear and actionable
- Download can be retried when network returns
- No data corruption
- Partial download file is preserved for resume (if supported)

**Alternative Flows:**

**ALT-001A: Network Restored**
- User waits for network to restore
- User clicks Retry button
- Download restarts successfully
- May resume from pause point (if supported) or restart from beginning

**ALT-001B: Multiple Downloads Fail**
- If multiple downloads are active when network fails
- All active downloads transition to Failed
- Each shows network error message
- User can "Retry All Failed" from Queue view

**ALT-001C: Network Timeout**
- If network is very slow but not completely down
- Download may timeout after 30-60 seconds
- Similar error handling as network failure
- ErrorMessage: "Network timeout - connection too slow"

---

## UC-ERR-002: Invalid URL Error

**Preconditions:**
- User attempts to add download with invalid URL

**User Actions:**
1. User opens Add Download dialog
2. User enters invalid URL: "not-a-valid-url"
3. User clicks "Download" button

**Expected System Response:**
1. DownloadItem is created (validation is minimal in dialog)
2. Item is added to DownloadItems list
3. Background task starts to fetch video info
4. yt-dlp attempts to process URL
5. yt-dlp returns error: "Unsupported URL"
6. Exception is thrown
7. DownloadItem.Status changes to Failed
8. ErrorMessage is set: "Invalid URL or unsupported site"

**Expected UI Changes:**
- Dialog closes (URL was accepted initially)
- Item appears in Downloads list
- Item quickly transitions from Queued → Failed
- Status shows: "Failed"
- Error message displayed: "Invalid URL or unsupported site"
- Retry button available (but will fail again)
- User should remove this item

**Success Criteria:**
- Invalid URLs are eventually caught
- Error message explains the problem
- User can remove failed item
- Application doesn't crash

**Alternative Flows:**

**ALT-002A: Typo in URL**
- User enters: "https://www.youtube.com/watch?v=invalid_id"
- yt-dlp may return: "Video not found" or "This video is unavailable"
- ErrorMessage: "Video not found or unavailable"
- User can correct URL and try again

**ALT-002B: Unsupported Site**
- User enters URL from unsupported video site
- yt-dlp error: "Unsupported URL: [url]"
- ErrorMessage: "Site not supported. Check yt-dlp documentation for supported sites."
- User should verify site is supported by yt-dlp

**ALT-002C: Malformed URL**
- User enters: "youtube.com/watch" (missing protocol)
- May be auto-corrected by yt-dlp (https:// prepended)
- OR fails with "Invalid URL format"

---

## UC-ERR-003: Disk Space Insufficient

**Preconditions:**
- User starts download
- Available disk space is less than video file size

**User Actions:**
1. User starts download of large video file (e.g., 2GB)
2. Available disk space is only 500MB

**Expected System Response:**
1. Download begins normally
2. File starts writing to disk
3. As download progresses, disk space fills
4. When disk is full, write operation fails
5. IOException is thrown: "Disk full" or "Not enough space"
6. Download stops
7. DownloadItem.Status → Failed
8. ErrorMessage: "Insufficient disk space"
9. Partial file remains on disk (user should clean up)

**Expected UI Changes:**
- Download progress stops (may be at 25%, 50%, etc.)
- Status icon turns red
- Error message displayed: "Insufficient disk space. Free up space and retry."
- Retry button available
- User should see actionable guidance

**Success Criteria:**
- Error is detected when disk is full
- Download stops gracefully
- Error message explains the problem
- User can free space and retry
- Application remains stable

**Alternative Flows:**

**ALT-003A: Check Space Before Download (Future)**
- Before starting download, check available space
- Compare to estimated video size (from yt-dlp info)
- If insufficient, show warning: "Not enough disk space for this download"
- Allow user to free space or change download location
- Currently: No pre-download space check

**ALT-003B: Free Space and Retry**
- User deletes files to free space
- User clicks Retry button
- Download restarts and completes successfully

**ALT-003C: Change Download Location**
- User opens Settings
- Changes download folder to drive with more space
- Retries download
- Download succeeds in new location

---

## UC-ERR-004: yt-dlp Not Found

**Preconditions:**
- yt-dlp executable is not installed or not in PATH
- yt-dlp path in settings is incorrect

**User Actions:**
1. User attempts to download video
2. DownloadService tries to execute yt-dlp

**Expected System Response:**
1. DownloadService creates ProcessStartInfo for yt-dlp
2. Process.Start() is called
3. Win32Exception or FileNotFoundException is thrown
4. Exception message: "The system cannot find the file specified"
5. DownloadItem.Status → Failed
6. ErrorMessage: "yt-dlp not found. Please install yt-dlp or check path in Settings."
7. Error is logged with details

**Expected UI Changes:**
- Download item shows Failed status immediately
- Error message is displayed (red text):
  - "yt-dlp not found. Please install yt-dlp or check path in Settings."
  - May include link to yt-dlp installation guide
- User should open Settings to fix path
- All subsequent downloads will fail until fixed

**Success Criteria:**
- Error message is clear and actionable
- User knows how to resolve issue
- Settings link is provided (or path highlighted in error)

**Alternative Flows:**

**ALT-004A: Incorrect Path in Settings**
- User has yt-dlp installed but path is wrong
- Error message: "yt-dlp not found at: [path]. Check Settings."
- User opens Settings
- Corrects yt-dlp path to correct location
- Saves settings
- Retries download
- Download succeeds

**ALT-004B: yt-dlp Not Executable**
- On Linux/Mac, yt-dlp file exists but lacks execute permission
- Error: "Permission denied"
- User needs to: chmod +x /path/to/yt-dlp
- Then retry download

**ALT-004C: Auto-Install yt-dlp (Future)**
- Detect yt-dlp is missing on first use
- Offer to download and install yt-dlp automatically
- Show progress during installation
- Configure path automatically
- Currently: Manual installation required

---

## UC-ERR-005: FFmpeg Not Found

**Preconditions:**
- FFmpeg is required for format conversion
- FFmpeg is not installed or path is incorrect

**User Actions:**
1. User downloads video requiring format conversion
2. DownloadService needs FFmpeg for post-processing

**Expected System Response:**
1. yt-dlp completes download
2. yt-dlp attempts to call FFmpeg for conversion
3. FFmpeg is not found
4. yt-dlp error: "FFmpeg not found"
5. Download may partially succeed (video file exists but not converted)
6. DownloadItem.Status → Complete or Failed (depending on severity)
7. ErrorMessage or Warning: "FFmpeg not found. Video downloaded but not converted."

**Expected UI Changes:**
- If download completes without conversion:
  - Status may show Complete (video file exists)
  - Warning message: "Downloaded but format conversion failed. Install FFmpeg."
- If download requires FFmpeg:
  - Status shows Failed
  - Error message: "FFmpeg required but not found. Install FFmpeg or check path in Settings."

**Success Criteria:**
- User gets video file even if FFmpeg missing (if possible)
- Error message explains FFmpeg is needed
- Instructions to install FFmpeg are provided

**Alternative Flows:**

**ALT-005A: Download Without Conversion**
- If video is already in preferred format
- FFmpeg is not needed
- Download completes successfully
- No error occurs

**ALT-005B: Install FFmpeg**
- User reads error message
- User installs FFmpeg
- User opens Settings
- User sets correct FFmpeg path
- User retries download
- Conversion succeeds

---

## UC-ERR-006: Video No Longer Available

**Preconditions:**
- User attempts to download video
- Video has been deleted or made private

**User Actions:**
1. User adds video URL to download
2. Video was deleted after URL was shared

**Expected System Response:**
1. yt-dlp attempts to fetch video info
2. yt-dlp error: "Video unavailable: This video is private/deleted"
3. Download fails immediately
4. DownloadItem.Status → Failed
5. ErrorMessage: "Video unavailable: This video is private or has been deleted"

**Expected UI Changes:**
- Item shows Failed status
- Error message displayed:
  - "Video unavailable: This video is private or has been deleted"
- Retry button available but will fail again
- User should remove this item

**Success Criteria:**
- Error is detected quickly (within 5 seconds)
- Error message is specific to problem
- User understands video cannot be downloaded
- No retry loop

**Alternative Flows:**

**ALT-006A: Age-Restricted Video**
- Video requires age verification
- yt-dlp may fail with: "Sign in to confirm your age"
- ErrorMessage: "Age-restricted video. Cannot download without authentication."
- Future: Support cookies for authentication

**ALT-006B: Geo-Blocked Video**
- Video not available in user's country
- yt-dlp error: "Video not available in your country"
- ErrorMessage: "Video is geo-blocked in your region"
- User may need VPN to access

**ALT-006C: Copyright Takedown**
- Video removed due to copyright claim
- Error message indicates copyright issue
- User cannot download this video

---

## UC-ERR-007: Permission Denied (Download Folder)

**Preconditions:**
- Download folder path is set in Settings
- User lacks write permission to folder

**User Actions:**
1. User starts download
2. DownloadService attempts to write file to download folder

**Expected System Response:**
1. File write operation is attempted
2. UnauthorizedAccessException is thrown
3. Download fails
4. DownloadItem.Status → Failed
5. ErrorMessage: "Permission denied. Cannot write to download folder. Check folder permissions."

**Expected UI Changes:**
- Download fails immediately or early in progress
- Error message displayed:
  - "Permission denied. Cannot write to download folder."
  - "Check folder permissions or change download folder in Settings."
- Retry button available
- User should fix permissions or change folder

**Success Criteria:**
- Error message clearly indicates permission issue
- Suggests solutions (check permissions or change folder)
- User can resolve and retry

**Alternative Flows:**

**ALT-007A: Folder Doesn't Exist**
- Download folder path is invalid (doesn't exist)
- DirectoryNotFoundException is thrown
- ErrorMessage: "Download folder not found. Check path in Settings."
- Future: Auto-create folder if it doesn't exist

**ALT-007B: Read-Only Folder**
- Folder exists but is read-only
- Write fails with "Read-only file system"
- User must change folder or remove read-only attribute

**ALT-007C: Network Drive Unavailable**
- Download folder is on network drive
- Network drive is disconnected
- Error: "Network path not found"
- User should reconnect drive or change to local folder

---

## UC-ERR-008: Database Connection Failure

**Preconditions:**
- Application attempts to access SQLite database
- Database file is locked, corrupted, or inaccessible

**User Actions:**
1. User performs action requiring database access
   - Navigate to Library
   - Add to Queue
   - View Subscriptions

**Expected System Response:**
1. Database query is attempted
2. SqliteException is thrown
3. Error is caught in service layer
4. DatabaseException is created
5. Error is logged
6. User-friendly error message is prepared
7. Error dialog is shown (or inline error in view)

**Expected UI Changes:**
- If navigating to Library:
  - Library view shows error state
  - Message: "Unable to load library. Database error."
  - "Retry" button available
- If adding to Queue:
  - Dialog shows error
  - Message: "Unable to add to queue. Database error."
  - Item not added
- Error dialog may appear:
  - Title: "Database Error"
  - Message: "Unable to access database. The database may be locked or corrupted."
  - Suggestions:
    - "Close other instances of Make-It-Offline"
    - "Restart the application"
    - "Check database file permissions"
  - Technical details include stack trace

**Success Criteria:**
- Error is caught gracefully (no crash)
- User gets actionable error message
- User can retry or restart application
- Data integrity is preserved

**Alternative Flows:**

**ALT-008A: Database Locked**
- Another process has database file locked
- SQLite error: "database is locked"
- ErrorMessage: "Database is locked by another process. Close other instances."
- User should close other instances and retry

**ALT-008B: Database Corrupted**
- Database file is corrupted
- SQLite error: "database disk image is malformed"
- ErrorMessage: "Database is corrupted. A backup and recovery may be needed."
- User should contact support or restore from backup
- Future: Auto-repair or backup/restore feature

**ALT-008C: Disk Full During Write**
- Database write fails due to no disk space
- Error: "disk I/O error"
- Same handling as UC-ERR-003

---

## UC-ERR-009: Settings Load Failure

**Preconditions:**
- Application starts
- Settings file is missing, corrupted, or inaccessible

**User Actions:**
1. User launches application

**Expected System Response:**
1. SettingsService.LoadSettingsAsync() is called
2. File read fails or JSON deserialization fails
3. Exception is caught in try-catch
4. Error is logged: "Failed to load settings"
5. Default AppSettings object is created
6. Application continues with defaults
7. No error dialog shown (graceful degradation)

**Expected UI Changes:**
- Application starts normally
- Default settings are used:
  - Download folder: ~/Videos/Make-It-Offline
  - Max concurrent: 3
  - Quality: best
  - etc.
- If user opens Settings, sees default values
- User can modify and save new settings

**Success Criteria:**
- Application doesn't crash on settings failure
- Defaults are reasonable
- User can create new settings
- Error is logged for debugging

**Alternative Flows:**

**ALT-009A: Corrupted JSON**
- Settings file contains invalid JSON
- JsonException is thrown during deserialization
- Defaults are used
- Old settings file may be backed up
- User starts fresh with defaults

**ALT-009B: Missing Settings File**
- First run or settings file deleted
- FileNotFoundException (normal on first run)
- Defaults are created and saved
- Settings file is created for next run

**ALT-009C: Partial Settings**
- Settings file has some but not all properties
- Deserialization succeeds with default values for missing properties
- Application merges saved + defaults
- Next save writes complete settings

---

## UC-ERR-010: Subscription Check Failure

**Preconditions:**
- User is on Subscriptions view
- User clicks "Check All Now"
- Network or API error occurs

**User Actions:**
1. User clicks "Check All Now" button

**Expected System Response:**
1. CheckAllNowCommand is executed
2. IsCheckingSubscriptions → true
3. BackgroundPollingService.CheckAllSubscriptionsAsync() is called
4. For each subscription, fetch latest videos from yt-dlp
5. If network error occurs:
   - Exception is thrown
   - Error is caught
   - Logged: "Error checking all subscriptions"
6. IsCheckingSubscriptions → false
7. No crash, graceful failure

**Expected UI Changes:**
- "Check All Now" button is disabled during check
- Loading indicator may appear
- If error occurs:
  - Button re-enables
  - Error message may appear (inline or toast notification):
    - "Failed to check subscriptions. Check network connection."
- Statistics remain at previous values (not updated)
- Individual subscription items show last check time (unchanged)

**Success Criteria:**
- Subscription check failure doesn't crash app
- User can retry manually
- Error is logged for debugging
- Partial success is acceptable (some subscriptions checked)

**Alternative Flows:**

**ALT-010A: Partial Success**
- Some subscriptions check successfully
- Others fail due to network issues or unavailable channels
- Successful checks update subscription data
- Failed checks are skipped with warnings
- User sees mixed results

**ALT-010B: All Subscriptions Fail**
- Network is completely down
- All subscription checks fail
- Error message: "Unable to check subscriptions. No network connection."
- User should check network and retry

**ALT-010C: Individual Subscription Unavailable**
- One channel is deleted or private
- Check fails for that subscription
- Warning: "Channel unavailable: [name]"
- User may want to unsubscribe

---

## UC-ERR-011: Queue Manager Initialization Failure

**Preconditions:**
- Application starts
- Queue manager initialization encounters error

**User Actions:**
1. User launches application

**Expected System Response:**
1. MainWindowViewModel constructor runs
2. Attempts to initialize QueueViewModel
3. Database or service initialization fails
4. Exception is caught
5. Logged: "Failed to initialize queue management. Queue view will not be available."
6. _queueViewModel is set to null
7. Application continues without queue functionality

**Expected UI Changes:**
- Application starts normally
- Downloads view works
- Library view works
- Subscriptions view works
- Queue view: When user clicks "Queue" button
  - Navigation command checks _queueViewModel != null
  - If null, logs warning: "Queue view not available"
  - View doesn't switch (remains on current view)
  - OR shows empty state: "Queue management is not available"

**Success Criteria:**
- Application doesn't crash
- Other features work normally
- Queue view is disabled gracefully
- Error is logged for debugging
- User can still use basic Downloads view

**Alternative Flows:**

**ALT-011A: Retry Queue Initialization (Future)**
- Show message: "Queue management failed to initialize. Retry?"
- User clicks Retry button
- Attempt reinitialization
- If successful, queue view becomes available

**ALT-011B: Restart to Fix**
- User restarts application
- Initialization may succeed on second try
- If persistent, indicates serious issue (database corruption, etc.)

---

## UC-ERR-012: Import Wizard Errors

### Import File Not Found

**Preconditions:**
- User is on Import Wizard Step 1
- User has selected Tartube database file
- File is deleted before clicking Next

**User Actions:**
1. User selects file
2. File is externally deleted
3. User clicks "Next"

**Expected System Response:**
1. LoadPreviewStatisticsAsync() is called
2. File read operation fails
3. FileNotFoundException is thrown
4. Error is caught
5. ErrorMessage is set: "Database file not found. Please select a valid file."
6. PreviewStatistics remains null
7. CurrentStep stays at 1

**Expected UI Changes:**
- Error message appears in Step 1
- Red error text: "Database file not found. Please select a valid file."
- "Next" button remains enabled (user can try again)
- User must select file again

**Success Criteria:**
- Error is caught gracefully
- User can retry with valid file
- No crash

### Import Data Validation Error

**Preconditions:**
- User is importing Tartube data
- Tartube database has invalid or corrupted data

**User Actions:**
1. User proceeds through import wizard
2. Clicks "Start Import"

**Expected System Response:**
1. Import begins
2. Data validation phase detects issues:
   - Invalid video IDs
   - Missing required fields
   - Corrupt relationships
3. Warnings are collected
4. Import continues, skipping invalid records
5. Valid records are imported
6. Warnings are shown in results

**Expected UI Changes:**
- Import progresses normally
- Step 4 shows partial success:
  - "Import completed with warnings"
  - Statistics show successful imports
  - Warnings section lists issues:
    - "Skipped 5 videos with invalid data"
    - "Could not import 2 playlists (missing name)"
- User can still use imported data

**Success Criteria:**
- Valid data is imported
- Invalid data is skipped (not imported)
- Warnings explain what was skipped
- No data corruption

---

## Error Message Best Practices

### User-Friendly Messages
- Clear, non-technical language
- Explain what went wrong
- Suggest what user should do
- Avoid jargon and error codes (in main message)

### Technical Details
- Include in expandable section
- Show exception type
- Show stack trace
- Include context (paths, URLs, etc.)
- Enable Copy to Clipboard for bug reports

### Actionable Suggestions
- Always provide next steps
- Link to relevant settings or docs
- Offer retry option when appropriate
- Indicate if user action is required

### Error Levels
1. **Info**: Non-critical, informational
2. **Warning**: Issue but operation succeeded
3. **Error**: Operation failed, user action needed
4. **Fatal**: Application cannot continue

### Error Logging
All errors should be logged with:
- Timestamp
- Error level
- Component/service name
- Error message
- Exception details
- Context (user action, input values)
- Stack trace

### Error Recovery
- Auto-retry for transient errors (network timeouts)
- Manual retry button for user-initiated retry
- Fallback to defaults when possible
- Preserve user data (no data loss)
- Clear error state after recovery
