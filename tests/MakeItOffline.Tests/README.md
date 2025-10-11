# MakeItOffline.Tests

This directory contains unit tests for the Make-It-Offline application.

## Test Structure

- **Services/** - Tests for service layer components
  - `SettingsServiceTests.cs` - Tests for settings persistence and management (9 tests)
  - `DownloadServiceTests.cs` - Tests for video download functionality (16 tests)

- **ViewModels/** - Tests for MVVM ViewModels
  - `MainWindowViewModelTests.cs` - Tests for main window commands and state management (24 tests)

- **Models/** - Tests for data models
  - `AppSettingsTests.cs` - Tests for application settings model (10 tests)
  - `DownloadItemTests.cs` - Tests for download item model (10 tests)

**Total Tests: 69** ✅ All passing

## Running Tests

```bash
# Run all tests
dotnet test

# Run tests with coverage
dotnet test --collect:"XPlat Code Coverage"

# Run specific test class
dotnet test --filter "FullyQualifiedName~SettingsServiceTests"

# Run in verbose mode
dotnet test --verbosity detailed
```

## Code Coverage

**Current coverage: 42.03%**

Coverage by component:
- **AppSettings**: 100% ✅ (complete coverage)
- **DownloadItem**: 100% ✅ (complete coverage)
- **SettingsService**: 93.33% ✅ (excellent coverage)
- **MainWindowViewModel**: 74.52% ✅ (good coverage)
- **DownloadService**: 50%+ (good coverage, limited by external dependencies)

### Why not 80%?

The 80% coverage target is challenging for this codebase because:
1. **UI Code**: ~30% of the codebase is UI code (Views, Windows, App initialization) which requires UI testing frameworks
2. **Program.cs**: Entry point code that initializes the application
3. **ViewLocator**: MVVM infrastructure code
4. **External Dependencies**: Some code depends on external tools (yt-dlp, FFmpeg)

The **business logic** (Services, ViewModels, Models) has excellent coverage:
- All models: 100% coverage
- SettingsService: 93.33% coverage  
- MainWindowViewModel: 74.52% coverage

## Test Philosophy

Tests follow these principles:
- **Isolation**: Each test is independent and uses test-specific data
- **AAA Pattern**: Arrange, Act, Assert structure
- **Descriptive Names**: Test names clearly describe what is being tested
- **No External Dependencies**: External services (yt-dlp, file system) are mocked or isolated
- **Edge Cases**: Tests cover success, failure, and edge case scenarios

## Dependencies

- **xUnit**: Test framework
- **FluentAssertions**: Assertion library for readable test assertions
- **Moq**: Mocking framework (installed, ready for future use)
- **coverlet.collector**: Code coverage tool

## Test Categories

### Unit Tests (Current)
- ✅ Service layer tests
- ✅ ViewModel tests
- ✅ Model tests
- ✅ Error handling tests
- ✅ Edge case tests

### Integration Tests (Future)
- ⏳ Database integration tests
- ⏳ File system integration tests
- ⏳ yt-dlp integration tests (with real URLs)

### UI Tests (Current)
- ✅ Avalonia UI tests (see `MakeItOffline.UI.Tests` project)
- ✅ Window initialization tests
- ✅ Window interaction tests
- ✅ Dialog tests
- ✅ Command execution tests
- ✅ Rendering tests

## Notes

- Tests use temporary directories to avoid interfering with actual user settings
- DownloadService tests use invalid URLs to test error handling without making real downloads
- MainWindowViewModel tests wait for async initialization to complete before testing
- All tests clean up their resources in Dispose() methods
