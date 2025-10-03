# Quick Start Guide

Get started with Make It Offline in 5 minutes!

## Step 1: Prerequisites

Install the required software:

1. **.NET 9.0 SDK** - [Download here](https://dotnet.microsoft.com/download)
2. **yt-dlp** - Choose your platform:
   - **Windows**: `winget install yt-dlp`
   - **macOS**: `brew install yt-dlp`
   - **Linux**: `pip install yt-dlp` or `sudo apt install yt-dlp`

Verify installations:
```bash
dotnet --version
yt-dlp --version
```

## Step 2: Clone and Build

```bash
git clone https://github.com/meywd/Make-It-Offline.git
cd Make-It-Offline
dotnet build
```

## Step 3: Download Your First Video

```bash
# Basic download (saves to current directory in best quality)
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- download "https://www.youtube.com/watch?v=VIDEO_ID"
```

## Step 4: Configure Defaults (Optional)

Set your preferred download location and quality:

```bash
# Set default download directory
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- config set-output ~/Videos

# Set default quality
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- config set-quality best
```

## Step 5: Use It!

Now you can download videos more easily:

```bash
# Download with your configured defaults
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- download "VIDEO_URL"

# View your recent downloads
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- list

# View current configuration
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- config show
```

## Optional: Create a Standalone Executable

To avoid typing the full path every time:

### Linux/macOS:
```bash
dotnet publish src/MakeItOffline/MakeItOffline.csproj -c Release -o ~/bin
echo 'export PATH="$HOME/bin:$PATH"' >> ~/.bashrc
source ~/.bashrc

# Now you can use it directly:
MakeItOffline download "VIDEO_URL"
```

### Windows:
```bash
dotnet publish src\MakeItOffline\MakeItOffline.csproj -c Release -o C:\Tools\MakeItOffline

# Add C:\Tools\MakeItOffline to your PATH

# Then use it directly:
MakeItOffline download "VIDEO_URL"
```

## Need Help?

- Run `dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- --help` for general help
- Run `dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- download --help` for download options
- Check [examples/USAGE.md](examples/USAGE.md) for more examples
- See [README.md](README.md) for full documentation

## Common Issues

**"yt-dlp not found"**
- Make sure yt-dlp is installed and in your PATH
- Try running `yt-dlp --version` to verify

**"Permission denied"**
- Check that your output directory is writable
- On Linux/macOS, you might need to use `sudo` for system directories

**Download fails**
- Verify the video URL is correct
- Check your internet connection
- Try updating yt-dlp: `pip install --upgrade yt-dlp`

Enjoy using Make It Offline! 🎥
