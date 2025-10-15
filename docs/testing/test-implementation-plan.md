# Test Implementation Plan: UI Flow Testing Strategy

**Project**: Make-It-Offline
**Version**: 0.1.0-alpha
**Date**: 2025-10-15
**Status**: Planning Phase

## Executive Summary

This document provides a comprehensive plan for implementing UI flow testing based on:
1. **68 detailed use cases** covering all user interactions
2. **Research on Avalonia Appium testing** (with limitations identified)
3. **Analysis of 153 existing headless tests** (145 passing, 94.8% success rate)

### Key Decision: Hybrid Testing Strategy

**Recommendation**: 90% Headless Testing + 10% Appium E2E Testing

- **Primary**: Avalonia Headless XUnit (fast, stable, cross-platform)
- **Secondary**: Appium for critical platform-specific E2E scenarios
- **Rationale**: Avalonia team recommends against Appium as primary framework due to instability

---

## Table of Contents

1. [Current State Analysis](#current-state-analysis)
2. [Use Case Coverage](#use-case-coverage)
3. [Test Strategy by Category](#test-strategy-by-category)
4. [Tests to Keep](#tests-to-keep)
5. [Tests to Modify/Enhance](#tests-to-modify-enhance)
6. [Tests to Add](#tests-to-add)
7. [Appium Implementation Plan](#appium-implementation-plan)
8. [Implementation Roadmap](#implementation-roadmap)
9. [Success Metrics](#success-metrics)

---

## 1. Current State Analysis

### Existing Test Suite (tests/MakeItOffline.UI.Tests/)

**Total Tests**: 153 tests across 22 files
- ✅ **145 passing** (94.8%)
- ⚠️ **8 failing** (visual snapshot tests with expected baseline differences)

### Test Categories

| Category | Count | Coverage | Quality |
|----------|-------|----------|---------|
| Unit-Level UI Tests | 18 | Good | High |
| Integration Tests | 21 | Good | High |
| Interaction Tests | 24 | Partial | Medium |
| Visual Regression | 8+ | Limited | Medium |
| Performance Tests | 15+ | Excellent | High |
| Accessibility Tests | 16+ | Good | High |

### Strengths

✅ **Excellent headless testing foundation**
- Fast execution (seconds, not minutes)
- Reliable CI/CD integration
- Cross-platform support
- Strong MVVM command testing

✅ **Comprehensive performance testing**
- Startup time validation (< 2s target)
- Memory leak detection
- Concurrency stress tests

✅ **Accessibility coverage**
- Keyboard navigation
- WCAG 2.1 Level AA compliance
- Focus management

### Gaps Identified

❌ **Missing critical user flows**
- Search functionality UI tests
- Queue management (drag-drop reordering)
- Multi-step workflows (e.g., complete download → library → play)
- Error recovery workflows

❌ **Limited visual validation**
- Only 8 snapshot tests
- No dark mode testing
- No responsive layout validation

❌ **No real E2E testing**
- All tests use headless mode (no actual rendering)
- Cannot test platform-specific behavior
- Cannot validate real user gestures

---

## 2. Use Case Coverage

### Use Cases Created (docs/use-cases/)

**68 use cases** organized across 6 documents:

| Document | Use Cases | Priority |
|----------|-----------|----------|
| 01-navigation-flows.md | 10 | High |
| 02-download-management.md | 15 | Critical |
| 03-settings-management.md | 13 | High |
| 04-dialog-interactions.md | 12 | High |
| 05-error-scenarios.md | 12 | Critical |
| 06-advanced-workflows.md | 6 | Medium |

### Coverage Analysis

#### ✅ Well-Covered Use Cases (Current Tests)

- UC-NAV-001: Application Launch (StartupPerformanceTests)
- UC-NAV-002 to UC-NAV-006: View switching (MainWindowTests, ButtonClickTests)
- UC-DL-001: Add single download (ButtonClickTests, MainWindowTests)
- UC-DL-003: Cancel download (ButtonClickTests)
- UC-DL-004: Retry failed download (ButtonClickTests)
- UC-DL-005: Remove download (ButtonClickTests)
- UC-SET-001 to UC-SET-006: Settings management (SettingsServiceTests)
- UC-DLG-001: Add Download Dialog (MainWindowTests)

#### ⚠️ Partially Covered Use Cases

- UC-DL-002: Monitor download progress (simulated, not real)
- UC-DL-008: Change download priority (missing UI tests)
- UC-DL-009: Reorder queue (missing drag-drop tests)
- UC-ERR-001 to UC-ERR-012: Error scenarios (partial coverage)

#### ❌ Not Covered Use Cases

- UC-DL-006 to UC-DL-007: Batch operations
- UC-DL-010 to UC-DL-015: Advanced queue management
- UC-DLG-004 to UC-DLG-007: Import wizard workflows
- UC-ADV-001 to UC-ADV-006: Complete multi-step workflows
- UC-ERR-008 to UC-ERR-012: Complex error recovery

---

## 3. Test Strategy by Category

### A. Navigation Flows (10 use cases)

**Current Coverage**: 80% via headless tests

**Strategy**: ✅ Keep headless, ✅ Add Appium for validation

| Use Case | Current Test | Keep | Modify | Add Appium |
|----------|--------------|------|--------|------------|
| UC-NAV-001: Launch | StartupPerformanceTests | ✅ | Enhance with metrics | ✅ Platform-specific |
| UC-NAV-002-006: View Switch | MainWindowTests, ButtonClickTests | ✅ | Add visual validation | ✅ E2E flow |
| UC-NAV-007: Settings | SettingsWindowTests | ✅ | Add integration test | ❌ |
| UC-NAV-008: Library | None | ❌ | N/A | ✅ Add both |
| UC-NAV-009: Menu | None | ❌ | N/A | ✅ Add both |
| UC-NAV-010: Tab Switching | KeyboardNavigationTests | ✅ | Enhance coverage | ❌ |

**Actions**:
- ✅ Keep existing: MainWindowTests, ButtonClickTests, SettingsWindowTests
- 🔧 Enhance: Add visual snapshots for each view
- ➕ Add: LibraryNavigationTests (headless), MenuInteractionTests (headless)
- ➕ Add: NavigationFlowE2ETests (Appium) - critical path only

---

### B. Download Management (15 use cases)

**Current Coverage**: 40% via headless tests

**Strategy**: ✅ Expand headless significantly, ✅ Add Appium for E2E

| Use Case | Current Test | Keep | Modify | Add Appium |
|----------|--------------|------|--------|------------|
| UC-DL-001: Add Download | ButtonClickTests | ✅ | Add validation tests | ✅ E2E with real yt-dlp |
| UC-DL-002: Monitor Progress | ComprehensiveIntegrationTests | ✅ | Add real progress simulation | ✅ Visual progress bar |
| UC-DL-003: Cancel Download | ButtonClickTests | ✅ | Add cleanup validation | ❌ |
| UC-DL-004: Retry Failed | ButtonClickTests | ✅ | Add error state tests | ✅ Full recovery flow |
| UC-DL-005: Remove Download | ButtonClickTests | ✅ | Add file deletion test | ❌ |
| UC-DL-006: Batch Add | None | ❌ | N/A | ✅ Add both |
| UC-DL-007: Start All | None | ❌ | N/A | ✅ Add headless only |
| UC-DL-008: Priority | None | ❌ | N/A | ✅ Add headless only |
| UC-DL-009: Reorder Queue | None | ❌ | N/A | ✅ Add Appium (drag-drop) |
| UC-DL-010: Pause/Resume | None | ❌ | N/A | ✅ Add both |
| UC-DL-011: Clear Complete | None | ❌ | N/A | ✅ Add headless only |
| UC-DL-012: Filter by Status | None | ❌ | N/A | ✅ Add headless only |
| UC-DL-013: Sort Downloads | None | ❌ | N/A | ✅ Add headless only |
| UC-DL-014: View Details | None | ❌ | N/A | ✅ Add headless only |
| UC-DL-015: Statistics | None | ❌ | N/A | ✅ Add headless only |

**Actions**:
- ✅ Keep existing: All ButtonClickTests, ComprehensiveIntegrationTests
- 🔧 Enhance: Add more states, edge cases, cleanup validation
- ➕ Add headless: BatchOperationsTests, QueueManagementTests, FilteringTests, SortingTests, StatisticsTests
- ➕ Add Appium: DownloadFlowE2ETests (UC-DL-001, 002, 004, 006, 009)

---

### C. Settings Management (13 use cases)

**Current Coverage**: 70% via headless tests

**Strategy**: ✅ Keep headless, minimal Appium

| Use Case | Current Test | Keep | Modify | Add Appium |
|----------|--------------|------|--------|------------|
| UC-SET-001 to UC-SET-006 | SettingsServiceTests, Integration | ✅ | Add UI binding tests | ❌ |
| UC-SET-007: Validation | None | ❌ | N/A | ✅ Add headless only |
| UC-SET-008 to UC-SET-013 | Partial | ✅ | Expand coverage | ✅ One E2E test |

**Actions**:
- ✅ Keep existing: SettingsServiceTests, ComprehensiveIntegrationTests
- 🔧 Enhance: Add validation tests, UI binding tests
- ➕ Add headless: SettingsValidationTests, SettingsUITests
- ➕ Add Appium: SettingsE2ETests (one comprehensive flow)

---

### D. Dialog Interactions (12 use cases)

**Current Coverage**: 30% via headless tests

**Strategy**: ✅ Expand headless, ✅ Add Appium for wizards

| Use Case | Current Test | Keep | Modify | Add Appium |
|----------|--------------|------|--------|------------|
| UC-DLG-001 to UC-DLG-003 | MainWindowTests | ✅ | Add more dialog tests | ❌ |
| UC-DLG-004 to UC-DLG-007 | None | ❌ | N/A | ✅ Add both |
| UC-DLG-008 to UC-DLG-012 | None | ❌ | N/A | ✅ Add headless only |

**Actions**:
- ✅ Keep existing: MainWindowTests dialog tests
- 🔧 Enhance: Add keyboard shortcuts, validation
- ➕ Add headless: DialogInteractionTests (all simple dialogs)
- ➕ Add Appium: ImportWizardE2ETests (UC-DLG-004 to 007)

---

### E. Error Scenarios (12 use cases)

**Current Coverage**: 20% via headless tests

**Strategy**: ✅ Major expansion needed (critical for reliability)

| Use Case | Current Test | Keep | Modify | Add Appium |
|----------|--------------|------|--------|------------|
| UC-ERR-001: Network Error | ComprehensiveIntegrationTests | ✅ | Add more scenarios | ✅ Real network failure |
| UC-ERR-002 to UC-ERR-012 | Minimal | ⚠️ | Expand significantly | ✅ Select critical flows |

**Actions**:
- ✅ Keep existing: ComprehensiveIntegrationTests error tests
- 🔧 Enhance: Add comprehensive error simulation
- ➕ Add headless: **ErrorHandlingTests** (NEW, high priority)
  - NetworkErrorTests
  - ValidationErrorTests
  - DependencyErrorTests
  - FileSystemErrorTests
  - DatabaseErrorTests
- ➕ Add Appium: ErrorRecoveryE2ETests (critical recovery flows)

---

### F. Advanced Workflows (6 use cases)

**Current Coverage**: 10% via headless tests

**Strategy**: ✅ Add headless, ✅ Critical for Appium E2E

| Use Case | Current Test | Keep | Modify | Add Appium |
|----------|--------------|------|--------|------------|
| UC-ADV-001 to UC-ADV-006 | ComprehensiveIntegrationTests (partial) | ✅ | Expand workflows | ✅ Add all 6 E2E tests |

**Actions**:
- ✅ Keep existing: ComprehensiveIntegrationTests workflow tests
- 🔧 Enhance: Add more multi-step scenarios
- ➕ Add headless: WorkflowTests (multi-step simulations)
- ➕ Add Appium: **AdvancedWorkflowE2ETests** (all 6 use cases)
  - Complete download workflow
  - Batch download with queue management
  - Channel subscription with auto-download
  - Search large library (10k+ videos)
  - Tartube import workflow
  - Download profiles workflow

---

## 4. Tests to Keep

### ✅ Keep All Existing Tests (145 passing tests)

**Rationale**: Current test suite is high quality with 94.8% pass rate

#### A. View Tests
- ✅ `Views/MainWindowTests.cs` (10 tests) - Core window functionality
- ✅ `Views/SettingsWindowTests.cs` (6 tests) - Settings window validation

#### B. Interaction Tests
- ✅ `Interactions/ButtonClickTests.cs` (15 tests) - Command execution
- ✅ `Interactions/TextInputTests.cs` - Text input validation

#### C. Accessibility Tests
- ✅ `Accessibility/KeyboardNavigationTests.cs` (9 tests) - Keyboard support
- ✅ `Accessibility/WCAGComplianceTests.cs` - WCAG 2.1 AA compliance
- ✅ `Accessibility/ScreenReaderTests.cs` - Screen reader support
- ✅ `Accessibility/HighContrastTests.cs` - High contrast mode
- ✅ `Accessibility/FocusManagementTests.cs` - Focus order

#### D. Performance Tests
- ✅ `Performance/StartupPerformanceTests.cs` (6 tests) - Startup < 2s target
- ✅ `Performance/RenderPerformanceTests.cs` - Rendering speed
- ✅ `Performance/MemoryLeakTests.cs` - Memory leak detection
- ✅ `Performance/VirtualizationPerformanceTests.cs` - List performance
- ✅ `Performance/ConcurrencyTests.cs` - Concurrent operations
- ✅ `Performance/StressTests.cs` - Load testing

#### E. Integration Tests
- ✅ `Integration/ComprehensiveIntegrationTests.cs` (25 tests) - Multi-component workflows
- ✅ `Integration/DatabaseIntegrationTests.cs` - Database operations

#### F. Visual Regression Tests
- ✅ `Snapshots/MainWindowSnapshotTests.cs` (8 tests) - Visual consistency
- ✅ `Snapshots/SettingsWindowSnapshotTests.cs` - Settings UI consistency

**Action**: Keep all 145 passing tests, fix 8 snapshot baseline issues

---

## 5. Tests to Modify/Enhance

### 🔧 Enhance Existing Tests

#### A. MainWindowTests.cs
**Current**: 10 tests covering initialization, sizing, navigation
**Enhancements**:
```csharp
// Add visual validation
[AvaloniaFact]
public async Task MainWindow_ViewTransition_ShouldAnimateSmoothly()
{
    // Test smooth view transitions (UC-NAV-002 to 006)
    // Verify no flickering, proper fade animations
}

// Add state persistence
[AvaloniaFact]
public async Task MainWindow_CloseAndReopen_ShouldRestoreLastView()
{
    // Test view state persistence (UC-NAV-001)
}
```

#### B. ButtonClickTests.cs
**Current**: 15 tests covering basic button clicks
**Enhancements**:
```csharp
// Add batch operations
[AvaloniaFact]
public void StartAllButton_Click_ShouldStartAllQueuedDownloads()
{
    // Test UC-DL-007: Start all queued downloads
}

[AvaloniaFact]
public void PauseResumeButton_Click_ShouldToggleState()
{
    // Test UC-DL-010: Pause/Resume functionality
}

// Add priority management
[AvaloniaFact]
public void PriorityButton_Click_ShouldUpdateQueueOrder()
{
    // Test UC-DL-008: Change download priority
}
```

#### C. ComprehensiveIntegrationTests.cs
**Current**: 25 tests covering workflows
**Enhancements**:
```csharp
// Add complete multi-step workflows
[AvaloniaFact]
public async Task CompleteChannelSubscriptionWorkflow_ShouldSucceed()
{
    // Test UC-ADV-003: Add subscription → Fetch videos → Auto-download
}

[AvaloniaFact]
public async Task SearchLargeLibraryWorkflow_ShouldPerform()
{
    // Test UC-ADV-004: Search 10k+ videos in < 500ms
}
```

#### D. StartupPerformanceTests.cs
**Current**: 6 tests measuring startup time
**Enhancements**:
```csharp
// Add detailed startup profiling
[AvaloniaFact]
public async Task MainWindow_Startup_ShouldProfileComponents()
{
    // Profile: ViewModel init, DB connection, UI render
    // Track each component's contribution to startup time
}
```

#### E. SnapshotTests (MainWindowSnapshotTests.cs)
**Current**: 8 tests for download states
**Enhancements**:
```csharp
// Add dark mode snapshots
[AvaloniaFact]
public async Task MainWindow_DarkMode_ShouldMatchBaseline()
{
    // Test visual consistency in dark theme
}

// Add all views
[AvaloniaFact]
public async Task LibraryView_WithVideos_ShouldMatchBaseline()
{
    // Snapshot each view (Downloads, Queue, Library, Subscriptions)
}
```

---

## 6. Tests to Add

### ➕ New Headless Tests (High Priority)

#### A. Queue Management Tests (UC-DL-006 to 015)
**New File**: `tests/MakeItOffline.UI.Tests/QueueManagement/QueueManagementTests.cs`

```csharp
public class QueueManagementTests : AvaloniaTestBase
{
    [AvaloniaFact]
    public void BatchAddUrls_ShouldAddMultipleToQueue()
    {
        // Test UC-DL-006: Add multiple URLs at once
    }

    [AvaloniaFact]
    public void StartAll_ShouldStartQueuedDownloads()
    {
        // Test UC-DL-007: Start all queued downloads
    }

    [AvaloniaFact]
    public void ChangePriority_ShouldReorderQueue()
    {
        // Test UC-DL-008: Change download priority
    }

    [AvaloniaFact]
    public void PauseResume_ShouldMaintainProgress()
    {
        // Test UC-DL-010: Pause and resume downloads
    }

    [AvaloniaFact]
    public void ClearCompleted_ShouldRemoveCompleteDownloads()
    {
        // Test UC-DL-011: Clear completed downloads
    }

    [AvaloniaFact]
    public void FilterByStatus_ShouldShowFilteredItems()
    {
        // Test UC-DL-012: Filter downloads by status
    }

    [AvaloniaFact]
    public void SortDownloads_ShouldReorder()
    {
        // Test UC-DL-013: Sort by name, date, size, etc.
    }
}
```

#### B. Error Handling Tests (UC-ERR-001 to 012)
**New File**: `tests/MakeItOffline.UI.Tests/ErrorHandling/ErrorHandlingTests.cs`

```csharp
public class ErrorHandlingTests : AvaloniaTestBase
{
    [AvaloniaFact]
    public async Task NetworkError_ShouldShowRetryOption()
    {
        // Test UC-ERR-001: Network connection failure
        // Verify error dialog, retry button, error message
    }

    [AvaloniaFact]
    public void InvalidUrl_ShouldShowValidationError()
    {
        // Test UC-ERR-002: Invalid URL format
    }

    [AvaloniaFact]
    public async Task DiskSpaceLow_ShouldWarnUser()
    {
        // Test UC-ERR-003: Insufficient disk space
    }

    [AvaloniaFact]
    public async Task MissingYtDlp_ShouldPromptDownload()
    {
        // Test UC-ERR-004: yt-dlp not found
    }

    [AvaloniaFact]
    public void PermissionDenied_ShouldShowClearError()
    {
        // Test UC-ERR-005: Folder permission denied
    }

    [AvaloniaFact]
    public async Task DatabaseError_ShouldRecoverGracefully()
    {
        // Test UC-ERR-006: Database connection failure
    }

    // ... tests for UC-ERR-007 to 012
}
```

#### C. Dialog Interaction Tests (UC-DLG-001 to 012)
**New File**: `tests/MakeItOffline.UI.Tests/Dialogs/DialogInteractionTests.cs`

```csharp
public class DialogInteractionTests : AvaloniaTestBase
{
    [AvaloniaFact]
    public void AddUrlDialog_EnterAndCancel_ShouldNotAdd()
    {
        // Test UC-DLG-002: Cancel should not add download
    }

    [AvaloniaFact]
    public void AddMultipleUrlsDialog_PasteAndAdd_ShouldAddAll()
    {
        // Test UC-DLG-003: Add multiple URLs from clipboard
    }

    [AvaloniaFact]
    public void ErrorDialog_Display_ShouldShowDetails()
    {
        // Test UC-DLG-008: Error dialog with expandable details
    }

    [AvaloniaFact]
    public void ConfirmationDialog_Delete_ShouldRequireConfirm()
    {
        // Test UC-DLG-009: Confirmation before deletion
    }

    // ... tests for remaining dialog interactions
}
```

#### D. Settings UI Tests (UC-SET-007 to 013)
**New File**: `tests/MakeItOffline.UI.Tests/Settings/SettingsUITests.cs`

```csharp
public class SettingsUITests : AvaloniaTestBase
{
    [AvaloniaFact]
    public void DownloadFolder_InvalidPath_ShouldShowValidation()
    {
        // Test UC-SET-007: Validate folder paths
    }

    [AvaloniaFact]
    public void MaxConcurrent_OutOfRange_ShouldShowError()
    {
        // Test UC-SET-007: Validate numeric ranges
    }

    [AvaloniaFact]
    public void ResetToDefaults_ShouldRestoreOriginalValues()
    {
        // Test UC-SET-006: Reset button functionality
    }

    [AvaloniaFact]
    public async Task SaveSettings_ShouldPersistAcrossRestart()
    {
        // Test UC-SET-005: Settings persistence
    }
}
```

#### E. Search Functionality Tests (UC-ADV-004)
**New File**: `tests/MakeItOffline.UI.Tests/Search/SearchFunctionalityTests.cs`

```csharp
public class SearchFunctionalityTests : AvaloniaTestBase
{
    [AvaloniaFact]
    public async Task Search_LargeLibrary_ShouldReturnInUnder500ms()
    {
        // Test UC-ADV-004: Search 10k+ videos
        // Generate 10,000 test videos
        // Measure search performance: < 500ms
    }

    [AvaloniaFact]
    public void Search_WithFilters_ShouldCombineResults()
    {
        // Test advanced filtering with search
    }

    [AvaloniaFact]
    public void Search_RealTimeUpdate_ShouldShowResultsAsTyping()
    {
        // Test incremental search results
    }
}
```

#### F. Workflow Tests (UC-ADV-001 to 006)
**New File**: `tests/MakeItOffline.UI.Tests/Workflows/WorkflowTests.cs`

```csharp
public class WorkflowTests : AvaloniaTestBase
{
    [AvaloniaFact]
    public async Task CompleteDownloadWorkflow_ShouldSucceed()
    {
        // Test UC-ADV-001: Add URL → Download → Complete → View in Library
        // Full workflow simulation
    }

    [AvaloniaFact]
    public async Task BatchDownloadWorkflow_ShouldManageQueue()
    {
        // Test UC-ADV-002: Add 20 URLs → Manage queue → Prioritize → Download
    }

    [AvaloniaFact]
    public async Task ChannelSubscriptionWorkflow_ShouldAutoDownload()
    {
        // Test UC-ADV-003: Subscribe → Auto-fetch → Auto-download new videos
    }

    [AvaloniaFact]
    public async Task TartubeImportWorkflow_ShouldMigrateData()
    {
        // Test UC-ADV-005: Import wizard → Parse DB → Migrate videos → Verify
    }
}
```

---

### ➕ New Appium E2E Tests (Lower Priority, Critical Flows Only)

#### Setup: Create Appium Test Project
**New Project**: `tests/MakeItOffline.Appium.Tests/`

**Project Structure**:
```
tests/MakeItOffline.Appium.Tests/
├── MakeItOffline.Appium.Tests.csproj
├── AppiumTestBase.cs                    # Base class with setup/teardown
├── Helpers/
│   ├── ElementLocators.cs               # Reusable element locators
│   ├── WaitHelpers.cs                   # Wait strategies
│   └── TestDataHelpers.cs               # Test data generation
├── E2E/
│   ├── NavigationFlowE2ETests.cs        # Navigation workflows
│   ├── DownloadFlowE2ETests.cs          # Download workflows
│   ├── SettingsE2ETests.cs              # Settings workflow
│   ├── ErrorRecoveryE2ETests.cs         # Error recovery
│   └── AdvancedWorkflowE2ETests.cs      # Complex multi-step workflows
└── Platform/
    ├── WindowsSpecificTests.cs          # Windows-only features
    ├── MacOSSpecificTests.cs            # macOS-only features
    └── LinuxSpecificTests.cs            # Linux-only features
```

#### Dependencies (.csproj)
```xml
<ItemGroup>
  <PackageReference Include="Appium.WebDriver" Version="5.0.0-rc.1" />
  <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.12.0" />
  <PackageReference Include="xunit" Version="2.9.2" />
  <PackageReference Include="xunit.runner.visualstudio" Version="2.8.2" />
  <PackageReference Include="FluentAssertions" Version="6.12.2" />
</ItemGroup>
```

#### A. Download Flow E2E Tests (Critical)
**File**: `tests/MakeItOffline.Appium.Tests/E2E/DownloadFlowE2ETests.cs`

```csharp
using Appium.Net.Driver;
using OpenQA.Selenium.Appium;
using Xunit;
using FluentAssertions;

public class DownloadFlowE2ETests : AppiumTestBase
{
    [Fact]
    public async Task UC_ADV_001_CompleteDownloadWorkflow_E2E()
    {
        // This test runs the complete download workflow with real yt-dlp
        // Use Case: UC-ADV-001

        // Step 1: Launch application
        var mainWindow = WaitForMainWindow();
        mainWindow.Should().NotBeNull();

        // Step 2: Click "Add Download" button
        var addButton = mainWindow.FindElement(
            MobileBy.AccessibilityId("AddDownloadButton"));
        addButton.Click();

        // Step 3: Wait for Add Download dialog
        var dialog = WaitForElement(MobileBy.AccessibilityId("AddDownloadDialog"),
            timeout: TimeSpan.FromSeconds(5));

        // Step 4: Enter test URL (short video)
        var urlTextBox = dialog.FindElement(
            MobileBy.AccessibilityId("UrlTextBox"));
        urlTextBox.SendKeys("https://www.youtube.com/watch?v=jNQXAC9IVRw"); // "Me at the zoo" - first YouTube video, 18 seconds

        // Step 5: Click "Add" button
        var confirmButton = dialog.FindElement(
            MobileBy.AccessibilityId("AddButton"));
        confirmButton.Click();

        // Step 6: Verify dialog closes
        WaitForElementToDisappear(MobileBy.AccessibilityId("AddDownloadDialog"));

        // Step 7: Verify download appears in queue
        var downloadList = mainWindow.FindElement(
            MobileBy.AccessibilityId("DownloadListView"));
        var downloadItem = WaitForElement(
            MobileBy.XPath("//ListViewItem[contains(@Name, 'Me at the zoo')]"),
            timeout: TimeSpan.FromSeconds(10));
        downloadItem.Should().NotBeNull();

        // Step 8: Verify status changes: Queued → Downloading → Complete
        // Wait for "Downloading" status
        await WaitForDownloadStatus(downloadItem, "Downloading",
            timeout: TimeSpan.FromSeconds(30));

        // Step 9: Monitor progress bar
        var progressBar = downloadItem.FindElement(
            MobileBy.AccessibilityId("ProgressBar"));

        // Wait for progress to reach 100%
        await WaitForCondition(
            () => double.Parse(progressBar.GetAttribute("Value")) >= 100.0,
            timeout: TimeSpan.FromMinutes(2), // Max 2 minutes for short video
            errorMessage: "Download did not complete within 2 minutes");

        // Step 10: Verify "Complete" status
        await WaitForDownloadStatus(downloadItem, "Complete",
            timeout: TimeSpan.FromSeconds(10));

        // Step 11: Navigate to Library
        var libraryButton = mainWindow.FindElement(
            MobileBy.AccessibilityId("LibraryButton"));
        libraryButton.Click();

        // Step 12: Verify video appears in library
        var libraryView = WaitForElement(
            MobileBy.AccessibilityId("LibraryView"),
            timeout: TimeSpan.FromSeconds(5));

        var libraryItem = libraryView.FindElement(
            MobileBy.XPath("//ListViewItem[contains(@Name, 'Me at the zoo')]"));
        libraryItem.Should().NotBeNull("downloaded video should appear in library");

        // Step 13: Verify file exists on disk
        var settings = await LoadSettings();
        var expectedPath = Path.Combine(settings.DownloadFolder,
            "Me at the zoo [jNQXAC9IVRw].mp4");
        File.Exists(expectedPath).Should().BeTrue(
            "downloaded video file should exist on disk");
    }

    [Fact]
    public async Task UC_DL_009_ReorderQueue_DragDrop_E2E()
    {
        // This test validates drag-and-drop queue reordering
        // Use Case: UC-DL-009

        // Setup: Add 5 downloads in Queued state
        await AddTestDownload("Video 1", priority: "Normal");
        await AddTestDownload("Video 2", priority: "Normal");
        await AddTestDownload("Video 3", priority: "Normal");
        await AddTestDownload("Video 4", priority: "Normal");
        await AddTestDownload("Video 5", priority: "Normal");

        // Get download list
        var downloadList = Driver.FindElement(
            MobileBy.AccessibilityId("DownloadListView"));

        // Get items
        var items = downloadList.FindElements(MobileBy.ClassName("ListViewItem"));
        items.Should().HaveCount(5);

        // Verify initial order
        items[0].GetAttribute("Name").Should().Contain("Video 1");
        items[4].GetAttribute("Name").Should().Contain("Video 5");

        // Drag Video 5 to position 1
        PerformDragAndDrop(items[4], items[0]);

        // Wait for reorder animation
        await Task.Delay(500);

        // Verify new order
        items = downloadList.FindElements(MobileBy.ClassName("ListViewItem"));
        items[0].GetAttribute("Name").Should().Contain("Video 5");
        items[1].GetAttribute("Name").Should().Contain("Video 1");
    }

    [Fact]
    public async Task UC_DL_006_BatchAddUrls_E2E()
    {
        // Test batch URL addition
        // Use Case: UC-DL-006

        // Click "Add Multiple URLs"
        var addMultipleButton = Driver.FindElement(
            MobileBy.AccessibilityId("AddMultipleUrlsButton"));
        addMultipleButton.Click();

        // Wait for dialog
        var dialog = WaitForElement(
            MobileBy.AccessibilityId("AddMultipleUrlsDialog"));

        // Enter multiple URLs (one per line)
        var textBox = dialog.FindElement(
            MobileBy.AccessibilityId("UrlsTextBox"));
        textBox.SendKeys(
            "https://www.youtube.com/watch?v=url1\n" +
            "https://www.youtube.com/watch?v=url2\n" +
            "https://www.youtube.com/watch?v=url3");

        // Click "Add All"
        var addButton = dialog.FindElement(
            MobileBy.AccessibilityId("AddAllButton"));
        addButton.Click();

        // Verify 3 downloads added
        var downloadList = Driver.FindElement(
            MobileBy.AccessibilityId("DownloadListView"));

        await WaitForCondition(
            () => downloadList.FindElements(MobileBy.ClassName("ListViewItem")).Count == 3,
            timeout: TimeSpan.FromSeconds(10),
            errorMessage: "Expected 3 downloads to be added");
    }
}
```

#### B. Advanced Workflow E2E Tests (Critical)
**File**: `tests/MakeItOffline.Appium.Tests/E2E/AdvancedWorkflowE2ETests.cs`

```csharp
public class AdvancedWorkflowE2ETests : AppiumTestBase
{
    [Fact]
    public async Task UC_ADV_002_BatchDownloadWithQueueManagement_E2E()
    {
        // Test complete batch download workflow
        // Use Case: UC-ADV-002

        // Add 20 URLs
        // Prioritize 5 high priority
        // Start downloads
        // Monitor progress
        // Verify completion
    }

    [Fact]
    public async Task UC_ADV_003_ChannelSubscriptionWithAutoDownload_E2E()
    {
        // Test channel subscription workflow
        // Use Case: UC-ADV-003

        // Add subscription
        // Fetch channel videos
        // Auto-download new videos
        // Verify downloads
    }

    [Fact]
    public async Task UC_ADV_005_TartubeImportWorkflow_E2E()
    {
        // Test Tartube import wizard
        // Use Case: UC-ADV-005

        // Open import wizard
        // Select Tartube database
        // Review import data
        // Confirm import
        // Verify migration
    }
}
```

#### C. Error Recovery E2E Tests
**File**: `tests/MakeItOffline.Appium.Tests/E2E/ErrorRecoveryE2ETests.cs`

```csharp
public class ErrorRecoveryE2ETests : AppiumTestBase
{
    [Fact]
    public async Task UC_ERR_001_NetworkError_Recovery_E2E()
    {
        // Simulate network failure during download
        // Verify error dialog
        // Click retry
        // Verify successful recovery
    }

    [Fact]
    public async Task UC_ERR_004_MissingYtDlp_Download_E2E()
    {
        // Start app without yt-dlp installed
        // Attempt download
        // Verify error dialog with download link
        // (Don't actually download yt-dlp in test)
    }
}
```

---

## 7. Appium Implementation Plan

### Phase 1: Setup Appium Infrastructure (Week 1)

#### A. Create Appium Test Project
```bash
# Create new test project
dotnet new xunit -n MakeItOffline.Appium.Tests -o tests/MakeItOffline.Appium.Tests

# Add dependencies
cd tests/MakeItOffline.Appium.Tests
dotnet add package Appium.WebDriver --version 5.0.0-rc.1
dotnet add package FluentAssertions --version 6.12.2
```

#### B. Create Base Test Class
**File**: `tests/MakeItOffline.Appium.Tests/AppiumTestBase.cs`

```csharp
using Appium.Net.Driver;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Windows;

public abstract class AppiumTestBase : IDisposable
{
    protected WindowsDriver Driver { get; private set; }

    protected AppiumTestBase()
    {
        // Initialize Appium driver (based on Avalonia's approach)
        var options = new AppiumOptions();
        options.AddAdditionalAppiumOption("app", GetAppPath());
        options.AddAdditionalAppiumOption("deviceName", "WindowsPC");
        options.AddAdditionalAppiumOption("platformName", "Windows");

        // Use WinAppDriver for Windows
        Driver = new WindowsDriver(
            new Uri("http://127.0.0.1:4723"),
            options,
            TimeSpan.FromSeconds(60));

        Driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(5);
    }

    protected string GetAppPath()
    {
        // Path to built application
        var solutionDir = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "../../../../.."));
        return Path.Combine(solutionDir,
            "src/MakeItOffline/bin/Debug/net9.0/MakeItOffline.Avalonia.exe");
    }

    protected AppiumElement WaitForElement(By locator, TimeSpan? timeout = null)
    {
        // Implement explicit wait with retry
        var wait = new WebDriverWait(Driver, timeout ?? TimeSpan.FromSeconds(10));
        return wait.Until(driver =>
        {
            try
            {
                var element = driver.FindElement(locator);
                return element.Displayed ? element : null;
            }
            catch
            {
                return null;
            }
        });
    }

    public void Dispose()
    {
        Driver?.Quit();
        Driver?.Dispose();
    }
}
```

#### C. Add AutomationProperties to XAML
Update all XAML views to add `AutomationProperties.AutomationId`:

```xml
<!-- Before -->
<Button Content="Add Download" Command="{Binding ShowAddDownloadDialogCommand}" />

<!-- After -->
<Button Content="Add Download"
        Command="{Binding ShowAddDownloadDialogCommand}"
        AutomationProperties.AutomationId="AddDownloadButton"
        AutomationProperties.Name="Add Download" />
```

**Files to Update**:
- src/MakeItOffline/Views/MainWindow.axaml
- src/MakeItOffline/Views/SettingsWindow.axaml
- src/MakeItOffline/Views/LibraryView.axaml (future)
- All dialog controls

### Phase 2: Write Critical E2E Tests (Week 2-3)

#### Priority 1: Download Flow Tests
1. ✅ Complete download workflow (UC-ADV-001)
2. ✅ Batch download (UC-DL-006)
3. ✅ Drag-drop reorder (UC-DL-009)
4. ✅ Retry failed download (UC-DL-004)

#### Priority 2: Workflow Tests
1. ✅ Channel subscription workflow (UC-ADV-003)
2. ✅ Tartube import workflow (UC-ADV-005)

#### Priority 3: Error Recovery
1. ✅ Network error recovery (UC-ERR-001)
2. ✅ Missing dependency error (UC-ERR-004)

### Phase 3: CI/CD Integration (Week 4)

#### A. Setup WinAppDriver in CI
**File**: `.github/workflows/appium-tests.yml`

```yaml
name: Appium E2E Tests

on:
  push:
    branches: [ main, develop ]
  pull_request:
    branches: [ main ]
  schedule:
    - cron: '0 2 * * *'  # Run nightly at 2 AM

jobs:
  appium-tests-windows:
    runs-on: windows-latest
    steps:
      - uses: actions/checkout@v4

      - name: Setup .NET
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '9.0.x'

      - name: Install WinAppDriver
        run: |
          choco install winappdriver
          Start-Process -FilePath "C:\Program Files (x86)\Windows Application Driver\WinAppDriver.exe" -ArgumentList "4723"

      - name: Build application
        run: dotnet build -c Release

      - name: Run Appium tests
        run: dotnet test tests/MakeItOffline.Appium.Tests/ --logger "trx;LogFileName=appium-results.trx"

      - name: Upload test results
        if: always()
        uses: actions/upload-artifact@v4
        with:
          name: appium-test-results
          path: '**/appium-results.trx'
```

#### B. Run Strategy
- **Local development**: Run manually (slow tests)
- **PR validation**: Run only critical tests (5-10 tests)
- **Nightly builds**: Run full E2E suite
- **Release builds**: Run full E2E suite + platform-specific tests

---

## 8. Implementation Roadmap

### Sprint 1: Expand Headless Test Coverage (2 weeks)

**Goal**: Add 50+ new headless tests to cover use case gaps

#### Week 1: Core Functionality Tests
- ✅ Create `QueueManagementTests.cs` (10 tests)
- ✅ Create `DialogInteractionTests.cs` (12 tests)
- ✅ Create `SettingsUITests.cs` (8 tests)
- ✅ Enhance `ButtonClickTests.cs` (add 10 tests)

#### Week 2: Error Handling & Workflows
- ✅ Create `ErrorHandlingTests.cs` (12 tests)
- ✅ Create `WorkflowTests.cs` (6 tests)
- ✅ Create `SearchFunctionalityTests.cs` (5 tests)
- ✅ Fix 8 failing snapshot tests

**Deliverable**: 60+ new tests, 200+ total tests, 80%+ coverage

---

### Sprint 2: Appium Infrastructure Setup (2 weeks)

**Goal**: Create Appium test project and infrastructure

#### Week 3: Project Setup
- ✅ Create Appium test project
- ✅ Add dependencies (Appium.WebDriver, FluentAssertions)
- ✅ Create `AppiumTestBase.cs`
- ✅ Create helper classes (ElementLocators, WaitHelpers)
- ✅ Add AutomationProperties to all XAML views

#### Week 4: First E2E Test
- ✅ Write first complete E2E test (UC-ADV-001)
- ✅ Validate test runs locally with WinAppDriver
- ✅ Document setup process
- ✅ Create CI/CD pipeline configuration

**Deliverable**: Working Appium infrastructure + 1 E2E test

---

### Sprint 3: Critical E2E Tests (2 weeks)

**Goal**: Implement 10-15 critical E2E tests

#### Week 5: Download Flow Tests
- ✅ Complete download workflow (UC-ADV-001) ✓ Already done
- ✅ Batch download (UC-DL-006)
- ✅ Drag-drop reorder (UC-DL-009)
- ✅ Retry failed download (UC-DL-004)

#### Week 6: Workflow & Error Tests
- ✅ Channel subscription workflow (UC-ADV-003)
- ✅ Tartube import workflow (UC-ADV-005)
- ✅ Network error recovery (UC-ERR-001)
- ✅ Missing dependency error (UC-ERR-004)

**Deliverable**: 8-10 E2E tests covering critical user flows

---

### Sprint 4: CI/CD Integration & Polish (1 week)

**Goal**: Integrate tests into CI/CD pipeline

#### Week 7: CI/CD Setup
- ✅ Setup WinAppDriver in GitHub Actions
- ✅ Configure test execution strategy (PR vs nightly)
- ✅ Add test result reporting
- ✅ Document testing workflows for contributors
- ✅ Fix any flaky tests
- ✅ Optimize test execution time

**Deliverable**: Fully automated test pipeline

---

## 9. Success Metrics

### Test Coverage Goals

| Metric | Current | Target | Status |
|--------|---------|--------|--------|
| Total Tests | 153 | 250+ | 🟡 In Progress |
| Passing Tests | 145 (94.8%) | 240+ (96%) | 🟢 On Track |
| Headless Tests | 145 | 230+ | 🟡 Need 85 more |
| Appium E2E Tests | 0 | 10-15 | 🔴 Not Started |
| Use Case Coverage | ~40% | 90%+ | 🟡 In Progress |
| Code Coverage | Unknown | 80%+ | 🟡 Need measurement |

### Use Case Coverage by Category

| Category | Use Cases | Current Coverage | Target Coverage |
|----------|-----------|------------------|-----------------|
| Navigation | 10 | 80% | 100% |
| Download Mgmt | 15 | 40% | 95% |
| Settings | 13 | 70% | 95% |
| Dialogs | 12 | 30% | 90% |
| Error Scenarios | 12 | 20% | 90% |
| Workflows | 6 | 10% | 100% |

### Performance Targets

| Metric | Target | Test |
|--------|--------|------|
| Startup Time | < 2s | StartupPerformanceTests |
| Search Query | < 500ms (10k videos) | SearchFunctionalityTests (new) |
| View Navigation | < 100ms | Performance tests |
| Test Execution (Headless) | < 2 minutes | CI/CD pipeline |
| Test Execution (E2E) | < 15 minutes | Nightly builds |

### Quality Gates

✅ **Pre-Merge Requirements**:
- All headless tests pass (230+ tests)
- Code coverage > 80%
- No new accessibility violations
- Performance tests pass

✅ **Pre-Release Requirements**:
- All tests pass (headless + E2E)
- All use cases validated
- No critical bugs
- Performance targets met

---

## Summary

### What to Keep
- ✅ All 145 passing headless tests
- ✅ Current test infrastructure (helpers, fixtures)
- ✅ Performance testing approach
- ✅ Accessibility testing coverage

### What to Modify
- 🔧 Enhance snapshot tests (fix 8 failures, add more scenarios)
- 🔧 Expand ButtonClickTests with batch operations
- 🔧 Add visual validation to MainWindowTests
- 🔧 Expand ComprehensiveIntegrationTests with workflows

### What to Add

**Headless Tests** (Priority: High, Quantity: 85+ tests)
- QueueManagementTests (10 tests)
- ErrorHandlingTests (12 tests)
- DialogInteractionTests (12 tests)
- SettingsUITests (8 tests)
- SearchFunctionalityTests (5 tests)
- WorkflowTests (6 tests)
- Enhanced snapshot tests (20+ tests)
- Enhanced interaction tests (12+ tests)

**Appium E2E Tests** (Priority: Medium, Quantity: 10-15 tests)
- DownloadFlowE2ETests (4 tests)
- AdvancedWorkflowE2ETests (3 tests)
- ErrorRecoveryE2ETests (2 tests)
- NavigationFlowE2ETests (2 tests)
- SettingsE2ETests (1 test)

### Implementation Timeline

**Total Duration**: 7 weeks

- Sprint 1 (2 weeks): Add 85+ headless tests → 230+ total tests
- Sprint 2 (2 weeks): Setup Appium infrastructure + first E2E test
- Sprint 3 (2 weeks): Implement 10-15 critical E2E tests
- Sprint 4 (1 week): CI/CD integration & polish

### Expected Outcome

- ✅ **250+ total tests** (230 headless, 10-15 E2E)
- ✅ **90%+ use case coverage** (68 use cases covered)
- ✅ **80%+ code coverage** (measured via dotnet test with coverage)
- ✅ **96%+ pass rate** (240/250 passing)
- ✅ **Fast feedback loop** (headless tests run in < 2 minutes)
- ✅ **Comprehensive E2E validation** (critical flows tested with real app)
- ✅ **Production-ready quality** (meets CLAUDE.md's 80% coverage goal)

This plan provides a **pragmatic, phased approach** to achieving comprehensive UI test coverage while maintaining development velocity and code quality standards.
