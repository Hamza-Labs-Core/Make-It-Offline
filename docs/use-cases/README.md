# Make-It-Offline UI Use Cases

## Overview

This directory contains comprehensive UI/UX use cases for the Make-It-Offline application. Each use case documents user interactions, expected system responses, UI state changes, success criteria, and alternative flows.

These use cases serve multiple purposes:
- **Testing Guide**: Testers can follow step-by-step scenarios to verify functionality
- **Documentation**: Developers understand expected behavior for each feature
- **Requirements**: Product owners have detailed specifications for each user interaction
- **Training**: New team members learn how the application works

## Document Organization

### [01-navigation-flows.md](./01-navigation-flows.md)
**Navigation and View Switching**

Covers all navigation patterns in the application:
- UC-NAV-001: Launch Application
- UC-NAV-002: Navigate to Downloads View
- UC-NAV-003: Navigate to Queue View
- UC-NAV-004: Navigate to Library View
- UC-NAV-005: Navigate to Subscriptions View
- UC-NAV-006: Navigate to Settings
- UC-NAV-007: Switch Between Channels and Playlists Tabs
- UC-NAV-008: Access Menu Commands
- UC-NAV-009: Return to Main Window from Settings
- UC-NAV-010: View Application Logs

**Key Concepts:**
- Sidebar navigation buttons
- View switching mechanics
- CurrentView and CurrentContentViewModel
- Window management (main window, settings window)
- Menu bar commands

---

### [02-download-management.md](./02-download-management.md)
**Download and Queue Management**

Covers all download-related workflows:

**Simple Downloads View:**
- UC-DL-001: Add Single Download via Dialog
- UC-DL-002: Submit Download from Dialog
- UC-DL-003: Cancel Download Dialog
- UC-DL-004: Cancel Active Download
- UC-DL-005: Retry Failed Download
- UC-DL-006: Remove Download from List
- UC-DL-007: Monitor Download Progress

**Queue Management:**
- UC-DL-008: Add Download to Queue
- UC-DL-009: Submit URL to Queue
- UC-DL-010: Add Multiple URLs to Queue
- UC-DL-011: Submit Multiple URLs
- UC-DL-012: Start Queue Processing
- UC-DL-013: Stop Queue Processing
- UC-DL-014: Pause All Downloads
- UC-DL-015: Resume All Downloads

**Key Concepts:**
- DownloadItem model (Status, Progress, Priority)
- Download states and transitions
- Queue vs. Simple Downloads
- Concurrent download management
- Progress tracking and statistics

---

### [03-settings-management.md](./03-settings-management.md)
**Application Settings Configuration**

Covers all settings-related operations:
- UC-SET-001: Open Settings Window
- UC-SET-002: Modify Download Folder
- UC-SET-003: Adjust Max Concurrent Downloads
- UC-SET-004: Change Preferred Video Quality
- UC-SET-005: Toggle Subtitle Download
- UC-SET-006: Toggle Dark Mode
- UC-SET-007: Modify yt-dlp Path
- UC-SET-008: Modify FFmpeg Path
- UC-SET-009: Save Settings
- UC-SET-010: Reset Settings to Defaults
- UC-SET-011: Close Settings Without Saving
- UC-SET-012: Switch Settings Categories (Future)
- UC-SET-013: Validate Settings Input (Future Enhancement)

**Key Concepts:**
- AppSettings model
- Settings persistence (JSON file)
- SettingsService
- Default settings
- Settings impact on DownloadService

**Settings File Locations:**
- Windows: `%LocalAppData%\Make-It-Offline\settings.json`
- Linux: `~/.local/share/Make-It-Offline/settings.json`
- macOS: `~/Library/Application Support/Make-It-Offline/settings.json`

---

### [04-dialog-interactions.md](./04-dialog-interactions.md)
**Modal Dialogs and Multi-Step Wizards**

Covers all dialog-based interactions:

**Simple Dialogs:**
- UC-DLG-001: Add Download Dialog (Simple)
- UC-DLG-002: Add URL to Queue Dialog
- UC-DLG-003: Add Multiple URLs Dialog
- UC-DLG-004: Add Subscription Dialog
- UC-DLG-005: Submit Subscription
- UC-DLG-006: Cancel Subscription Dialog
- UC-DLG-007: Error Dialog Display

