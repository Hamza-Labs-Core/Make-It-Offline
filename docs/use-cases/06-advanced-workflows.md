# Advanced Workflows - UI Use Cases

This document describes complex multi-step user workflows and advanced features in the Make-It-Offline application.

## UC-ADV-001: Complete Video Download Workflow

**Description:** End-to-end workflow from adding a video URL to watching the downloaded video.

**Preconditions:**
- Application is running
- User has valid video URL
- Settings are configured correctly (yt-dlp and FFmpeg paths, download folder)

**User Actions:**
1. User clicks "+ Add Download" button in sidebar
2. User enters video URL in dialog
3. User clicks "Download" button
4. User waits for download to complete
5. User navigates to Library view
6. User finds the video in library
7. User clicks "Play" button to watch video

**Expected System Flow:**

**Phase 1: Add Download (0-2 seconds)**
1. Add Download dialog opens
2. User enters URL
3. Dialog closes
4. DownloadItem created with status: Queued

**Phase 2: Fetch Info (2-10 seconds)**
5. Background task starts
6. yt-dlp fetches video metadata
7. DownloadItem updates:
   - Title: actual video title
   - ThumbnailUrl: video thumbnail
   - Duration: video length
   - TotalBytes: file size estimate
8. Status remains Queued

**Phase 3: Download (10 seconds - 30 minutes, depending on size)**
9. Download begins automatically
10. Status changes to Downloading
11. Progress updates in real-time:
    - Progress percentage increases (0% → 100%)
    - DownloadedBytes increases
    - DownloadSpeed shows current speed
12. User sees progress bar filling
13. Download completes

**Phase 4: Post-Processing (0-60 seconds)**
14. If format conversion needed, FFmpeg runs
15. Video file is finalized
16. File is saved to download folder
17. Database entry is created (Video record)
18. Status changes to Complete
19. CompletedDate is set

**Phase 5: View in Library (immediate)**
20. User clicks "Library" in sidebar
21. Library view loads
22. Video appears in library list with:
    - Thumbnail
    - Title
    - Metadata (size, status, date)
23. User can see completed download

**Phase 6: Play Video (immediate)**
24. User clicks "Play" button
25. System default video player launches
26. Video file opens and plays
27. User watches video

**Expected UI Changes:**
- Downloads view: Item progresses through states (Queued → Downloading → Complete)
- Library view: New video appears in list
- Statistics update (if visible)

**Success Criteria:**
- Video downloads without errors
- Progress is visible and accurate
- Video plays successfully
- Total time: 30 seconds to 30 minutes (network dependent)

**Alternative Flows:**

**ALT-001A: Download Fails**
- If error occurs (see UC-ERR-002, UC-ERR-003, etc.)
- User sees error message
- User retries download
- Retry succeeds and workflow continues

**ALT-001B: Pause and Resume**
- User pauses download (from Queue view)
- Status changes to Paused
- User resumes later
- Download continues from pause point

**ALT-001C: User Switches Views During Download**
- User navigates to Library while download is active
- Returns to Downloads view later
- Progress is preserved
- Download continues in background

---

## UC-ADV-002: Batch Download with Queue Management

**Description:** Download multiple videos with priority management and queue control.

**Preconditions:**
- User has navigated to Queue view
- User has list of video URLs to download
- MaxConcurrentDownloads is set to 3

**User Actions:**
1. User clicks "+ Add Multiple" button
2. User pastes 10 video URLs (one per line)
3. User clicks "Add All to Queue"
4. User sets priority on some items (right-click context menu)
5. User reorders items (move up/down)
6. User clicks "Start" to begin queue processing
7. User monitors progress
8. User pauses, resumes, or cancels individual items as needed
9. Downloads complete
10. User clicks "Clear Completed" to clean up queue

**Expected System Flow:**

**Phase 1: Batch Add (1-3 seconds)**
1. Add Multiple dialog opens
2. User enters 10 URLs
3. URLs are parsed and validated
4. 10 DownloadQueueItems created in database
5. 10 DownloadItems added to QueueItems collection
6. Dialog closes
7. Items appear in queue list

**Phase 2: Prioritization (5-30 seconds)**
8. User right-clicks first 2 items
9. Selects "Set Priority → High"
10. Priority badges turn red and show "High"
11. Items are reordered to top of queue (if queue sorts by priority)
12. User moves one item to top using "Move to Top"

