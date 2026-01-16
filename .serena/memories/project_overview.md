# Make-It-Offline Project Overview

## Purpose
Make-It-Offline is a modern replacement for Tartube - a video downloading and management application. It aims to provide 10x faster startup, 50% less memory usage, and a cleaner UI.

## Current Status
- **Phase**: Phase 1 - Foundation (Active Development)
- **Version**: 0.1.0-alpha
- **Build Status**: ✅ Builds successfully (2 warnings in test code)

## Tech Stack
- **Framework**: Avalonia 11.3.6 (.NET 9) - Cross-platform XAML UI
- **Architecture**: MVVM with CommunityToolkit.Mvvm 8.4.0
- **Download Engine**: YoutubeDLSharp 1.1.2 (yt-dlp wrapper)
- **Media Processing**: FFMpegCore 5.2.0
- **Database**: Entity Framework Core 9.0.9 + SQLite
- **JSON**: System.Text.Json

## Key Features Implemented
- Video downloading from YouTube and popular sites
- Queue management with concurrent download support
- Quality/format selection
- Settings persistence (JSON storage)
- Channel/playlist subscriptions
- Video library with search
- Tartube database import
- Subtitle handling and translation support

## Project Structure
```
Make-It-Offline/
├── src/MakeItOffline/          # Main Avalonia application
│   ├── Models/                 # Data models
│   ├── ViewModels/             # MVVM ViewModels
│   ├── Views/                  # XAML views
│   ├── Services/               # Business logic
│   ├── Data/                   # EF Core DbContext & Repositories
│   ├── Migrations/             # EF Core migrations
│   └── Converters/             # Value converters
├── tests/
│   ├── MakeItOffline.Tests/    # Unit tests (69 tests)
│   └── MakeItOffline.UI.Tests/ # UI tests (16 tests)
├── tools/                      # Utility scripts
├── docs/                       # Documentation
└── design/                     # Penpot design files
```

## Test Coverage
- **Total Tests**: 85 (69 unit + 16 UI)
- **Overall Coverage**: 42.03%
- **Business Logic Coverage**: 80%+
