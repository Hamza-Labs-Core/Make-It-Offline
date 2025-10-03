# Make It Offline

A Tartube replacement written in C# - A lightweight video downloader and manager for YouTube and other sites.

## Overview

Make It Offline is a command-line application that serves as a replacement for [Tartube](https://github.com/axcore/tartube), providing video downloading and management capabilities. It uses yt-dlp as the backend for downloading videos from YouTube and other supported sites.

## Features

- Download videos from YouTube and other sites supported by yt-dlp
- Command-line interface for easy automation
- Configurable video quality settings
- Configuration file for persistent settings
- Recent download history tracking
- Cross-platform support (Windows, macOS, Linux)

## Prerequisites

- .NET 9.0 SDK or later
- yt-dlp installed and available in PATH
  - **Windows**: `winget install yt-dlp` or `pip install yt-dlp`
  - **macOS**: `brew install yt-dlp`
  - **Linux**: `pip install yt-dlp` or use your package manager

## Installation

1. Clone the repository:
   ```bash
   git clone https://github.com/meywd/Make-It-Offline.git
   cd Make-It-Offline
   ```

2. Build the project:
   ```bash
   dotnet build
   ```

3. Run the application:
   ```bash
   dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- [command] [options]
   ```

## Usage

### Download a video

```bash
# Download with default settings (best quality)
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- download "https://www.youtube.com/watch?v=VIDEO_ID"

# Download to specific directory
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- download "https://www.youtube.com/watch?v=VIDEO_ID" --output /path/to/directory

# Download with specific quality
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- download "https://www.youtube.com/watch?v=VIDEO_ID" --quality worst
```

### Configuration Management

```bash
# Show current configuration
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- config show

# Set default output directory
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- config set-output /path/to/downloads

# Set default video quality
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- config set-quality best
```

### List Recent Downloads

```bash
# List recently downloaded videos
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- list
```

### Available Commands

- `download <url>` - Download a video from a URL
  - `--output, -o` - Output directory for downloaded videos
  - `--quality, -q` - Video quality (best, worst, or specific format)
- `list` - List recently downloaded videos
- `config` - Manage configuration
  - `show` - Show current configuration
  - `set-output <path>` - Set default output directory
  - `set-quality <quality>` - Set default video quality

### Help

```bash
# General help
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- --help

# Command-specific help
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- download --help
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- config --help
```

## Building for Distribution

To create a self-contained executable:

```bash
# Windows
dotnet publish src/MakeItOffline/MakeItOffline.csproj -c Release -r win-x64 --self-contained

# macOS
dotnet publish src/MakeItOffline/MakeItOffline.csproj -c Release -r osx-x64 --self-contained

# Linux
dotnet publish src/MakeItOffline/MakeItOffline.csproj -c Release -r linux-x64 --self-contained
```

The executable will be in `src/MakeItOffline/bin/Release/net9.0/[runtime-identifier]/publish/`

## Project Structure

```
Make-It-Offline/
├── src/
│   └── MakeItOffline/
│       ├── MakeItOffline.csproj
│       ├── Program.cs
│       ├── VideoDownloader.cs
│       ├── AppConfig.cs
│       └── ConfigManager.cs
├── MakeItOffline.sln
├── .gitignore
└── README.md
```

## License

This project is open source and available under the MIT License.

## Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

## Comparison with Tartube

| Feature | Tartube | Make It Offline |
|---------|---------|-----------------|
| Platform | Python (GUI) | C# (CLI) |
| Backend | yt-dlp/youtube-dl | yt-dlp |
| Interface | GTK GUI | Command-line |
| Database | SQLite | Planned |
| Channels | ✓ | Planned |
| Playlists | ✓ | Planned |

## Roadmap

- [ ] Video database/catalog
- [ ] Channel/playlist management
- [ ] Scheduled downloads
- [ ] Configuration file support
- [ ] GUI version
- [ ] Download queue management
- [ ] Format conversion
