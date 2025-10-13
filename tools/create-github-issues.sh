#!/bin/bash
# Script to create GitHub issues for Phase 1 completion
# Generated from docs/architecture/GITHUB-ISSUES-SUMMARY.md

set -e

echo "Creating GitHub issues for Phase 1 completion..."
echo ""

# Issue #1: Implement Comprehensive Logging System
echo "Creating Issue #1: Implement Comprehensive Logging System..."
gh issue create \
  --title "Implement Comprehensive Logging System" \
  --label "feature,p0-critical,sprint-1,infrastructure" \
  --body "**Feature**: Structured Logging Infrastructure
**Priority**: P0 (Critical)
**Complexity**: Simple
**Estimated Duration**: 2 days
**Sprint**: Sprint 1
**Dependencies**: None

## Description
Replace Console.WriteLine with Serilog for structured logging throughout the application. Enable debugging, diagnostics, and user support with proper log levels, file rotation, and log viewing.

## Architecture Overview
- **Components**:
  - LoggingService (Serilog wrapper)
  - File sink (rolling, 10MB, 30 days retention)
  - Console sink (debug mode)
  - Log enrichers (timestamp, thread, machine)

- **Services**: ILoggingService implementation
- **UI Components**: Settings page (log level), Help menu (View Logs)

## Database Changes
None (file-based logging)

## Implementation Tasks
- [ ] Install Serilog NuGet packages (Serilog, Serilog.Sinks.File, Serilog.Sinks.Console)
- [ ] Create ILoggingService interface
- [ ] Implement SerilogLoggingService with configuration
- [ ] Configure log file path in AppData
- [ ] Add log level configuration to Settings
- [ ] Replace Console.WriteLine calls throughout codebase
- [ ] Add \"View Logs\" menu item in Help menu
- [ ] Test log rotation (10MB limit)
- [ ] Test log retention (30 days)

## Testing Requirements
- [ ] Unit test: LogInformation writes to file
- [ ] Unit test: LogError includes stack trace
- [ ] Unit test: LogPerformance formats duration correctly
- [ ] Integration test: Log file rotation works
- [ ] Manual test: View Logs opens correct folder

## Acceptance Criteria
- [ ] All Console.WriteLine replaced with ILoggingService
- [ ] Log files created in AppData/Make-It-Offline/logs/
- [ ] Log rotation at 10MB
- [ ] 30 days retention policy
- [ ] Log level configurable in Settings
- [ ] View Logs button works
- [ ] All tests pass
- [ ] <1ms log write latency
- [ ] <50ms startup overhead

## Performance Targets
- Log write latency: <1ms (async writes)
- Startup overhead: <50ms
- Max disk space: 300MB (30 days × 10MB)

## Resources
- Development Plan: docs/architecture/PHASE-1-DEVELOPMENT-PLAN.md
- Implementation Guide: docs/architecture/implementation/01-LOGGING-IMPLEMENTATION.md
- Section: 3.1 Comprehensive Logging System"

echo "✓ Issue #1 created"
echo ""

# Issue #2: Implement Error Handling & User Feedback System
echo "Creating Issue #2: Implement Error Handling & User Feedback System..."
gh issue create \
  --title "Implement Error Handling & User Feedback System" \
  --label "feature,p0-critical,sprint-1,infrastructure,ui" \
  --body "**Feature**: Error Handling & User Feedback System
**Priority**: P0 (Critical)
**Complexity**: Medium
**Estimated Duration**: 3 days
**Sprint**: Sprint 1
**Dependencies**: Issue #1 (Logging System)

## Description
Implement comprehensive error handling with user-friendly error dialogs, automatic recovery where possible, and detailed error reporting. Replace silent failures with actionable error messages.

## Architecture Overview
- **Components**:
  - ErrorHandlingService (categorize, recover, report)
  - ErrorDialog view (user-facing UI)
  - ErrorReportGenerator (diagnostic info)
  - RecoveryService (automatic retry)
  - Error categories: Network, File, Permission, Configuration, Unknown

- **Services**: IErrorHandlingService
- **UI Components**: ErrorDialog window with expandable technical details

