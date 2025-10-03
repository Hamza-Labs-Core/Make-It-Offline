# Make It Offline - Usage Examples

This file contains practical examples of how to use Make It Offline.

## Basic Usage

### Download a Single Video

```bash
# Download with default settings (best quality to current directory)
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- download "https://www.youtube.com/watch?v=dQw4w9WgXcQ"
```

### Download to a Specific Directory

```bash
# Download to a custom directory
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- download "https://www.youtube.com/watch?v=dQw4w9WgXcQ" --output ~/Videos/YouTube
```

### Download with Specific Quality

```bash
# Download in worst quality (useful for slow connections)
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- download "https://www.youtube.com/watch?v=dQw4w9WgXcQ" --quality worst

# Download with a specific format code
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- download "https://www.youtube.com/watch?v=dQw4w9WgXcQ" --quality 720p
```

## Configuration Management

### View Current Configuration

```bash
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- config show
```

### Set Default Download Directory

```bash
# Set default output directory so you don't have to specify it each time
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- config set-output ~/Videos/YouTube
```

### Set Default Quality

```bash
# Set default quality to worst (useful for conserving bandwidth)
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- config set-quality worst
```

## Viewing Recent Downloads

```bash
# List recently downloaded videos
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- list
```

## Batch Processing

### Using a Shell Script (Linux/macOS)

Create a file named `download-videos.sh`:

```bash
#!/bin/bash
# Download multiple videos

dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- download "https://www.youtube.com/watch?v=VIDEO_ID_1"
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- download "https://www.youtube.com/watch?v=VIDEO_ID_2"
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- download "https://www.youtube.com/watch?v=VIDEO_ID_3"
```

Make it executable and run:

```bash
chmod +x download-videos.sh
./download-videos.sh
```

### Using a Batch File (Windows)

Create a file named `download-videos.bat`:

```batch
@echo off
REM Download multiple videos

dotnet run --project src\MakeItOffline\MakeItOffline.csproj -- download "https://www.youtube.com/watch?v=VIDEO_ID_1"
dotnet run --project src\MakeItOffline\MakeItOffline.csproj -- download "https://www.youtube.com/watch?v=VIDEO_ID_2"
dotnet run --project src\MakeItOffline\MakeItOffline.csproj -- download "https://www.youtube.com/watch?v=VIDEO_ID_3"
```

Run it:

```cmd
download-videos.bat
```

## Using the Published Executable

After building a self-contained or framework-dependent executable:

```bash
# Framework-dependent (requires .NET runtime)
dotnet publish src/MakeItOffline/MakeItOffline.csproj -c Release -o ./publish

# Then run directly
./publish/MakeItOffline download "https://www.youtube.com/watch?v=dQw4w9WgXcQ"

# Self-contained (no .NET runtime required)
dotnet publish src/MakeItOffline/MakeItOffline.csproj -c Release -r win-x64 --self-contained -o ./publish-win64
./publish-win64/MakeItOffline.exe download "https://www.youtube.com/watch?v=dQw4w9WgXcQ"
```

## Advanced Examples

### Download from Different Platforms

Make It Offline supports any site that yt-dlp supports:

```bash
# Vimeo
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- download "https://vimeo.com/VIDEO_ID"

# Twitter/X
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- download "https://twitter.com/user/status/TWEET_ID"

# Reddit
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- download "https://www.reddit.com/r/subreddit/comments/POST_ID"
```

### Workflow Example

1. Set your preferred defaults:
   ```bash
   dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- config set-output ~/Videos
   dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- config set-quality best
   ```

2. Download videos (using configured defaults):
   ```bash
   dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- download "URL1"
   dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- download "URL2"
   ```

3. Check your download history:
   ```bash
   dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- list
   ```

## Troubleshooting

### yt-dlp Not Found

If you get an error about yt-dlp not being found:

1. Install yt-dlp:
   - Windows: `winget install yt-dlp`
   - macOS: `brew install yt-dlp`
   - Linux: `pip install yt-dlp`

2. Verify installation:
   ```bash
   yt-dlp --version
   ```

### Permission Errors

If you get permission errors when downloading:

1. Check that the output directory exists and is writable
2. Try running with elevated permissions if needed
3. Use a different output directory

### Network Errors

If downloads fail due to network issues:

1. Check your internet connection
2. Try downloading in lower quality
3. Verify the URL is correct and the video is still available
