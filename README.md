# Make-It-Offline

[![Build](https://github.com/meywd/Make-It-Offline/actions/workflows/build.yml/badge.svg)](https://github.com/meywd/Make-It-Offline/actions/workflows/build.yml)
[![PR Checks](https://github.com/meywd/Make-It-Offline/actions/workflows/pr.yml/badge.svg)](https://github.com/meywd/Make-It-Offline/actions/workflows/pr.yml)
[![Release](https://github.com/meywd/Make-It-Offline/actions/workflows/release.yml/badge.svg)](https://github.com/meywd/Make-It-Offline/actions/workflows/release.yml)
[![codecov](https://codecov.io/gh/meywd/Make-It-Offline/branch/main/graph/badge.svg)](https://codecov.io/gh/meywd/Make-It-Offline)

A modern, efficient replacement for Tartube - your all-in-one solution for downloading and managing video content for offline viewing.

## 🎯 Project Vision

Make-It-Offline aims to be a next-generation video downloading and management application that improves upon Tartube by offering:

- ⚡ **Better Performance** - Fast startup, low memory usage
- 🎨 **Modern UI** - Clean, intuitive interface with dark mode
- 📱 **Cross-Platform** - Desktop (Windows, macOS, Linux) + Mobile (iOS, Android)
- ☁️ **Cloud Sync** - Synchronize your library across devices
- 🔌 **Extensible** - Plugin system for custom features
- 🌐 **Multiple Interfaces** - Desktop app, web interface, and mobile apps

## 📚 Documentation

- **[ROADMAP.md](ROADMAP.md)** - Detailed development roadmap with phases and milestones
- **[FEATURES.md](FEATURES.md)** - Comprehensive analysis of Tartube features and comparison
- **[VERSIONING.md](VERSIONING.md)** - Versioning strategy, release process, and labels
- **[CHANGELOG.md](CHANGELOG.md)** - Version history and release notes

## 🚀 Current Status

**Status**: Active Development (Alpha)
**Version**: 0.1.0-alpha
**Technology Stack**: Avalonia + C# .NET 9

We have a working MVP with core download functionality! The application features a modern dark-themed UI, real-time download progress tracking, and full yt-dlp integration.

## ✨ Key Features

### Currently Implemented ✅
- ✅ Download videos from YouTube and 1000+ websites via yt-dlp
- ✅ Modern dark-themed UI matching Penpot design
- ✅ Real-time download progress tracking
- ✅ Queue management with concurrent download limiting
- ✅ Settings persistence (JSON storage)
- ✅ Configurable yt-dlp and FFmpeg paths
- ✅ Download history and status tracking

### Planned Features

### Core Functionality
- Download videos from YouTube and 1000+ other websites
- Manage channels, playlists, and individual videos
- Organize downloads in folders and categories
- Built-in video player with library management
- Subtitle and thumbnail downloading
- Scheduled and automatic downloads

### Advanced Features
- Quality selection and format conversion
- Smart download rules and filters
- Batch operations and queue management
- Import/Export functionality
- Cloud backup and sync
- Mobile companion apps
- Web-based remote access

## 🏗️ Technology Stack

**Decision Made**: Avalonia + C# .NET 9

- **UI Framework**: Avalonia 11.3.6 (Cross-platform XAML)
- **Runtime**: .NET 9.0 with C# 13
- **Architecture**: MVVM with CommunityToolkit.Mvvm
- **Download Engine**: YoutubeDLSharp (yt-dlp wrapper)
- **Media Processing**: FFMpegCore
- **Database**: SQLite with Entity Framework Core (planned)

## 🚀 Getting Started

### Prerequisites
- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [yt-dlp](https://github.com/yt-dlp/yt-dlp/releases) (download executable)
- [FFmpeg](https://ffmpeg.org/download.html) (optional, for format conversion)

### Building
```bash
# Clone the repository
git clone https://github.com/meywd/Make-It-Offline.git
cd Make-It-Offline

# Restore dependencies
dotnet restore

# Build the project
dotnet build

# Run the application
dotnet run --project src/MakeItOffline/MakeItOffline.Avalonia.csproj
```

### Configuration
On first run, configure the paths in Settings:
- **yt-dlp Path**: Path to yt-dlp executable (e.g., `C:\tools\yt-dlp.exe` or just `yt-dlp` if in PATH)
- **FFmpeg Path**: Path to FFmpeg executable (optional)
- **Download Folder**: Where to save downloaded videos

## 🤝 Contributing

We welcome contributions! This project is in early planning stages. You can help by:

1. Reviewing and providing feedback on the roadmap
2. Suggesting features or improvements
3. Helping with design mockups
4. Contributing to documentation
5. Testing and reporting issues (once we have alpha builds)

## 📋 Development Roadmap

### Phase 1: Foundation (Months 1-3)
- Technology stack selection
- Core architecture design
- Basic download functionality
- Simple UI

### Phase 2: Essential Features (Months 4-6)
- Content organization
- Playlist/Channel support
- Media player integration
- Video library

### Phase 3: Advanced Features (Months 7-9)
- Smart downloads
- Batch operations
- Advanced management
- Backend optimization

### Phase 4: Modern Enhancements (Months 10-12)
- Mobile apps
- Cloud sync
- Modern UI redesign
- Performance optimization

See [ROADMAP.md](ROADMAP.md) for complete details.

## 📖 Migrating from Tartube

We plan to provide:
- Database import tool for Tartube users
- Configuration migration utility
- Step-by-step migration guide
- Feature parity with Tartube's essential functions

## 🔗 Related Projects

- [Tartube](https://github.com/axcore/tartube) - The original project we aim to improve upon
- [yt-dlp](https://github.com/yt-dlp/yt-dlp) - The backend we'll use for downloading
- [youtube-dl](https://github.com/ytdl-org/youtube-dl) - Alternative backend

## 📄 License

[To Be Determined]

## 🙏 Acknowledgments

- Thanks to the Tartube project and its maintainers for pioneering this space
- Thanks to the yt-dlp and youtube-dl teams for their excellent tools
- Thanks to all contributors and community members

---

**Note**: This project is in early planning stages. Features, roadmap, and technology choices are subject to change.