## Database Changes
- [ ] Create ErrorLog table (Id, Timestamp, ErrorType, ErrorMessage, StackTrace, Context, Resolved)
- [ ] Create indexes on Timestamp and Resolved columns
- [ ] Create migration

## Implementation Tasks
- [ ] Create ErrorLog entity and migration
- [ ] Create IErrorHandlingService interface
- [ ] Implement error categorization logic
- [ ] Implement automatic recovery for common errors
- [ ] Create ErrorDialog XAML view
- [ ] Create ErrorDialogViewModel
- [ ] Implement error report generation
- [ ] Add error logging to database
- [ ] Integrate with logging system
- [ ] Update all try-catch blocks to use ErrorHandlingService
- [ ] Test with various error scenarios (network, file, permission, config)

## Testing Requirements
- [ ] Unit test: Network error suggests retry
- [ ] Unit test: File not found returns false on recovery
- [ ] Unit test: Error categorization works correctly
- [ ] Unit test: Error report contains all diagnostic info
- [ ] Integration test: ErrorDialog shows and logs error
- [ ] Manual test: All error types display correctly

## Acceptance Criteria
- [ ] All exceptions handled with user-facing messages
- [ ] ErrorDialog shows actionable suggestions
- [ ] Automatic recovery for transient errors (network timeouts)
- [ ] Error details logged to database and file
- [ ] Copy Error Report button works
- [ ] Technical details expandable
- [ ] All tests pass
- [ ] <10ms error handling overhead

## Performance Targets
- Error handling overhead: <10ms
- Dialog show time: <100ms
- Error report generation: <500ms

## Resources
- Development Plan: docs/architecture/PHASE-1-DEVELOPMENT-PLAN.md
- Implementation Guide: docs/architecture/implementation/02-ERROR-HANDLING-IMPLEMENTATION.md
- Section: 3.2 Error Handling & User Feedback System"

echo "✓ Issue #2 created"
echo ""

# Issue #3: Implement Persistent Download Queue
echo "Creating Issue #3: Implement Persistent Download Queue..."
gh issue create \
  --title "Implement Persistent Download Queue" \
  --label "feature,p0-critical,sprint-2,download" \
  --body "**Feature**: Persistent Download Queue
**Priority**: P0 (Critical)
**Complexity**: Medium
**Estimated Duration**: 3 days
**Sprint**: Sprint 2
**Dependencies**: Issue #1 (Logging System)

## Description
Ensure the download queue survives application restarts. Save queue state to database, restore on startup, and allow users to resume interrupted downloads.

## Architecture Overview
- **Components**:
  - DownloadQueuePersistence (save/restore state)
  - Enhanced DownloadService (queue management)
  - QueueRestoration service (startup)
  - Queue state: items, order, status, progress

- **Services**: IDownloadQueueService
- **UI Components**: QueuePanel view with context menu

## Database Changes
- [ ] Create DownloadQueue table (Id, VideoId, Position, Status, Progress, Priority, AddedAt, StartedAt, CompletedAt, ErrorMessage, RetryCount)
- [ ] Add QueuePosition column to Videos table
- [ ] Create indexes on Position, Status, Priority
- [ ] Create composite index on Priority DESC, Position ASC
- [ ] Create migration

## Implementation Tasks
- [ ] Create DownloadQueue entity and migration
- [ ] Create IDownloadQueueService interface
- [ ] Implement AddToQueueAsync with position management
- [ ] Implement RemoveFromQueueAsync
- [ ] Implement GetQueueAsync with ordering
- [ ] Implement ReorderQueueAsync (drag-drop)
- [ ] Implement PauseAsync/ResumeAsync (individual)
- [ ] Implement PauseAllAsync/ResumeAllAsync
- [ ] Implement ClearCompletedAsync
- [ ] Implement RestoreQueueAsync (called on startup)
- [ ] Update DownloadService to persist progress every 5s
- [ ] Test queue persistence across app restarts
- [ ] Test queue reordering
- [ ] Performance test with 1000+ queue items

## Testing Requirements
- [ ] Unit test: AddToQueueAsync persists to database
- [ ] Unit test: RestoreQueueAsync resumes incomplete downloads
- [ ] Unit test: ReorderQueueAsync updates positions correctly
- [ ] Integration test: Queue survives app restart
- [ ] Performance test: <5ms queue save latency
- [ ] Performance test: <500ms restore time for 1000 items

