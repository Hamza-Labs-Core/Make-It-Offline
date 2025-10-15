# Testing Documentation

**Project**: Make-It-Offline
**Version**: 0.1.0-alpha
**Last Updated**: 2025-10-15

## Overview

This directory contains comprehensive testing documentation for the Make-It-Offline project, including use cases, test coverage analysis, research, and implementation plans.

## Document Index

### 1. [Use Cases](../use-cases/README.md)
**Location**: `docs/use-cases/`
**Purpose**: Complete documentation of all user interactions and workflows

**Contents**:
- 68 detailed use cases covering all features
- Organized into 6 categories (Navigation, Downloads, Settings, Dialogs, Errors, Workflows)
- Each use case includes: preconditions, steps, expected behavior, success criteria

**Quick Links**:
- [Navigation Flows](../use-cases/01-navigation-flows.md) - 10 use cases
- [Download Management](../use-cases/02-download-management.md) - 15 use cases
- [Settings Management](../use-cases/03-settings-management.md) - 13 use cases
- [Dialog Interactions](../use-cases/04-dialog-interactions.md) - 12 use cases
- [Error Scenarios](../use-cases/05-error-scenarios.md) - 12 use cases
- [Advanced Workflows](../use-cases/06-advanced-workflows.md) - 6 use cases

---

### 2. [Appium Research](appium-research.md)
**Purpose**: Research on Avalonia's Appium integration testing capabilities

**Key Findings**:
- **Recommendation**: Use headless testing as primary approach (90%)
- **Appium limitations**: Unstable on desktop, WinAppDriver abandoned, platform-specific quirks
- **Best use case**: Critical E2E tests only (10%), platform-specific features

**Contents**:
- Avalonia Appium architecture and setup
- Element location strategies (AutomationProperties)
- Interaction patterns (click, type, drag-drop)
- Comparison: Appium vs Headless testing
- Complete code examples for both approaches

---

### 3. [Current Test Coverage Analysis](current-test-coverage-analysis.md)
**Purpose**: Comprehensive analysis of existing test suite

**Key Metrics**:
- **Total tests**: 153 (145 passing, 94.8% success rate)
- **Test types**: Unit UI tests, integration tests, interactions, performance, accessibility, snapshots
- **Coverage**: ~40% of use cases currently covered

**Contents**:
- Detailed breakdown by test category
- Feature coverage table (82 scenarios analyzed)
- Test strengths and gaps identified
- Recommendations for improvement

---

### 4. [Test Implementation Plan](test-implementation-plan.md) ⭐
**Purpose**: Comprehensive plan for achieving 90%+ use case coverage

**Strategy**: Hybrid Testing (90% Headless + 10% Appium E2E)

**Roadmap** (7 weeks):
- **Sprint 1** (2 weeks): Add 85+ headless tests → 230+ total
- **Sprint 2** (2 weeks): Setup Appium infrastructure
- **Sprint 3** (2 weeks): Implement 10-15 critical E2E tests
- **Sprint 4** (1 week): CI/CD integration

**Expected Outcome**:
- 250+ total tests (230 headless, 10-15 E2E)
- 90%+ use case coverage
- 80%+ code coverage
- Production-ready quality

**Contents**:
- Detailed test-by-test plan
- What to keep, modify, and add
- Complete Appium implementation guide
- Success metrics and quality gates

---

## Quick Start Guide

### For Developers

#### Running Existing Tests
```bash
# Run all headless tests (fast, < 2 minutes)
dotnet test tests/MakeItOffline.UI.Tests/

# Run specific test category
dotnet test tests/MakeItOffline.UI.Tests/ --filter "FullyQualifiedName~Performance"

# Run with coverage
dotnet test tests/MakeItOffline.UI.Tests/ /p:CollectCoverage=true
```

#### Writing New Tests
1. **Read the use case** in `docs/use-cases/`
2. **Check coverage analysis** to see what's missing
3. **Follow the implementation plan** for guidance
4. **Use existing tests as templates**

**Example**: Adding a new queue management test
```csharp
// File: tests/MakeItOffline.UI.Tests/QueueManagement/QueueManagementTests.cs
public class QueueManagementTests : AvaloniaTestBase
{
    [AvaloniaFact]
    public void BatchAddUrls_ShouldAddMultipleToQueue()
    {
        // Reference: UC-DL-006 in 02-download-management.md

        // Arrange
        var viewModel = new MainWindowViewModel();
        var urls = new[] { "url1", "url2", "url3" };

        // Act
        RunOnUIThread(() => viewModel.BatchAddUrls(urls));
        WaitForIdle();

        // Assert
        viewModel.DownloadItems.Should().HaveCount(3);
    }
}
```

---

### For QA Testers

#### Manual Testing
1. Open relevant use case document (e.g., `docs/use-cases/02-download-management.md`)
2. Find the use case to test (e.g., UC-DL-001: Add Single Download)
3. Follow the step-by-step instructions
4. Verify expected UI changes and success criteria