**Phase 3: Queue Processing (5-60 minutes)**
13. User clicks "Start" button
14. Queue manager starts processing
15. First 3 high-priority items begin downloading (MaxConcurrentDownloads = 3)
16. Remaining 7 items stay Queued
17. Progress updates for all 3 active downloads
18. As each download completes:
    - Item moves to Complete status
    - Next Queued item starts automatically
    - Active download count stays at 3 or less
19. Process continues until all 10 items are complete

**Phase 4: Manual Intervention (as needed)**
20. During processing:
    - User pauses Item #4 (currently downloading)
    - Item #7 starts in its place
    - User resumes Item #4 later
21. User cancels Item #8 (taking too long)
    - Item stops downloading
    - Status: Cancelled
    - Can be retried later

**Phase 5: Cleanup (5-10 seconds)**
22. All downloads complete (9 Complete, 1 Cancelled)
23. Statistics show:
    - Total: 10
    - Completed: 9
    - Cancelled: 1
24. User clicks "Clear Completed"
25. 9 completed items removed from queue
26. 1 cancelled item remains
27. Queue is clean and ready for next batch

**Expected UI Changes:**
- Queue list updates continuously with status changes
- Statistics bar updates every second
- Progress bars show real-time progress
- Status icons change colors (gray → blue → green)
- "Start/Stop" buttons enable/disable appropriately

**Success Criteria:**
- All 10 URLs are added successfully
- Priority order is respected
- Max concurrent limit is maintained
- User can control queue during processing
- Cleanup removes completed items only

**Alternative Flows:**

**ALT-002A: Some URLs Fail**
- 2 out of 10 videos are unavailable
- Those 2 items fail quickly
- Other 8 continue downloading
- Failed items can be removed or retried
- Statistics show: 8 Complete, 2 Failed

**ALT-002B: Change Max Concurrent During Processing**
- User increases MaxConcurrentDownloads from 3 to 5
- Queue manager adjusts
- 2 additional items start downloading immediately
- Total active downloads: 5

**ALT-002C: Stop Queue Mid-Process**
- User clicks "Stop" after 4 items complete
- Currently downloading items finish
- Remaining 6 items stay Queued
- User can restart queue later

---

## UC-ADV-003: Subscribe to Channel with Auto-Download

**Description:** Subscribe to a YouTube channel and automatically download all new videos.

**Preconditions:**
- User has YouTube channel URL
- Subscription service is initialized
- Background polling service is running

**User Actions:**
1. User navigates to Subscriptions view
2. User clicks "Add Subscription" button
3. User enters channel URL
4. User checks "Auto-download new videos"
5. User clicks "Add Subscription"
6. System fetches channel info and existing videos
7. Subscription is created
8. Background service periodically checks for new videos
9. New videos are automatically queued for download

**Expected System Flow:**

**Phase 1: Subscribe (2-10 seconds)**
1. Add Subscription dialog opens
2. User enters: https://www.youtube.com/channel/UCxxx
3. User checks auto-download checkbox
4. AddSubscriptionCommand executes
5. SubscriptionService.SubscribeToChannelAsync() is called
6. yt-dlp fetches channel info:
   - Channel name
   - Channel description
   - Thumbnail
   - Video count
7. Channel record created in database:
   - Name, URL, Subscribed: true, AutoDownload: true
8. Initial video list fetched (last 20 videos)
9. Video records created (status: not downloaded yet)
10. Channel added to Channels collection
11. Dialog closes

**Phase 2: Initial Discovery (immediate)**
12. User sees new channel in Channels tab
13. Channel shows: "Videos: 20"
14. AutoDownload badge shows "Auto-Download: ON"
15. If user checks Library, 20 new videos appear (status: not downloaded)

**Phase 3: Background Polling (every 30 minutes)**
16. BackgroundPollingService timer ticks
17. For each subscribed channel with AutoDownload=true:
    - Fetch latest videos from channel
    - Compare with existing videos in database
    - Identify new videos (not in database)
18. For each new video:
    - Create Video record
    - If channel has AutoDownload=true:
      - Create DownloadQueueItem
      - Add to download queue
19. Queue manager picks up new items
20. Downloads start automatically

**Phase 4: Continuous Auto-Download (ongoing)**
21. Channel owner uploads new video
22. Within 30 minutes, polling service detects it
23. New video is added to queue
24. Download starts automatically (if queue is running)
25. Video downloads in background
26. Completed video appears in Library
27. User can watch any time