## Acceptance Criteria
- [ ] Queue persists across app restarts
- [ ] Interrupted downloads resume automatically (if status was Queued)
- [ ] Downloading items reset to Queued on crash
- [ ] Queue reordering works (drag-drop)
- [ ] Pause/Resume works for individual items
- [ ] Pause All/Resume All works
- [ ] Clear Completed removes finished items
- [ ] All tests pass
- [ ] <5ms per item save latency
- [ ] <500ms restore for 1000 items

## Performance Targets
- Queue save latency: <5ms per item
- Queue restore time: <500ms for 1000 items
- UI update frequency: Every 1 second

## Resources
- Development Plan: docs/architecture/PHASE-1-DEVELOPMENT-PLAN.md
- Implementation Guide: docs/architecture/implementation/03-DOWNLOAD-QUEUE-IMPLEMENTATION.md
- Section: 3.3 Persistent Download Queue"

echo "✓ Issue #3 created"
echo ""

# Issue #4: Implement Queue Management UI
echo "Creating Issue #4: Implement Queue Management UI..."
gh issue create \
  --title "Implement Queue Management UI" \
  --label "feature,p0-critical,sprint-2,ui" \
  --body "**Feature**: Queue Management UI
**Priority**: P0 (Critical)
**Complexity**: Medium
**Estimated Duration**: 3 days
**Sprint**: Sprint 2
**Dependencies**: Issue #3 (Persistent Download Queue)

## Description
Create a user-friendly UI for managing the download queue with drag-drop reordering, context menus, and bulk operations.

## Architecture Overview
- **UI Components**:
  - QueuePanel view (main queue display)
  - Queue item context menu
  - Bulk operation buttons
  - Queue status bar (progress summary)
  - Drag-drop reordering support

## Implementation Tasks
- [ ] Create QueuePanelView.axaml
- [ ] Create QueuePanelViewModel
- [ ] Implement queue item template with progress bar
- [ ] Add drag-drop reordering support
- [ ] Create context menu (Pause, Resume, Remove, Move Up/Down)
- [ ] Add bulk operation buttons (Pause All, Resume All, Clear Completed)
- [ ] Add queue statistics panel (3/10 complete, 2 downloading)
- [ ] Add status icons for each queue state
- [ ] Test UI responsiveness with 1000+ items
- [ ] Test drag-drop reordering
- [ ] Test context menu actions

## Testing Requirements
- [ ] UI test: Queue items display correctly
- [ ] UI test: Drag-drop reordering works
- [ ] UI test: Context menu actions execute
- [ ] UI test: Bulk operations work
- [ ] Performance test: UI responsive with 1000+ items

## Acceptance Criteria
- [ ] Queue panel shows all queued items
- [ ] Drag-drop reordering works smoothly
- [ ] Context menu actions work (Pause, Resume, Remove, Move Up/Down)
- [ ] Bulk operations work (Pause All, Resume All, Clear Completed)
- [ ] Status indicators show current state
- [ ] Queue statistics accurate (X/Y complete, Z downloading)
- [ ] UI responsive with large queues
- [ ] All UI tests pass

## Resources
- Development Plan: docs/architecture/PHASE-1-DEVELOPMENT-PLAN.md
- Implementation Guide: docs/architecture/implementation/03-DOWNLOAD-QUEUE-IMPLEMENTATION.md
- Section: 3.3 Persistent Download Queue (UI Components)"

echo "✓ Issue #4 created"
echo ""

# Issue #5: Implement Full-Text Search with SQLite FTS5
echo "Creating Issue #5: Implement Full-Text Search with SQLite FTS5..."
gh issue create \
  --title "Implement Full-Text Search with SQLite FTS5" \
  --label "feature,p0-critical,sprint-3,search,database" \
  --body "**Feature**: Full-Text Search with SQLite FTS5
**Priority**: P0 (Critical)
**Complexity**: Complex
**Estimated Duration**: 6 days
**Sprint**: Sprint 3
**Dependencies**: Issue #1 (Logging System)

