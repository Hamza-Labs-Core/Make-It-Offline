# Changelog

All notable changes to Make-It-Offline will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added
- GitHub labels for issue/PR categorization (phase, priority, area, status)
- GitHub milestones for version tracking (v0.1.0-alpha through v2.0.0)
- Comprehensive versioning documentation (VERSIONING.md)
- Version bump automation scripts (bump-version.ps1, bump-version.sh)
- This CHANGELOG file

### Changed
- Improved release workflow documentation

## [0.1.0-alpha] - In Progress

### Added
- **Video Library Browser** (#12)
  - Virtualized list with VirtualizingStackPanel for 100k+ videos
  - Paged loading (50 items per page) at database level
  - Multi-field search with 300ms debouncing
  - Sort options: date, title, size, duration, uploader, channel
  - Status filtering (All, Complete, Downloading, Failed)
  - Video actions: Play, Open Folder, Delete, Re-download
  - Lazy-loaded thumbnails with AsyncImageLoader
  - Comprehensive unit tests (18 tests, 100% coverage)

- **Database Layer** (#10)
  - Entity Framework Core 9.0.9 + SQLite
  - Complete schema: Videos, Channels, Playlists, Tags, DownloadHistory
  - Many-to-many relationships with join tables
  - Indexes on frequently queried columns
  - Repository pattern for data access
  - Migrations support

- **Download Engine**
  - YoutubeDLSharp 1.1.2 integration (yt-dlp wrapper)
  - Queue management with SemaphoreSlim throttling
  - Concurrent download support (configurable limit)
  - Real-time progress tracking
  - Database persistence for download state
  - Cancel and retry operations

- **UI Components**
  - Main window with sidebar navigation
  - Downloads view with real-time progress
  - Library view with search and filtering
  - Settings page with JSON persistence
  - Add Download dialog with URL validation
  - Dark theme design (Penpot mockups)

- **Testing Infrastructure**
  - xUnit test framework
  - FluentAssertions for readable assertions
  - Moq for mocking dependencies
  - In-memory SQLite for database tests
  - 140 total tests with 78% code coverage

- **CI/CD Pipelines**
  - GitHub Actions for automated builds
  - Multi-platform builds (Windows, Linux, macOS Intel/ARM)
  - Automated testing on PR
  - Code coverage reporting with Codecov
  - Release automation with artifact publishing

- **Documentation**
  - Comprehensive ROADMAP.md with 6 phases
  - Feature analysis (FEATURES.md)
  - Priority features (PRIORITIES.md)
  - Executive summary
  - Quick start guide
  - Claude Code instructions (CLAUDE.md)
  - Implementation issues for all phases

### Changed
- MainWindow navigation now uses ContentControl with DataTemplates
- Improved download service with repository pattern
- Enhanced error handling and logging

### Fixed
- Namespace conflicts between DownloadStatus enums
- Code formatting (whitespace issues)
- Test failures due to missing IVideoRepository parameter

### Technical Details
- **Framework**: .NET 9.0
- **UI**: Avalonia 11.3.6 (Cross-platform XAML)
- **MVVM**: CommunityToolkit.Mvvm 8.4.0
- **Database**: EF Core 9.0.9 + SQLite
- **Download**: YoutubeDLSharp 1.1.2
- **Testing**: xUnit + FluentAssertions + Moq

## [0.0.1] - 2024-12-XX - Initial Setup

### Added
- Project initialization
- Technology stack selection (Avalonia + C# .NET 9)
- Basic project structure
- Development environment setup
- Git repository and version control

---

## Version History

- **[0.1.0-alpha]** - Phase 1: Foundation (In Progress)
  - Core architecture and basic functionality
  - Alpha version with video download and library browsing

- **[0.2.0-beta]** - Phase 2: Essential Features (Planned)
  - Content organization (folders, tags)
  - Playlist and channel subscriptions
  - Media player integration
  - Beta version for early adopters

- **[0.3.0]** - Phase 3: Advanced Features (Planned)
  - Scheduled downloads and smart rules
  - Batch operations
  - Advanced search and filtering
  - Format conversion

- **[1.0.0]** - Phase 4: Modern Enhancements (Planned)
  - First stable release
  - Mobile apps (React Native/Flutter)
  - Cloud synchronization
  - Web interface
  - Performance optimization

- **[2.0.0]** - Phase 5-6: Ecosystem & Innovations (Future)
  - Plugin system
  - API for third-party integrations
  - Media server integration
  - AI-powered features

---

## Categories

### Added
New features and capabilities added to the application.

### Changed
Changes to existing functionality - backwards compatible improvements.

### Deprecated
Features that will be removed in future versions - use alternatives.

### Removed
Features that have been removed - breaking changes.

### Fixed
Bug fixes and corrections.

### Security
Security vulnerability fixes and improvements.

### Performance
Performance improvements and optimizations.

---

## Links

- [GitHub Repository](https://github.com/meywd/Make-It-Offline)
- [Issue Tracker](https://github.com/meywd/Make-It-Offline/issues)
- [Pull Requests](https://github.com/meywd/Make-It-Offline/pulls)
- [Releases](https://github.com/meywd/Make-It-Offline/releases)
- [Milestones](https://github.com/meywd/Make-It-Offline/milestones)

---

**Last Updated**: 2025-10-10
**Current Version**: 0.1.0-alpha (In Development)
**Next Release**: 0.1.0-alpha (Phase 1 MVP)
