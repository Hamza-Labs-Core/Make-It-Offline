# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

**Make-It-Offline** is a modern replacement for [Tartube](https://github.com/axcore/tartube) - a video downloading and management application. The project is in **active development** with a working MVP featuring core download functionality.

### Current Status
- **Phase**: Phase 1 - Foundation (Active Development)
- **Version**: 0.1.0-alpha
- **Technology Stack**: Avalonia + C# .NET 9 ✅ DECIDED

## ⚡ AI-First Development Approach

**This project is developed entirely by AI assistants.**

### Key Principles for AI Development

1. **No Week-Based Planning** ⏰❌
   - Traditional timelines like "Week 1-6" or "Month 1-3" are **NOT applicable**
   - AI can complete tasks in hours or days, not weeks
   - Use **dependency-based planning** instead of time-based planning

2. **Extreme Task Granularity** 🔬
   - Break down EVERY task into the smallest possible atomic units
   - Each task should specify **exactly what to implement**, down to:
     - Specific file paths to create/modify
     - Exact class/method names
     - Precise logic to implement
     - Example code snippets when applicable
   - **Example of proper granularity:**
     ```
     ❌ BAD: "Implement video library browser"
     ✅ GOOD:
       1. Create file `src/MakeItOffline/ViewModels/LibraryViewModel.cs`
       2. Add property `ObservableCollection<Video> Videos { get; set; }`
       3. Implement method `async Task LoadVideosAsync()` that:
          - Calls `_videoRepository.GetAllAsync()`
          - Maps results to observable collection
          - Updates `IsLoading` property
       4. Create file `src/MakeItOffline/Views/LibraryView.axaml`
       5. Add DataGrid with columns: Title, Duration, Status, DownloadDate
       6. Bind DataGrid.ItemsSource to ViewModel.Videos
       7. Add test file `tests/MakeItOffline.Tests/ViewModels/LibraryViewModelTests.cs`
       8. Test: LoadVideosAsync populates Videos collection
       9. Test: LoadVideosAsync sets IsLoading correctly
     ```

3. **Dependency-Based Ordering** 🔗
   - Instead of "Week 1: Setup, Week 2: Tests", use:
     - "Step 1: Create database entities (no dependencies)"
     - "Step 2: Create repositories (depends on: entities)"
     - "Step 3: Create services (depends on: repositories)"
     - "Step 4: Create ViewModels (depends on: services)"
     - "Step 5: Create Views (depends on: ViewModels)"
     - "Step 6: Create tests (depends on: all above)"

4. **Self-Contained Issues** 📦
   - Each GitHub issue should be **independently actionable**
   - Include all context needed to implement without external research
   - Provide code examples, API signatures, and expected behavior
   - **Template for issues:**
     ```markdown
     ## Objective
     [Single sentence goal]

     ## Dependencies
     - [ ] Issue #X must be completed first
     - [ ] File Y must exist
     - [ ] Package Z must be installed

     ## Implementation Details

     ### Step 1: Create Entity Class
     File: `src/MakeItOffline/Models/Data/Video.cs`
     ```csharp
     public class Video
     {
         public int Id { get; set; }
         public string Url { get; set; } = string.Empty;
         // ... (full class definition)
     }
     ```

     ### Step 2: Create Repository Interface
     File: `src/MakeItOffline/Data/Repositories/IVideoRepository.cs`
     [... detailed specification ...]

     ## Acceptance Criteria
     - [ ] All files created as specified
     - [ ] All tests passing (100% coverage)
     - [ ] Build succeeds with 0 warnings
     - [ ] Code follows existing patterns
     ```

5. **Immediate Verification** ✅
   - After each atomic task, AI should:
     - Build the project (`dotnet build`)
     - Run tests (`dotnet test`)
     - Verify the specific change works
   - Never batch multiple tasks before verification

6. **Iterative Refinement** 🔄
   - AI will implement → verify → fix → verify in tight loops
   - Each iteration should be small and testable
   - Prefer multiple small PRs over large monolithic ones

### Why This Matters

- **Speed**: AI works 24/7 without fatigue or context switching
- **Precision**: AI follows detailed instructions exactly
- **Consistency**: AI maintains patterns and conventions perfectly
- **Testability**: Atomic tasks are easier to test and verify
- **Debugging**: Granular changes make issues easier to identify and fix

### For Issue Authors

When creating issues for AI implementation:

1. **Don't say**: "Implement feature X over the next 2 weeks"
2. **Do say**: "Implement feature X with these exact steps: [detailed list]"
3. **Include**: File paths, class names, method signatures, test scenarios
4. **Specify**: Dependencies, acceptance criteria, verification steps
5. **Provide**: Code examples, API documentation, edge cases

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
- **.github/agents/product-owner-agent.md**: Product Owner Agent specification for task breakdown
- **.github/agents/examples/**: Example feature breakdowns following AI-first approach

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

### Definition of Done

Before marking any task as complete:

1. ✅ **All tests pass** - Run the full test suite
2. ✅ **Build succeeds** - Ensure the project builds without errors
3. ✅ **Code is tested** - New code has adequate test coverage (80%+)
4. ✅ **Logging is in place** - Appropriate log statements added
5. ✅ **Documentation updated** - README, comments, and relevant .md files updated
6. ✅ **No warnings** - Code compiles/runs without warnings
7. ✅ **Manually verified** - Feature works as expected in the running application

**Never say "done" without:**
- Running tests: `npm test` / `cargo test` / `pytest` (depending on stack)
- Building the project: `npm run build` / `cargo build` / etc.
- Verifying the feature works in the actual application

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

**IMPORTANT**: This is an **AI-developed project**. Read the "AI-First Development Approach" section above for critical guidance on task planning and execution.

### Quick Reference for AI Development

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
- **Testing mindset**: Write tests for all new functionality (aim for 80%+ coverage)
- **Documentation**: Keep .md files updated when making architectural decisions
- **Build before committing**: Always run `dotnet build` and ensure tests pass

### AI-Specific Workflow

1. **Read the issue/task completely** - Understand ALL dependencies and requirements
2. **Break down into atomic steps** - If not already broken down, create a detailed step-by-step plan
3. **Implement one step at a time** - Write code, build, test, verify
4. **Never skip verification** - Build + test after each change
5. **Use TodoWrite tool** - Track progress through multi-step tasks
6. **Document as you go** - Update comments, README, and relevant .md files
7. **Create detailed commit messages** - Explain what, why, and how
8. **Verify "Definition of Done"** - All criteria must be met before declaring completion

### Common Pitfalls to Avoid

- ❌ **Don't** interpret "Week 1-6" literally - complete tasks based on dependencies, not time
- ❌ **Don't** implement large features without breaking them down first
- ❌ **Don't** skip tests or say "tests will be added later"
- ❌ **Don't** batch multiple unrelated changes in one commit
- ❌ **Don't** assume context from previous conversations - always read issue details
- ❌ **Don't** use placeholders like "TODO" or "implement later" in production code
- ✅ **Do** break down vague tasks into specific, actionable steps
- ✅ **Do** verify each change immediately with build + test
- ✅ **Do** ask for clarification if requirements are ambiguous

## Anti-Patterns to Avoid

Based on Tartube analysis:

- ❌ Slow startup due to loading everything at once → Use lazy loading
- ❌ High memory usage from keeping all data in memory → Implement efficient database queries
- ❌ Cluttered UI with all options visible → Progressive disclosure of advanced features
- ❌ Poor error messages → Provide clear, actionable error descriptions
- ❌ Monolithic architecture → Keep components modular and testable