## Description
Implement SQLite FTS5 for blazing-fast search across all video metadata fields. Support complex queries, search highlighting, and <100ms response time for 100k+ videos.

## Architecture Overview
- **Components**:
  - SearchService (high-level search API)
  - VideoSearchIndex (FTS5 virtual table)
  - SearchQueryParser (convert user input to FTS5)
  - SearchResultHighlighter (highlight matches)
  - Search history tracker

- **Services**: ISearchService
- **UI Components**: Search bar with suggestions, advanced filters, saved searches

## Database Changes
- [ ] Create VideoSearchIndex virtual table (FTS5: title, description, uploader, channel_name, tags)
- [ ] Create FTS5 sync triggers (insert, update, delete)
- [ ] Create SavedSearches table
- [ ] Create SearchHistory table
- [ ] Create indexes on SearchHistory
- [ ] Create migration
- [ ] Rebuild FTS5 index for existing videos

## Implementation Tasks
- [ ] Create FTS5 virtual table migration
- [ ] Create sync triggers for Videos table
- [ ] Create SavedSearches and SearchHistory entities
- [ ] Create ISearchService interface
- [ ] Implement SearchAsync with FTS5 query
- [ ] Implement query parsing for FTS5 syntax
- [ ] Implement BM25 relevance ranking
- [ ] Implement result highlighting with snippet()
- [ ] Implement GetSearchSuggestionsAsync
- [ ] Implement SaveSearchAsync
- [ ] Implement GetSavedSearchesAsync
- [ ] Implement GetSearchHistoryAsync
- [ ] Add advanced filters (date, size, duration, tags)
- [ ] Test search accuracy
- [ ] Test search performance with 100k videos
- [ ] Optimize FTS5 queries for <100ms

## Testing Requirements
- [ ] Unit test: Simple query returns relevant results
- [ ] Unit test: Filters apply correctly
- [ ] Unit test: FTS5 index stays in sync with Videos
- [ ] Performance test: <100ms for 100k videos
- [ ] Integration test: Search suggestions work
- [ ] Integration test: Saved searches persist

## Acceptance Criteria
- [ ] Full-text search across title, description, uploader, channel, tags
- [ ] Search supports operators (AND, OR, NOT, \"exact phrase\")
- [ ] Results ranked by relevance (BM25)
- [ ] Result snippets highlight matching terms
- [ ] Advanced filters work (date, size, duration, tags)
- [ ] Search suggestions appear <50ms
- [ ] Saved searches persist
- [ ] Search history tracked
- [ ] All tests pass
- [ ] <100ms search for 100k videos
- [ ] FTS5 index stays in sync

## Performance Targets
- Search latency: <100ms for 100,000 videos
- Suggestion latency: <50ms
- Index build time: <5 seconds for 100,000 videos
- Memory overhead: <50MB for FTS5 index

## Resources
- Development Plan: docs/architecture/PHASE-1-DEVELOPMENT-PLAN.md
- Implementation Guide: docs/architecture/implementation/04-SEARCH-IMPLEMENTATION.md
- Section: 3.4 Full-Text Search with SQLite FTS5"

echo "✓ Issue #5 created"
echo ""

echo "Creating remaining issues #6-#12..."
echo "(Use similar format for issues #6-#12 from GITHUB-ISSUES-SUMMARY.md)"
echo ""

echo "✅ Created 5 critical issues for Sprint 1-3"
echo ""
echo "To create remaining issues, run:"
echo "  - Issue #6: Search UI with Advanced Filters (Sprint 3)"
echo "  - Issue #7: Download Profiles System (Sprint 4)"
echo "  - Issue #8: Profile Management UI (Sprint 4)"
echo "  - Issue #9: Increase Test Coverage to 80%+ (Sprint 5)"
echo "  - Issue #10: Performance Testing & Optimization (Sprint 5)"
echo "  - Issue #11: Documentation & User Guide (Sprint 5)"
echo "  - Issue #12: Phase 1 Completion & Release Preparation (Sprint 5)"
echo ""
echo "All issue templates are in: docs/architecture/GITHUB-ISSUES-SUMMARY.md"
