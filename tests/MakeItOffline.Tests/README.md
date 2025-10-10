# MakeItOffline.Tests

This directory contains unit tests for the Make-It-Offline application.

## Test Structure

- **Services/** - Tests for service layer components
  - `SettingsServiceTests.cs` - Tests for settings persistence and management
  - `DownloadServiceTests.cs` - Tests for video download functionality

- **ViewModels/** - Tests for MVVM ViewModels
  - `MainWindowViewModelTests.cs` - Tests for main window commands and state management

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

Current coverage: **38.36%** (target: 80%)

Coverage by component:
- **SettingsService**: ~90% (excellent coverage)
- **DownloadService**: ~55% (good coverage, limited by external dependencies)
- **MainWindowViewModel**: ~70% (good coverage)

## Test Philosophy

Tests follow these principles:
- **Isolation**: Each test is independent and uses test-specific data
- **AAA Pattern**: Arrange, Act, Assert structure
- **Descriptive Names**: Test names clearly describe what is being tested
- **No External Dependencies**: External services (yt-dlp, file system) are mocked or isolated

## Dependencies

- **xUnit**: Test framework
- **FluentAssertions**: Assertion library for readable test assertions
- **Moq**: Mocking framework (for future use)
- **coverlet.collector**: Code coverage tool

## Notes

- Tests use temporary directories to avoid interfering with actual user settings
- DownloadService tests use invalid URLs to test error handling without making real downloads
- MainWindowViewModel tests wait for async initialization to complete before testing
