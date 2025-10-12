# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

**Make-It-Offline** is a modern replacement for [Tartube](https://github.com/axcore/tartube) - a video downloading and management application. The project is in **active development** with a working MVP featuring core download functionality.

### Current Status
- **Phase**: Phase 1 - Foundation (Active Development)
- **Version**: 0.1.0-alpha
- **Technology Stack**: Avalonia + C# .NET 9 ✅ DECIDED

## Project Goals

1. **Performance**: 10x faster startup, 50% less memory usage than Tartube (target: <2s startup, <200MB idle)
2. **Modern UI**: Clean, intuitive interface with dark mode
3. **Cross-Platform**: Desktop (Windows/macOS/Linux) + Mobile (iOS/Android) + Web interface
4. **Feature Parity**: Implement all essential Tartube features (200+ features analyzed)
5. **Cloud Sync**: Multi-device library synchronization

## Architecture

### Technology Stack (Chosen)

**Avalonia + C# .NET 9** - Cross-platform XAML UI framework

**Rationale:**
- Native performance with cross-platform support (Windows, macOS, Linux)
- Modern MVVM architecture with strong typing
- Excellent tooling and IDE support
- Rich ecosystem (.NET libraries, NuGet packages)
- Easy yt-dlp and FFmpeg integration via wrappers

**Core Libraries:**
- **UI**: Avalonia 11.3.6 (XAML-based)
- **MVVM**: CommunityToolkit.Mvvm 8.4.0
- **Download Engine**: YoutubeDLSharp 1.1.2 (yt-dlp wrapper)
- **Media Processing**: FFMpegCore 5.2.0
- **Database**: Entity Framework Core 9.0.9 + SQLite (planned)
- **JSON**: System.Text.Json (for settings)

### Core Components (Implemented)

- **Download Engine**: Wrapper around yt-dlp for video downloading
- **Database**: SQLite (local) or PostgreSQL (cloud) for metadata and library management
- **Media Processing**: FFmpeg integration for format conversion
- **Queue System**: Manage download priorities and concurrent operations
- **Library Manager**: Organize channels, playlists, and individual videos

## Development Phases

### Phase 1: Foundation (Months 1-3) - IN PROGRESS
- [x] Choose technology stack (Avalonia + C# .NET 9)
- [x] Set up development environment (.NET 9, Avalonia 11.3.6)
- [x] Implement yt-dlp wrapper (YoutubeDLSharp)
- [x] Build basic download manager (DownloadService with queue management)
- [x] Create UI with download functionality (Main Window + Settings Window)
- [x] Settings persistence (JSON storage in AppData)
- [ ] Create CI/CD pipeline
- [ ] Design database schema (SQLite + EF Core)
- [ ] Implement video library browser
- [ ] Add unit tests

### Phase 2: Essential Features (Months 4-6)
- Content organization (folders, tags, search)
- Playlist and channel subscriptions
- Media player integration
- Video library browser

### Phase 3: Advanced Features (Months 7-9)
- Scheduled downloads and smart rules
- Batch operations
- Advanced search and filtering
- Format conversion

### Phase 4: Modern Enhancements (Months 10-12)
- Mobile apps (React Native/Flutter)
- Cloud synchronization
- Web interface
- Performance optimization

## Key Design Principles

1. **Performance First**: Every feature should be optimized for speed and low resource usage
2. **Modular Architecture**: Keep components loosely coupled for extensibility
3. **User-Centered Design**: Prioritize ease of use over feature complexity
4. **Test Coverage**: Maintain 80%+ test coverage for all new code
5. **Progressive Disclosure**: Hide advanced features to avoid overwhelming new users

## Important Files and Documentation

- **README.md**: Project overview and quick start
- **ROADMAP.md**: Complete 6-phase development plan with 50+ milestones
- **FEATURES.md**: Analysis of 200+ Tartube features, organized by category
- **PRIORITIES.md**: Top 10 most-requested features based on 500+ user requests
- **CONTRIBUTING.md**: Guidelines for contributors
- **EXECUTIVE-SUMMARY.md**: High-level project summary
- **.github/copilot-instructions.md**: AI assistant role definitions (Architect, Developer, Tester)
- **.github/implementation-issues/**: Detailed implementation issues for each milestone

## Development Workflow

When implementing features:

1. **Research first**: Before writing any code, research and understand the problem thoroughly
   - Review existing documentation (ROADMAP.md, FEATURES.md, PRIORITIES.md)
   - Study how Tartube or similar tools implement the feature
   - Understand edge cases and potential pitfalls
   - Check for existing libraries or solutions

2. **Reference the roadmap**: Check ROADMAP.md for phase/milestone context

3. **Review feature analysis**: Consult FEATURES.md for how Tartube implements similar features

4. **Check priorities**: Verify against PRIORITIES.md to ensure alignment with user needs

5. **Follow architecture guidelines**: Maintain modularity and testability

6. **Write tests first (TDD)**: Test-Driven Development approach
   - Write failing tests that define the expected behavior
   - Implement code to make tests pass
   - Refactor while keeping tests green
   - Maintain 80%+ code coverage

7. **Document decisions**: Update relevant .md files when making architectural choices

## Development Best Practices

### Test-Driven Development (TDD)
- **Always write tests first** before implementing functionality
- Red → Green → Refactor cycle:
  1. Write a failing test (Red)
  2. Write minimal code to pass the test (Green)
  3. Refactor and optimize (while keeping tests green)
- Tests serve as documentation and prevent regressions
- Aim for 80%+ test coverage on all new code

### Comprehensive Logging
- **Log everything** to enable effective debugging and create a feedback loop
- Use structured logging with appropriate levels:
  - `DEBUG`: Detailed diagnostic information
  - `INFO`: General informational messages (downloads, operations)
  - `WARN`: Warning messages (non-critical issues)
  - `ERROR`: Error messages with stack traces
- Include context in logs (user actions, system state, input parameters)
- Log entry and exit points of critical functions
- Log all external API calls (yt-dlp, FFmpeg, database operations)

### Debugging Workflow
When encountering issues:

1. **Check logs first** - Review application logs for error messages and stack traces
2. **Run tests** - Execute test suite to identify broken functionality
3. **Reproduce the issue** - Create a minimal reproduction case
4. **Add logging** - Insert additional debug logs if needed
5. **Fix and verify** - Implement fix and ensure tests pass
6. **Add regression test** - Write test to prevent future occurrences

### No TODO Comments Policy

**❌ TODO comments are FORBIDDEN in this codebase.**

- **Never commit code with TODO comments** - They create technical debt and incomplete features
- **Complete all functionality before committing** - If a feature is too large, break it into smaller, complete pieces
- **Use issue tracking instead** - Create GitHub issues for future work, not inline TODOs
- **Exception**: TODOs are allowed ONLY during active development on a feature branch, but must be resolved before PR merge

**If you encounter a TODO in existing code:**
1. Implement the functionality immediately
2. If too complex, remove the TODO and create a GitHub issue with context
3. Never leave TODOs in merged code

### Definition of Done

Before marking any task as complete:

1. ✅ **All tests pass** - Run the full test suite
2. ✅ **Build succeeds** - Ensure the project builds without errors
3. ✅ **Code is tested** - New code has adequate test coverage (80%+)
4. ✅ **Logging is in place** - Appropriate log statements added
5. ✅ **Documentation updated** - README, comments, and relevant .md files updated
6. ✅ **No warnings** - Code compiles/runs without warnings
7. ✅ **Manually verified** - Feature works as expected in the running application
8. ✅ **No TODO comments** - All TODOs implemented or converted to GitHub issues

**Never say "done" without:**
- Running tests: `npm test` / `cargo test` / `pytest` (depending on stack)
- Building the project: `npm run build` / `cargo build` / etc.
- Verifying the feature works in the actual application
- Removing all TODO comments from the code

## Core Dependencies (Planned)

- **yt-dlp**: Video downloading backend (supports 1000+ sites)
- **FFmpeg**: Media processing and format conversion
- **SQLite/PostgreSQL**: Database for video metadata and library
- Media player library (VLC, mpv, or web-based - TBD)

## Feature Priority Categories

### Must-Have (MVP/Phase 1)
- Download videos from YouTube and popular sites
- Queue management
- Basic folder organization
- Quality/format selection
- Simple UI with progress indicators

### Should-Have (v1.0/Phases 2-3)
- Channel subscriptions with auto-download
- Playlist management
- Scheduled downloads
- Built-in video player
- Advanced search and filtering
- Import/Export functionality

### Nice-to-Have (v2.0+/Phases 4-6)
- Mobile apps
- Cloud sync
- Web interface
- Plugin system
- Live stream recording
- Social features

## Common Tasks

### Building
```bash
# Restore dependencies
dotnet restore

# Build the solution
dotnet build

# Build in Release mode
dotnet build -c Release
```

### Testing
```bash
# Run all tests
dotnet test

# Run tests with coverage
dotnet test /p:CollectCoverage=true
```

### Running
```bash
# Run from root
dotnet run --project src/MakeItOffline/MakeItOffline.Avalonia.csproj

# Run with hot reload (development)
dotnet watch --project src/MakeItOffline/MakeItOffline.Avalonia.csproj
```

### Project Structure
```
Make-It-Offline/
├── src/
│   └── MakeItOffline/              # Main Avalonia application
│       ├── Models/                 # Data models (DownloadItem, AppSettings)
│       ├── ViewModels/             # MVVM ViewModels
│       ├── Views/                  # XAML views
│       ├── Services/               # Business logic (DownloadService, SettingsService)
│       └── Assets/                 # Images, icons
├── design/                         # Penpot design files
├── poc/                            # Proof of concept code (archived)
├── MakeItOffline.sln              # Visual Studio solution
└── *.md                            # Documentation
```

## Success Metrics

- **Startup time**: < 2 seconds (vs. Tartube's 10-30 seconds)
- **Memory usage**: < 200MB idle (vs. Tartube's 500MB-1GB+)
- **Search performance**: < 100ms for queries
- **Concurrent downloads**: Support 100+ simultaneous downloads
- **Code coverage**: Maintain 80%+ test coverage

## Migration from Tartube

The project aims to provide a smooth migration path for Tartube users:

- Database import tool (convert Tartube DB to Make-It-Offline format)
- Configuration migration utility
- Feature parity with Tartube's essential functions
- Optional "Tartube-like" UI theme for familiarity

## Notes for AI Assistants

When working on this codebase:

- **Current phase**: Active Development (Phase 1 - Foundation)
- **Working code**: MVP with download functionality in `src/MakeItOffline/`
- **Technology**: Avalonia + C# .NET 9 with MVVM pattern
- **Current priorities**:
  - Add unit tests for existing functionality
  - Implement database layer for video library
  - Add channel/playlist subscription features
- **Reference materials**: Extensive documentation in root *.md files
- **Design philosophy**: Modern, performant, user-friendly (learn from Tartube's strengths, improve on weaknesses)
- **Permissions**: Full access granted for architecture, development, and testing
- **Testing mindset**: Write tests for all new functionality (current coverage: 0% - needs improvement)
- **Documentation**: Keep .md files updated when making architectural decisions
- **Build before committing**: Always run `dotnet build` and ensure tests pass

## Anti-Patterns to Avoid

Based on Tartube analysis and project requirements:

- ❌ Slow startup due to loading everything at once → Use lazy loading
- ❌ High memory usage from keeping all data in memory → Implement efficient database queries
- ❌ Cluttered UI with all options visible → Progressive disclosure of advanced features
- ❌ Poor error messages → Provide clear, actionable error descriptions
- ❌ Monolithic architecture → Keep components modular and testable
- ❌ **TODO comments in committed code** → Complete functionality or create GitHub issues instead
- ❌ Incomplete features in PRs → Break large features into smaller, complete pieces
- ❌ Stub methods that don't work → Implement full functionality before merging
