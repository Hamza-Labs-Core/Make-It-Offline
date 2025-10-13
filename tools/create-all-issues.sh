#!/bin/bash
# Create all 12 GitHub issues for Phase 1
set -e

echo "Creating all GitHub issues for Phase 1..."
echo ""

# Issue #1: Logging
echo "Creating Issue #1: Logging System..."
ISSUE1_URL=$(gh issue create \
  --title "Implement Comprehensive Logging System" \
  --label "feature,p0-critical,infrastructure,ai-coded" \
  --body "**Priority**: P0 (Critical) | **Complexity**: Simple | **Duration**: 2 days (AI-assisted) | **Dependencies**: None

## Description
Replace Console.WriteLine with Serilog for structured logging. Enable debugging, diagnostics, and user support.

## Implementation Guide
📖 Complete guide: \`docs/architecture/implementation/01-LOGGING-IMPLEMENTATION.md\`

## Key Tasks
- [ ] Install Serilog packages
- [ ] Create ILoggingService interface + implementation
- [ ] Replace all Console.WriteLine
- [ ] Add log rotation (10MB, 30 days)
- [ ] Add \"View Logs\" menu item
- [ ] Write unit tests

## Acceptance Criteria
✅ <1ms log write latency
✅ <50ms startup overhead
✅ All tests pass

**AI-Coded Project**: Use implementation guide with production-ready code.")
ISSUE1=$(echo "$ISSUE1_URL" | grep -o '[0-9]*$')
echo "✓ Issue #$ISSUE1 created"

# Issue #2: Error Handling
echo "Creating Issue #2: Error Handling..."
ISSUE2_URL=$(gh issue create \
  --title "Implement Error Handling & User Feedback System" \
  --label "feature,p0-critical,infrastructure,ui,ai-coded" \
  --body "**Priority**: P0 (Critical) | **Complexity**: Medium | **Duration**: 3 days (AI-assisted) | **Dependencies**: #$ISSUE1

## Description
Implement comprehensive error handling with user-friendly error dialogs, automatic recovery, and detailed error reporting.

## Implementation Guide
📖 Complete guide: \`docs/architecture/implementation/02-ERROR-HANDLING-IMPLEMENTATION.md\`

## Key Tasks
- [ ] Create ErrorLog table + migration
- [ ] Implement Result<T> pattern
- [ ] Create error categorization logic
- [ ] Create ErrorDialog UI
- [ ] Implement automatic recovery for transient errors
- [ ] Update all try-catch blocks
- [ ] Write unit tests

## Acceptance Criteria
✅ User-friendly error dialogs with suggestions
✅ Automatic recovery for network timeouts
✅ <10ms error handling overhead
✅ All tests pass

**AI-Coded Project**: Use implementation guide with production-ready code.")
ISSUE2=$(echo "$ISSUE2_URL" | grep -o '[0-9]*$')
echo "✓ Issue #$ISSUE2 created"

# Issue #3: Persistent Queue
echo "Creating Issue #3: Persistent Download Queue..."
ISSUE3_URL=$(gh issue create \
  --title "Implement Persistent Download Queue" \
  --label "feature,p0-critical,download,database,ai-coded" \
  --body "**Priority**: P0 (Critical) | **Complexity**: Medium | **Duration**: 3 days (AI-assisted) | **Dependencies**: #$ISSUE1

## Description
Ensure download queue survives app restarts. Save queue state to database, restore on startup, resume interrupted downloads.

## Implementation Guide
📖 Complete guide: \`docs/architecture/implementation/03-DOWNLOAD-QUEUE-IMPLEMENTATION.md\`

## Key Tasks
- [ ] Create DownloadQueue table + migration
- [ ] Create IDownloadQueueService interface
- [ ] Implement queue persistence (save/restore)
- [ ] Implement drag-drop reordering
- [ ] Implement pause/resume (individual + bulk)
- [ ] Implement ClearCompleted
- [ ] Write unit + integration tests

## Acceptance Criteria
✅ Queue survives app restarts
✅ Drag-drop reordering works
✅ <5ms per item save latency
✅ <500ms restore for 1000 items
✅ All tests pass

**AI-Coded Project**: Use implementation guide with production-ready code.")
ISSUE3=$(echo "$ISSUE3_URL" | grep -o '[0-9]*$')
echo "✓ Issue #$ISSUE3 created"

# Issue #4: Queue UI
echo "Creating Issue #4: Queue Management UI..."
ISSUE4_URL=$(gh issue create \
  --title "Implement Queue Management UI" \
  --label "feature,p0-critical,ui,download,ai-coded" \
  --body "**Priority**: P0 (Critical) | **Complexity**: Medium | **Duration**: 3 days (AI-assisted) | **Dependencies**: #$ISSUE3

## Description
Create user-friendly UI for managing download queue with drag-drop reordering, context menus, and bulk operations.

## Implementation Guide
📖 See UI components in: \`docs/architecture/implementation/03-DOWNLOAD-QUEUE-IMPLEMENTATION.md\`

## Key Tasks
- [ ] Create QueuePanelView.axaml + ViewModel
- [ ] Implement queue item template with progress bar
- [ ] Add drag-drop reordering support
- [ ] Create context menu (Pause, Resume, Remove, Move)
- [ ] Add bulk operation buttons
- [ ] Add queue statistics panel
- [ ] Test UI responsiveness with 1000+ items

## Acceptance Criteria
✅ Drag-drop reordering smooth
✅ All context menu actions work
✅ Bulk operations work
✅ UI responsive with large queues
✅ All UI tests pass

**AI-Coded Project**: Use implementation guide with production-ready code.")
ISSUE4=$(echo "$ISSUE4_URL" | grep -o '[0-9]*$')
echo "✓ Issue #$ISSUE4 created"

# Issue #5: FTS5 Search
echo "Creating Issue #5: Full-Text Search..."
ISSUE5_URL=$(gh issue create \
  --title "Implement Full-Text Search with SQLite FTS5" \
  --label "feature,p0-critical,search,database,ai-coded" \
  --body "**Priority**: P0 (Critical) | **Complexity**: Complex | **Duration**: 6 days (AI-assisted) | **Dependencies**: #$ISSUE1

## Description
Implement SQLite FTS5 for blazing-fast search across all video metadata. Support complex queries, highlighting, and <100ms response for 100k+ videos.

## Implementation Guide
📖 Complete guide: \`docs/architecture/implementation/04-SEARCH-IMPLEMENTATION.md\`

## Key Tasks
- [ ] Create FTS5 virtual table + sync triggers
- [ ] Create SavedSearches + SearchHistory tables
- [ ] Implement SearchService with FTS5 queries
- [ ] Implement query parsing for advanced syntax
- [ ] Implement BM25 relevance ranking
- [ ] Implement result highlighting
- [ ] Add advanced filters (date, size, duration, tags)
- [ ] Write unit tests + performance benchmarks

## Acceptance Criteria
✅ Search supports operators (AND, OR, NOT, \"phrase\")
✅ Results ranked by relevance (BM25)
✅ Advanced filters work
✅ <100ms search for 100k videos
✅ <50ms search suggestions
✅ All tests pass

**AI-Coded Project**: Use implementation guide with production-ready code.")
ISSUE5=$(echo "$ISSUE5_URL" | grep -o '[0-9]*$')
echo "✓ Issue #$ISSUE5 created"

# Issue #6: Search UI
echo "Creating Issue #6: Search UI..."
ISSUE6_URL=$(gh issue create \
  --title "Implement Search UI with Advanced Filters" \
  --label "feature,p0-critical,ui,search,ai-coded" \
  --body "**Priority**: P0 (Critical) | **Complexity**: Medium | **Duration**: 3 days (AI-assisted) | **Dependencies**: #$ISSUE5

## Description
Create intuitive search UI with auto-complete suggestions, advanced filters, saved searches, and result highlighting.

## Implementation Guide
📖 See UI components in: \`docs/architecture/implementation/04-SEARCH-IMPLEMENTATION.md\`

## Key Tasks
- [ ] Create SearchBar with AutoCompleteBox
- [ ] Implement search suggestions dropdown
- [ ] Create AdvancedFiltersPanel (collapsible)
- [ ] Create SavedSearchesPanel
- [ ] Implement result highlighting
- [ ] Add search syntax help tooltip
- [ ] Test auto-complete responsiveness

## Acceptance Criteria
✅ Search bar shows suggestions as you type
✅ Advanced filters panel collapsible
✅ All filters work
✅ Saved searches functional
✅ Search results show highlighted snippets
✅ UI responsive and smooth
✅ All UI tests pass

**AI-Coded Project**: Use implementation guide with production-ready code.")
ISSUE6=$(echo "$ISSUE6_URL" | grep -o '[0-9]*$')
echo "✓ Issue #$ISSUE6 created"

# Issue #7: Download Profiles
echo "Creating Issue #7: Download Profiles System..."
ISSUE7_URL=$(gh issue create \
  --title "Implement Download Profiles System" \
  --label "feature,p1-high,download,database,ai-coded" \
  --body "**Priority**: P1 (High) | **Complexity**: Medium | **Duration**: 2 days (AI-assisted) | **Dependencies**: #$ISSUE1

## Description
Allow users to create download profiles (quality presets): \"1080p Best\", \"720p Mobile\", \"Audio Only\", \"4K Archive\", etc.

## Implementation Guide
📖 Complete guide: \`docs/architecture/implementation/05-PROFILES-IMPLEMENTATION.md\`

## Key Tasks
- [ ] Create DownloadProfiles table + link tables
- [ ] Create IDownloadProfileService interface
- [ ] Implement profile CRUD operations
- [ ] Seed 5 built-in profiles
- [ ] Implement ConvertToYtDlpOptions
- [ ] Update DownloadService to use profiles
- [ ] Write unit tests

## Acceptance Criteria
✅ 5 built-in profiles seeded on first run
✅ Users can create custom profiles
✅ Built-in profiles cannot be deleted
✅ Per-subscription profiles work
✅ Profile correctly converts to yt-dlp options
✅ All tests pass

**Built-in Profiles**: 1080p Best (default), 720p Mobile, Audio Only (MP3), 4K Archive (MKV), Best Available

**AI-Coded Project**: Use implementation guide with production-ready code.")
ISSUE7=$(echo "$ISSUE7_URL" | grep -o '[0-9]*$')
echo "✓ Issue #$ISSUE7 created"

# Issue #8: Profile UI
echo "Creating Issue #8: Profile Management UI..."
ISSUE8_URL=$(gh issue create \
  --title "Implement Profile Management UI" \
  --label "feature,p1-high,ui,download,ai-coded" \
  --body "**Priority**: P1 (High) | **Complexity**: Medium | **Duration**: 2 days (AI-assisted) | **Dependencies**: #$ISSUE7

## Description
Create UI for managing download profiles: profile selector in download dialogs, profile manager window for creating/editing custom profiles.

## Implementation Guide
📖 See UI components in: \`docs/architecture/implementation/05-PROFILES-IMPLEMENTATION.md\`

## Key Tasks
- [ ] Create ProfileManager window XAML + ViewModel
- [ ] Add profile list panel
- [ ] Create profile editor form
- [ ] Add profile selector to Add Download dialog
- [ ] Add profile selector to subscription settings
- [ ] Disable editing for built-in profiles
- [ ] Test profile creation/editing/deletion

## Acceptance Criteria
✅ Profile manager window functional
✅ Built-in profiles are read-only
✅ Custom profiles can be created/edited/deleted
✅ Profile selector works in download dialog
✅ Profile selector works in subscription settings
✅ All UI tests pass

**AI-Coded Project**: Use implementation guide with production-ready code.")
ISSUE8=$(echo "$ISSUE8_URL" | grep -o '[0-9]*$')
echo "✓ Issue #$ISSUE8 created"

# Issue #9: Test Coverage
echo "Creating Issue #9: Test Coverage..."
ISSUE9_URL=$(gh issue create \
  --title "Increase Test Coverage to 80%+" \
  --label "testing,p1-high,ai-coded" \
  --body "**Priority**: P1 (High) | **Complexity**: Medium | **Duration**: 3 days (AI-assisted) | **Dependencies**: #$ISSUE2, #$ISSUE4, #$ISSUE6, #$ISSUE8

## Description
Increase test coverage from 78% to 80%+ by writing additional unit tests, integration tests, and UI tests for new and existing features.

## Key Tasks
- [ ] Identify untested code paths (run coverage report)
- [ ] Write unit tests for LoggingService
- [ ] Write unit tests for ErrorHandlingService
- [ ] Write unit tests for DownloadQueueService
- [ ] Write unit tests for SearchService
- [ ] Write unit tests for DownloadProfileService
- [ ] Write integration tests for queue persistence
- [ ] Write integration tests for FTS5 search
- [ ] Write UI tests for new components
- [ ] Run full coverage analysis

## Acceptance Criteria
✅ Test coverage ≥ 80%
✅ All unit tests pass
✅ All integration tests pass
✅ All UI tests pass
✅ Coverage report generated
✅ No critical code paths untested

**Current Coverage**: 78% (205 passing tests)
**Target Coverage**: 80%+ (target: 250+ tests)

**AI-Coded Project**: All implementation guides include complete test suites.")
ISSUE9=$(echo "$ISSUE9_URL" | grep -o '[0-9]*$')
echo "✓ Issue #$ISSUE9 created"

# Issue #10: Performance Testing
echo "Creating Issue #10: Performance Testing..."
ISSUE10_URL=$(gh issue create \
  --title "Performance Testing & Optimization" \
  --label "performance,p1-high,ai-coded" \
  --body "**Priority**: P1 (High) | **Complexity**: Medium | **Duration**: 2 days (AI-assisted) | **Dependencies**: #$ISSUE2, #$ISSUE4, #$ISSUE6, #$ISSUE8

## Description
Measure and optimize application performance to meet Phase 1 targets: <2s startup, <200MB idle memory, <100ms search, 100+ concurrent downloads.

## Key Tasks
- [ ] Measure startup time (cold start)
- [ ] Measure memory usage (idle and under load)
- [ ] Measure search performance with 100k videos
- [ ] Stress test concurrent downloads (100+)
- [ ] Profile database query performance
- [ ] Profile UI render performance
- [ ] Identify and fix bottlenecks
- [ ] Re-measure after optimizations
- [ ] Document performance results

## Performance Targets
✅ Startup time: <2 seconds
✅ Memory usage: <200MB idle
✅ Search latency: <100ms for 100k videos
✅ Concurrent downloads: 100+ supported
✅ UI responsiveness: No freezing with 1000+ items

## Acceptance Criteria
✅ All performance targets met
✅ Performance benchmarks documented
✅ No performance regressions
✅ Bottlenecks identified and addressed

**AI-Coded Project**: Use profiling tools and optimization techniques from guides.")
ISSUE10=$(echo "$ISSUE10_URL" | grep -o '[0-9]*$')
echo "✓ Issue #$ISSUE10 created"

# Issue #11: Documentation
echo "Creating Issue #11: Documentation..."
ISSUE11_URL=$(gh issue create \
  --title "Documentation & User Guide" \
  --label "documentation,p1-high,ai-coded" \
  --body "**Priority**: P1 (High) | **Complexity**: Simple | **Duration**: 2 days (AI-assisted) | **Dependencies**: #$ISSUE2, #$ISSUE4, #$ISSUE6, #$ISSUE8

## Description
Update all documentation to reflect Phase 1 completion: README, user guide, API docs, ROADMAP progress, and release notes.

## Key Tasks
- [ ] Update README.md with new features
- [ ] Write user guide for new features (logging, error handling, queue, search, profiles)
- [ ] Document logging system usage
- [ ] Document error handling patterns
- [ ] Document download queue management
- [ ] Document search syntax and filters
- [ ] Document download profiles
- [ ] Update ROADMAP.md progress (Phase 1 → 100%)
- [ ] Write API documentation for new services
- [ ] Create release notes for v0.2.0-beta
- [ ] Update CONTRIBUTING.md
- [ ] Create troubleshooting guide

## Acceptance Criteria
✅ README.md up-to-date
✅ User guide complete with screenshots
✅ API documentation complete
✅ ROADMAP.md updated (Phase 1: 100%)
✅ Release notes written
✅ All links working
✅ No spelling/grammar errors

**AI-Coded Project**: Use Claude Code to help generate documentation from code.")
ISSUE11=$(echo "$ISSUE11_URL" | grep -o '[0-9]*$')
echo "✓ Issue #$ISSUE11 created"

# Issue #12: Release
echo "Creating Issue #12: Phase 1 Release..."
ISSUE12_URL=$(gh issue create \
  --title "Phase 1 Completion & Release Preparation (v0.2.0-beta)" \
  --label "release,p0-critical,ai-coded" \
  --body "**Priority**: P0 (Critical) | **Complexity**: Simple | **Duration**: 1 day | **Dependencies**: #$ISSUE9, #$ISSUE10, #$ISSUE11

## Description
Final review, testing, and release preparation for Phase 1 completion (v0.2.0-beta).

## Release Tasks
- [ ] Final code review (all PRs merged)
- [ ] Final testing (all tests pass)
- [ ] Cross-platform testing (Windows, Linux, macOS)
- [ ] Performance verification (all targets met)
- [ ] Security audit (basic)
- [ ] Update version to 0.2.0-beta
- [ ] Create release candidate build
- [ ] Test release candidate
- [ ] Create release notes
- [ ] Tag release in Git (v0.2.0-beta)
- [ ] Create GitHub Release
- [ ] Announce release

## Phase 1 Completion Checklist
- [x] Database layer (EF Core + SQLite)
- [x] Download functionality with queue
- [x] Video library browser with virtualization
- [x] Subscription system (channels/playlists)
- [x] Tartube import (full implementation)
- [x] UI testing infrastructure
- [ ] Comprehensive logging system
- [ ] Error handling & user feedback
- [ ] Persistent download queue
- [ ] Full-text search (FTS5)
- [ ] Download profiles

## Acceptance Criteria
✅ All issues closed
✅ All tests pass (250+ tests)
✅ All performance targets met
✅ Documentation complete
✅ Version 0.2.0-beta tagged
✅ Release candidate tested on all platforms
✅ Release notes published
✅ GitHub Release created

## Target
🎯 **v0.2.0-beta release** - Phase 1 complete!

**AI-Coded Project**: Complete Phase 1 with all features implemented using AI-assisted development.")
ISSUE12=$(echo "$ISSUE12_URL" | grep -o '[0-9]*$')
echo "✓ Issue #$ISSUE12 created"

echo ""
echo "================================================"
echo "✅ Successfully created all 12 GitHub issues!"
echo "================================================"
echo ""
echo "Issues created:"
echo "  #$ISSUE1 - Comprehensive Logging System"
echo "  #$ISSUE2 - Error Handling & User Feedback (depends on #$ISSUE1)"
echo "  #$ISSUE3 - Persistent Download Queue (depends on #$ISSUE1)"
echo "  #$ISSUE4 - Queue Management UI (depends on #$ISSUE3)"
echo "  #$ISSUE5 - Full-Text Search FTS5 (depends on #$ISSUE1)"
echo "  #$ISSUE6 - Search UI (depends on #$ISSUE5)"
echo "  #$ISSUE7 - Download Profiles System (depends on #$ISSUE1)"
echo "  #$ISSUE8 - Profile Management UI (depends on #$ISSUE7)"
echo "  #$ISSUE9 - Test Coverage 80%+ (depends on #$ISSUE2,#$ISSUE4,#$ISSUE6,#$ISSUE8)"
echo "  #$ISSUE10 - Performance Testing (depends on #$ISSUE2,#$ISSUE4,#$ISSUE6,#$ISSUE8)"
echo "  #$ISSUE11 - Documentation (depends on #$ISSUE2,#$ISSUE4,#$ISSUE6,#$ISSUE8)"
echo "  #$ISSUE12 - Phase 1 Release (depends on #$ISSUE9,#$ISSUE10,#$ISSUE11)"
echo ""
echo "View all issues: gh issue list"
echo "View project board: Visit GitHub repository → Projects"
echo ""
echo "🚀 Ready to start Phase 1 implementation!"