#### Automated Testing
All tests run automatically in CI/CD:
- **PR validation**: Headless tests only (< 2 minutes)
- **Nightly builds**: Full test suite including E2E (< 20 minutes)
- **Release builds**: Complete validation

---

## Testing Philosophy

### Test Pyramid Strategy

```
          /\
         /  \  E2E Tests (10%)
        /────\  10-15 Appium tests
       /      \  Critical user flows
      /  INTE  \  Integration Tests (20%)
     /──────────\  ~50 tests
    /    UNIT    \  Multi-component workflows
   /──────────────\  Unit Tests (70%)
  /                \  ~180 tests
 /────────────────────\  Fast, isolated, reliable
```

### Guiding Principles

1. **Fast Feedback**: Headless tests run in seconds (TDD-friendly)
2. **Comprehensive Coverage**: 90%+ use case coverage via headless tests
3. **E2E Validation**: Critical flows validated with real app (Appium)
4. **Cross-Platform**: Tests run on Windows, macOS, Linux
5. **CI/CD Integration**: Automated testing on every commit
6. **Maintainability**: Clear, readable tests that serve as documentation

---

## Testing Best Practices

### Writing Headless Tests

✅ **DO**:
- Use `AvaloniaTestBase` for UI thread management
- Test via ViewModels and commands (fast, reliable)
- Use `WaitForIdle()` after UI operations
- Follow Arrange-Act-Assert pattern
- Add descriptive test names and comments

❌ **DON'T**:
- Try to test actual rendering (use snapshots or Appium)
- Use `Thread.Sleep()` (use `WaitForIdle()` instead)
- Test implementation details (test behavior)
- Create flaky tests with race conditions

**Example**:
```csharp
[AvaloniaFact]
public void AddDownload_WithValidUrl_ShouldAddToQueue()
{
    // Arrange
    var viewModel = new MainWindowViewModel();
    var initialCount = viewModel.DownloadItems.Count;

    // Act
    RunOnUIThread(() =>
    {
        viewModel.NewDownloadUrl = "https://youtube.com/watch?v=test";
        viewModel.AddDownloadCommand.Execute(null);
    });
    WaitForIdle();

    // Assert
    viewModel.DownloadItems.Should().HaveCount(initialCount + 1);
    viewModel.DownloadItems.Last().Url.Should().Be("https://youtube.com/watch?v=test");
}
```

### Writing Appium E2E Tests

✅ **DO**:
- Use `AutomationProperties.AutomationId` in XAML
- Implement explicit waits (avoid implicit waits)
- Test complete user workflows (end-to-end)
- Clean up test data after each test
- Use descriptive element locators

❌ **DON'T**:
- Test every scenario with Appium (slow, use headless instead)
- Use brittle XPath locators (prefer AutomationId)
- Create interdependent tests (each test should be isolated)
- Run E2E tests on every commit (use nightly builds)

**Example**:
```csharp
[Fact]
public async Task CompleteDownloadWorkflow_E2E()
{
    // This test runs the complete workflow with real yt-dlp

    // Step 1: Click "Add Download"
    var addButton = Driver.FindElement(
        MobileBy.AccessibilityId("AddDownloadButton"));
    addButton.Click();

    // Step 2: Wait for dialog
    var dialog = WaitForElement(
        MobileBy.AccessibilityId("AddDownloadDialog"),
        timeout: TimeSpan.FromSeconds(5));

    // Step 3: Enter URL and confirm
    var urlTextBox = dialog.FindElement(
        MobileBy.AccessibilityId("UrlTextBox"));
    urlTextBox.SendKeys("https://youtube.com/watch?v=test");

    var confirmButton = dialog.FindElement(
        MobileBy.AccessibilityId("AddButton"));
    confirmButton.Click();

    // Step 4: Verify download completes
    await WaitForDownloadComplete(timeout: TimeSpan.FromMinutes(2));
}
```

---

## Test Coverage Dashboard

### Current Status (as of 2025-10-15)

| Category | Tests | Passing | Coverage | Target |
|----------|-------|---------|----------|--------|
| Unit UI Tests | 18 | 18 | Good | ✅ |
| Integration Tests | 21 | 21 | Good | ✅ |
| Interaction Tests | 24 | 24 | Partial | 🟡 |
| Performance Tests | 15 | 15 | Excellent | ✅ |
| Accessibility Tests | 16 | 16 | Good | ✅ |
| Visual Regression | 8 | 0 | Limited | 🔴 |
| E2E Tests (Appium) | 0 | 0 | None | 🔴 |
| **TOTAL** | **153** | **145** | **~40%** | **🟡** |

### Target Status (after implementation plan)