**Import Wizard (4-Step):**
- UC-DLG-008: Import Wizard - Step 1 (File Selection)
- UC-DLG-009: Import Wizard - Step 2 (Preview and Options)
- UC-DLG-010: Import Wizard - Step 3 (Progress)
- UC-DLG-011: Import Wizard - Step 4 (Results)
- UC-DLG-012: Navigate Back in Wizard

**Key Concepts:**
- Modal overlay pattern
- Dialog design guidelines
- Focus management
- Progress indication
- ImportWizardViewModel
- TartubeImportCoordinator

---

### [05-error-scenarios.md](./05-error-scenarios.md)
**Error Handling and Recovery**

Covers all error conditions and recovery workflows:
- UC-ERR-001: Download Fails - Network Error
- UC-ERR-002: Invalid URL Error
- UC-ERR-003: Disk Space Insufficient
- UC-ERR-004: yt-dlp Not Found
- UC-ERR-005: FFmpeg Not Found
- UC-ERR-006: Video No Longer Available
- UC-ERR-007: Permission Denied (Download Folder)
- UC-ERR-008: Database Connection Failure
- UC-ERR-009: Settings Load Failure
- UC-ERR-010: Subscription Check Failure
- UC-ERR-011: Queue Manager Initialization Failure
- UC-ERR-012: Import Wizard Errors

**Key Concepts:**
- Exception handling hierarchy
- MakeItOfflineException
- ErrorTrackingService
- ErrorDialog and ErrorDialogViewModel
- User-friendly error messages
- Technical details (stack traces)
- Error recovery strategies
- Graceful degradation

**Error Message Best Practices:**
- Clear, non-technical language
- Actionable suggestions
- Technical details in expandable section
- Copy to clipboard capability

---

### [06-advanced-workflows.md](./06-advanced-workflows.md)
**Complex Multi-Step Workflows**

Covers end-to-end scenarios combining multiple features:
- UC-ADV-001: Complete Video Download Workflow
- UC-ADV-002: Batch Download with Queue Management
- UC-ADV-003: Subscribe to Channel with Auto-Download
- UC-ADV-004: Search and Filter Large Video Library
- UC-ADV-005: Import Tartube Data (Complete Workflow)
- UC-ADV-006: Download Profile Management (Future Feature)

**Key Concepts:**
- End-to-end user journeys
- Multi-phase workflows
- Background processing
- Performance requirements
- Large-scale data handling
- Auto-download subscriptions
- Full-text search (FTS5)

**Performance Requirements:**
- View navigation: < 100ms
- Search results: < 500ms for 10k+ videos
- Download start: < 2 seconds
- Memory usage: < 200MB idle, < 500MB with active downloads
- Database queries: < 500ms for searches

---

## Use Case Template

Each use case follows this structure:

### Use Case ID and Title
**UC-XXX-###: Descriptive Title**

### Sections:
- **Preconditions**: Required state before user action
- **User Actions**: Step-by-step user interactions
- **Expected System Response**: What the system does
- **Expected UI Changes**: What the user sees
- **Success Criteria**: How to verify correct behavior
- **Alternative Flows**: Error cases, variations, edge cases

## Application Architecture Reference

### Main Components

**ViewModels:**
- `MainWindowViewModel`: Root ViewModel, manages navigation
- `QueueViewModel`: Queue management functionality
- `LibraryViewModel`: Video library browser (supports 100k+ videos)
- `SubscriptionsViewModel`: Channel/playlist subscriptions
- `ImportWizardViewModel`: Tartube import wizard
- `ErrorDialogViewModel`: Error display

**Services:**
- `DownloadService`: Manages yt-dlp downloads
- `DownloadQueueManager`: Queue processing and prioritization
- `SettingsService`: Settings persistence
- `SubscriptionService`: Subscription management
- `BackgroundPollingService`: Periodic subscription checks
- `TartubeImportCoordinator`: Tartube data import
- `ErrorTrackingService`: Error logging and tracking

**Models:**
- `DownloadItem`: Represents a download (in-memory)
- `DownloadQueueItem`: Queue database record
- `Video`: Video database record
- `Channel`: Channel database record
- `Playlist`: Playlist database record
- `AppSettings`: Application settings

**Database:**
- SQLite with Entity Framework Core
- FTS5 full-text search for video library
- Repositories for data access (VideoRepository, ChannelRepository, etc.)