**Expected UI Changes:**
- Channels list shows new subscription
- AutoDownload toggle is ON (green)
- Statistics update: Subscribed channels +1
- Library grows over time with new videos
- Queue shows auto-added items (if user is watching Queue view)

**Success Criteria:**
- Subscription is created successfully
- AutoDownload setting is saved
- Background polling detects new videos
- New videos are queued automatically
- Downloads happen without user intervention
- No duplicate downloads

**Alternative Flows:**

**ALT-003A: Disable Auto-Download Later**
- User returns to Subscriptions view
- User clicks "Disable Auto-Download" for this channel
- AutoDownload property changes to false
- Future new videos are not automatically downloaded
- User can still manually download from Library

**ALT-003B: Unsubscribe**
- User clicks "Unsubscribe" button
- Confirmation dialog (if implemented): "Unsubscribe from [channel]?"
- Channel record updated: Subscribed = false
- OR channel is deleted from database
- Background polling skips this channel
- Existing videos remain in Library

**ALT-003C: Check Now (Manual)**
- User clicks "Check All Now" button
- Immediate check for new videos (doesn't wait for polling interval)
- New videos detected and queued
- User sees immediate feedback

**ALT-003D: Polling Interval Customization**
- User opens Settings
- Changes SubscriptionPollingIntervalMinutes from 30 to 60
- Background service picks up new interval
- Next check happens after 60 minutes

---

## UC-ADV-004: Search and Filter Large Video Library

**Description:** User has 10,000+ videos in library and needs to find specific videos quickly.

**Preconditions:**
- Library contains 10,000+ videos
- Database FTS5 search is configured
- User is on Library view

**User Actions:**
1. User navigates to Library view
2. User types search query in search box
3. System filters results in real-time
4. User applies additional filters (status, sort order)
5. User scrolls through results (load more as needed)
6. User finds desired video
7. User opens video or folder

**Expected System Flow:**

**Phase 1: Initial Load (0.5-1 second)**
1. User navigates to Library
2. LibraryViewModel.InitializeAsync() runs
3. First page loaded (50 videos)
4. Total count queried (10,000 videos)
5. Videos displayed with virtual scrolling
6. Footer shows: "Showing 50 of 10,000 videos"

**Phase 2: Search (300ms debounce + 100-500ms query)**
7. User types "tutorial" in search box
8. SearchQuery property updates with each keystroke
9. OnSearchQueryChanged triggers SearchAsync()
10. Debounce delay: 300ms (waits for user to finish typing)
11. After debounce, search executes:
    - VideoRepository.SearchPagedAsync() called
    - FTS5 full-text search on Video table
    - Searches: Title, Description, Uploader, Tags
    - Returns first 50 matching results
12. Videos collection is cleared
13. New results added to Videos collection
14. UI updates with filtered results
15. Footer shows: "Showing 50 of 234 videos" (234 matches)

**Phase 3: Apply Filters (100-300ms)**
16. User selects Status filter: "Complete"
17. ApplyFilterCommand executes
18. LoadInitialDataAsync() runs with StatusFilter
19. Search is re-executed with both:
    - SearchQuery: "tutorial"
    - StatusFilter: Complete
20. Results: 180 complete videos matching "tutorial"
21. Footer: "Showing 50 of 180 videos"

**Phase 4: Change Sort Order (100-300ms)**
22. User clicks Sort dropdown
23. Selects "Date Downloaded" (descending)
24. ChangeSortCommand executes
25. Query re-runs with new sort order
26. Videos reorder (newest downloads first)
27. Most recent "tutorial" videos appear at top

**Phase 5: Load More Results (200-500ms)**
28. User scrolls to bottom of list
29. User clicks "Load More" button
30. LoadMoreCommand executes
31. VideoRepository.SearchPagedAsync() called with:
    - Skip: 50 (current LoadedCount)
    - Take: 50 (next page)
32. Next 50 videos fetched from database
33. Added to Videos collection
34. Footer: "Showing 100 of 180 videos"

**Phase 6: Select and Open Video (immediate)**
35. User finds desired video
36. User clicks "Play" button
37. OpenVideoFileCommand executes
38. Video file path validated (file exists)
39. System video player launches
40. Video plays

**Expected UI Changes:**
- Search box updates in real-time (no lag)
- Results update after 300ms typing delay
- Loading indicator during search
- Smooth scrolling (virtual scrolling prevents lag)
- Status and sort changes are instant
- "Load More" button appears only when HasMore is true

**Success Criteria:**
- Search is fast (< 500ms for 10k+ videos)
- No UI freezing during search
- Virtualization keeps memory usage low
- All filters and sorts work correctly
- Results are accurate

**Alternative Flows:**

**ALT-004A: No Results Found**
- User searches for "nonexistent video"
- Search returns 0 results
- Videos collection is empty
- Empty state message: "No videos match your search"
- User can clear search to see all videos again

**ALT-004B: Clear Search**
- User clears search box (deletes all text)
- OnSearchQueryChanged triggers
- LoadInitialDataAsync() runs (no search query)
- All videos loaded (first 50 of 10,000)
- Footer: "Showing 50 of 10,000 videos"

**ALT-004C: Complex Search Query**
- User enters: "python tutorial 2024"
- FTS5 searches for all three terms
- Results include videos with any/all terms
- Ranking prioritizes videos with all terms
- Most relevant videos appear first

**ALT-004D: Toggle Sort Direction**
- User clicks same sort option again
- SortDescending toggles (true ↔ false)
- Results re-sort in opposite direction
- Oldest downloads now appear first

---

## UC-ADV-005: Import Tartube Data (Complete Workflow)

**Description:** User migrates from Tartube to Make-It-Offline, importing all channels, playlists, and videos.

**Preconditions:**
- User has Tartube installed with existing data
- Tartube database file exists (~/.tartube/tartube.db)
- User wants to migrate to Make-It-Offline
- Downloaded video files are accessible

**User Actions:**
1. User opens Make-It-Offline
2. User clicks File → "Import from Tartube..."
3. Import wizard opens (see UC-DLG-008 through UC-DLG-011)
4. User completes import process
5. User verifies imported data in Library and Subscriptions

**Expected System Flow:**

**Phase 1: Wizard Launch (1 second)**
1. Menu item clicked
2. ImportWizardView created
3. ImportWizardViewModel initialized
4. Wizard window opens at Step 1

**Phase 2: File Selection (5-30 seconds)**
5. User clicks "Auto-Detect"
6. System searches common paths
7. Finds: ~/.tartube/tartube.db
8. Path populated in textbox
9. User sets Tartube downloads path: ~/tartube-data/downloads
10. User clicks "Next"

**Phase 3: Preview (2-10 seconds)**
11. LoadPreviewStatisticsAsync() executes
12. TartubeImportCoordinator analyzes database
13. Reads Tartube database (SQLite or JSON)
14. Counts:
    - 45 channels (20 subscribed)
    - 15 playlists (8 subscribed)
    - 1,234 videos (567 downloaded)
15. Preview displayed in Step 2
16. User reviews options:
    - ☑ Skip duplicates
    - ☑ Mark channels as subscribed
    - ☐ Preserve auto-download settings (unchecked - use Make-It-Offline defaults)
    - ☑ Import playlists
    - ☑ Import videos
17. User clicks "Start Import"

**Phase 4: Import Progress (2-30 minutes, depending on size)**
18. StartImportCommand executes
19. CurrentStep → 3 (Progress view)
20. Import process begins:

**Phase 4a: Loading (0-10%)**
21. Read Tartube database completely
22. Parse all channel, playlist, video records
23. Build in-memory data structures

**Phase 4b: Validating (10-20%)**
24. Validate data integrity
25. Check for required fields
26. Identify duplicates
27. Collect warnings for invalid records

**Phase 4c: Importing Channels (20-40%)**
28. For each Tartube channel:
    - Create Make-It-Offline Channel record
    - Map Tartube fields to Make-It-Offline fields
    - Set Subscribed property
    - Set AutoDownload (based on options)
    - Insert into database
29. Progress updates: "Importing channels... (23/45)"

**Phase 4d: Importing Playlists (40-60%)**
30. For each Tartube playlist:
    - Create Playlist record
    - Map fields
    - Insert into database
31. Progress: "Importing playlists... (10/15)"

**Phase 4e: Importing Videos (60-90%)**
32. For each Tartube video:
    - Create Video record
    - Map metadata (title, URL, description, duration, etc.)
    - Check if video file exists in downloads path
    - If exists:
      - Set FilePath, FileSizeBytes
      - Set Status: Complete
      - Set DownloadedAt
    - If not exists:
      - Set Status: Not Downloaded
    - Insert into database
    - Skip if duplicate (based on URL or VideoId)
33. Progress: "Importing videos... (500/1234)"
34. Slowest phase (many database inserts)

**Phase 4f: Creating Relationships (90-100%)**
35. Link videos to channels (Channel.Videos collection)
36. Link videos to playlists (PlaylistVideo join table)
37. Finalize database relationships
38. Progress: "Creating relationships..."

**Phase 4g: Complete (100%)**
39. Import finishes
40. Statistics calculated:
    - 45 channels imported (0 skipped)
    - 15 playlists imported (0 skipped)
    - 1,234 videos imported (0 duplicates)
    - 567 videos matched to existing files
41. Warnings collected:
    - "15 videos not found in downloads folder"
    - "2 playlists had missing data (names set to 'Unnamed Playlist')"
42. CurrentStep → 4 (Results view)

**Phase 5: Review Results (user time)**
43. User sees success summary
44. Reviews statistics
45. Notes warnings (some videos not found)
46. Clicks "View Library"
47. Library view opens
48. User sees all 1,234 imported videos
49. User navigates to Subscriptions
50. Sees 20 subscribed channels
51. Import complete, user can start using Make-It-Offline

**Expected UI Changes:**
- Wizard progresses through 4 steps
- Step 3 shows animated progress bar
- Progress messages update every 1-2 seconds
- Step 4 shows detailed results with color-coded sections
- Success indicated by green checkmark and "Import Complete!" header

**Success Criteria:**
- All Tartube data imported without loss
- Videos with files are marked Complete
- Videos without files can be re-downloaded
- Subscriptions are preserved
- Relationships are correct (videos → channels → playlists)
- Import completes in reasonable time (< 30 min for 10k videos)
- User can immediately use imported data

**Alternative Flows:**

**ALT-005A: Partial Import (Some Files Missing)**
- Not all video files are found in downloads folder
- Those videos imported as "Not Downloaded"
- User can download them later
- Warning listed in results

**ALT-005B: Import with Duplicates**
- User previously imported some videos
- Duplicate detection skips already-imported videos
- Statistics show: "1,234 imported, 100 duplicates skipped"

**ALT-005C: Import Fails Midway**
- Database error at 60% (during video import)
- Import stops
- Partial data remains in database:
  - 45 channels (complete)
  - 15 playlists (complete)
  - ~750 videos (partial)
- User sees error in Step 4
- User can "Try Again" to restart import
- Or investigate error and fix (e.g., disk space)

---

## UC-ADV-006: Download Profile Management (Future Feature)

**Description:** User creates custom download profiles for different video types (e.g., "High Quality", "Audio Only", "Mobile").

**Note:** This feature is planned but not yet fully implemented. Documented here for future development.

**Preconditions:**
- Download Profiles feature is implemented
- User wants to download videos with specific settings
- User has different use cases (desktop viewing vs. mobile transfer)

**User Actions:**
1. User opens Settings
2. User navigates to "Download Profiles" section
3. User clicks "Add Profile"
4. User creates profile: "High Quality Desktop"
   - Format: MP4
   - Video Quality: 1080p
   - Audio Quality: 192kbps
   - Subtitles: Yes
   - Thumbnail: Yes
5. User creates profile: "Audio Only"
   - Format: MP3
   - Video: None (audio extraction)
   - Audio Quality: 256kbps
6. User saves profiles
7. When adding download, user selects profile from dropdown
8. Download uses profile settings

**Expected System Flow:**
(To be implemented)

**Success Criteria:**
- Multiple profiles can be created
- Profiles are saved persistently
- User can select profile per download
- Settings are applied correctly

---

## Workflow Performance Requirements

### Response Times
- View navigation: < 100ms
- Search results: < 500ms for 10k+ videos
- Download start: < 2 seconds
- Settings save: < 200ms
- Queue operations: < 100ms per item

### Concurrent Operations
- Multiple downloads in parallel (user-configurable, max 10)
- Background polling doesn't block UI
- Search doesn't block downloads
- Multiple views update independently

### Memory Usage
- Idle: < 200MB
- With 1,000 videos in memory: < 300MB
- During active downloads: < 500MB
- Virtual scrolling for large lists (don't load all items)

### Database Performance
- Video insert: < 10ms
- Video search: < 500ms for 10k+ videos
- Subscription check: < 5 seconds per channel
- Batch operations: Use transactions for atomicity

### UI Responsiveness
- No UI freezing during long operations
- Async/await for all I/O operations
- Progress indicators for operations > 1 second
- Cancel capability for long operations