| Category | Tests | Coverage | Status |
|----------|-------|----------|--------|
| Unit UI Tests | 30+ | Excellent | 🎯 |
| Integration Tests | 40+ | Excellent | 🎯 |
| Interaction Tests | 50+ | Excellent | 🎯 |
| Performance Tests | 20+ | Excellent | 🎯 |
| Accessibility Tests | 25+ | Excellent | 🎯 |
| Visual Regression | 30+ | Good | 🎯 |
| E2E Tests (Appium) | 10-15 | Critical Flows | 🎯 |
| **TOTAL** | **250+** | **90%+** | **✅** |

---

## Contributing

### Adding New Tests

1. **Identify the use case** from `docs/use-cases/`
2. **Check the implementation plan** for guidance
3. **Write the test** following best practices
4. **Run locally** to verify it passes
5. **Update coverage** in this README

### Reporting Test Issues

- **Flaky tests**: Create issue with "test-flaky" label
- **Missing coverage**: Create issue with "test-coverage" label
- **Test failures**: Investigate immediately (blocking)

### Test Review Checklist

Before merging new tests:
- [ ] Test follows naming conventions
- [ ] Test has clear Arrange-Act-Assert structure
- [ ] Test is isolated (no dependencies on other tests)
- [ ] Test has descriptive name and comments
- [ ] Test uses appropriate helpers (AvaloniaTestBase, etc.)
- [ ] Test passes consistently (run 5 times)
- [ ] Coverage increased or maintained
- [ ] Documentation updated if needed

---

## Resources

### Internal Documentation
- [CLAUDE.md](../../CLAUDE.md) - Project guidelines (TDD, 80% coverage goal)
- [ROADMAP.md](../../ROADMAP.md) - Development phases and milestones
- [CONTRIBUTING.md](../../CONTRIBUTING.md) - Contribution guidelines

### External Resources
- [Avalonia Headless Testing](https://docs.avaloniaui.net/docs/concepts/headless/headless-testing) - Official docs
- [Avalonia Appium Tests](https://github.com/AvaloniaUI/Avalonia/tree/master/tests/Avalonia.IntegrationTests.Appium) - Official examples
- [xUnit Documentation](https://xunit.net/docs/getting-started) - Test framework
- [FluentAssertions](https://fluentassertions.com/introduction) - Assertion library

---

## FAQ

### Q: Should I write headless or Appium tests?
**A**: Default to headless tests (90% of cases). Only use Appium for:
- Complete E2E workflows with real dependencies (yt-dlp, FFmpeg)
- Platform-specific features (system tray, native dialogs)
- Visual validation that can't be snapshot-tested
- Drag-and-drop interactions

### Q: How do I run tests locally?
**A**:
```bash
# Headless tests (fast)
dotnet test tests/MakeItOffline.UI.Tests/

# Appium tests (slow, requires WinAppDriver)
# 1. Install WinAppDriver
# 2. Start WinAppDriver: WinAppDriver.exe
# 3. Run tests:
dotnet test tests/MakeItOffline.Appium.Tests/
```

### Q: Why are snapshot tests failing?
**A**: Snapshot tests compare current UI to baseline images. Failures mean:
- UI layout changed (intentional) → Update baselines
- Rendering bug (unintentional) → Fix the bug
- Platform differences → Use platform-specific baselines

### Q: How do I update snapshot baselines?
**A**: Delete old baselines and re-run tests to generate new ones:
```bash
# Delete old baselines
rm -rf tests/MakeItOffline.UI.Tests/**/*.received.png

# Run tests to generate new baselines
dotnet test tests/MakeItOffline.UI.Tests/ --filter "FullyQualifiedName~Snapshot"

# Verify baselines look correct, then:
git add tests/MakeItOffline.UI.Tests/**/*.verified.png
```

### Q: What's the test execution time?
**A**:
- Headless tests: < 2 minutes (fast feedback for TDD)
- Appium E2E tests: 10-15 minutes (run nightly)
- Full suite: ~20 minutes (release validation)

### Q: How do I achieve 80% code coverage?
**A**: Follow the implementation plan:
1. Add 85+ headless tests (Sprint 1)
2. Measure coverage: `dotnet test /p:CollectCoverage=true`
3. Identify gaps with coverage report
4. Add targeted tests for uncovered code
5. Repeat until 80%+ achieved

---

## Status

- ✅ Use cases documented (68 use cases, 100%)
- ✅ Current coverage analyzed (153 tests, 40% use case coverage)
- ✅ Appium research completed
- ✅ Implementation plan created
- 🟡 Test expansion in progress (Sprint 1)
- 🔴 Appium infrastructure not started
- 🔴 E2E tests not started

**Next Steps**:
1. Start Sprint 1: Add 85+ headless tests
2. Fix 8 failing snapshot tests
3. Achieve 230+ total tests with 80%+ coverage

---

**Last Updated**: 2025-10-15
**Maintained By**: Development Team
**Questions?** See [CONTRIBUTING.md](../../CONTRIBUTING.md) or create an issue.