### Navigation Flow

```
MainWindow (MainWindowViewModel)
├── Sidebar Navigation
│   ├── Downloads → MainWindowViewModel (DownloadItems list)
│   ├── Queue → QueueViewModel
│   ├── Library → LibraryViewModel
│   ├── Subscriptions → SubscriptionsViewModel
│   └── Settings → SettingsWindow (new window)
└── Content Area (ContentControl with DataTemplates)
```

### Download State Machine

```
Queued → Downloading → Complete
   ↓         ↓            ↑
   ↓      Paused ---------┘
   ↓         ↓
   ↓----→ Failed ←--------
   ↓         ↓
   └----→ Cancelled ←-----
```

### Dialog Hierarchy

```
Main Window
├── Add Download Dialog (overlay)
├── Settings Window (separate window)
└── Queue View
    ├── Add URL Dialog (overlay)
    └── Add Multiple Dialog (overlay)

Subscriptions View
└── Add Subscription Dialog (overlay)

Any View
└── Error Dialog (modal window)

Import Wizard (separate window, 4 steps)
```

## Testing Guidelines

### Manual Testing
1. Start at UC-NAV-001 (Launch Application)
2. Follow each use case step-by-step
3. Verify expected UI changes match actual behavior
4. Test alternative flows (error scenarios)
5. Verify success criteria

### Regression Testing
Key workflows to test after changes:
1. UC-ADV-001: Complete Video Download Workflow
2. UC-ADV-002: Batch Download with Queue Management
3. UC-ADV-004: Search and Filter Large Video Library
4. UC-ADV-005: Import Tartube Data

### Performance Testing
Monitor these metrics:
- Application startup time (< 2 seconds)
- Memory usage (< 200MB idle)
- Search performance (< 500ms for 10k+ videos)
- Download throughput (network dependent)
- Database query times (< 500ms)

### Error Testing
Simulate these error conditions:
1. Network disconnection during download
2. Disk full during download
3. Invalid URLs
4. Missing yt-dlp or FFmpeg
5. Database corruption
6. Permission denied scenarios

## Contributing

When adding new features:
1. **Before implementation**: Write use cases first
2. **During development**: Update use cases as behavior changes
3. **After completion**: Verify implementation matches use cases
4. **For bug fixes**: Add alternative flows documenting the bug and fix

### Use Case Naming Convention
- Navigation: `UC-NAV-###`
- Downloads: `UC-DL-###`
- Settings: `UC-SET-###`
- Dialogs: `UC-DLG-###`
- Errors: `UC-ERR-###`
- Advanced: `UC-ADV-###`

## Version Information

- **Application Version**: 0.1.0-alpha
- **Documentation Version**: 1.0
- **Last Updated**: 2025-10-15
- **Technology Stack**: Avalonia 11.3.6 + C# .NET 9

## Related Documentation

- **README.md**: Project overview and quick start
- **ROADMAP.md**: Development phases and milestones
- **FEATURES.md**: Complete feature list
- **PRIORITIES.md**: Top user-requested features
- **ARCHITECTURE.md**: Technical architecture details
- **docs/SEARCH-IMPLEMENTATION.md**: Search system documentation

## Quick Reference

### Common User Actions
| Action | Use Case | Document |
|--------|----------|----------|
| Add a download | UC-DL-001 | 02-download-management.md |
| Search library | UC-ADV-004 | 06-advanced-workflows.md |
| Subscribe to channel | UC-DLG-004 | 04-dialog-interactions.md |
| Change settings | UC-SET-001 | 03-settings-management.md |
| Import from Tartube | UC-DLG-008 | 04-dialog-interactions.md |
| Handle errors | UC-ERR-* | 05-error-scenarios.md |

### Key Keyboard Shortcuts (Future Enhancement)
Currently not implemented, but recommended:
- `Ctrl+N`: New download
- `Ctrl+L`: Focus Library search
- `Ctrl+,`: Open Settings
- `F5`: Refresh current view
- `Esc`: Close dialog/cancel operation

### Support Resources
- GitHub Issues: [Make-It-Offline Issues](https://github.com/Make-It-Offline/issues)
- yt-dlp Documentation: https://github.com/yt-dlp/yt-dlp
- FFmpeg Documentation: https://ffmpeg.org/documentation.html
