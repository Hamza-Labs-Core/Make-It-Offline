# Make-It-Offline Deployment Guide

## Overview

This guide covers creating deployable packages for Make-It-Offline across different platforms (Windows, macOS, Linux).

## Prerequisites

- .NET 9.0 SDK installed
- For installers: Additional tooling (see platform-specific sections)

## Quick Start - Create Deployment

### Windows Self-Contained Deployment

Create a portable Windows application (no .NET runtime required on target machine):

```bash
# Navigate to project root
cd f:\Code\Repos\Make-It-Offline

# Publish for Windows (x64)
dotnet publish src/MakeItOffline/MakeItOffline.Avalonia.csproj `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -o publish/win-x64

# Output will be in: publish/win-x64/
```

**What Gets Included:**
- ✅ `MakeItOffline.Avalonia.exe` (single executable)
- ✅ `tools/` folder (Python converter scripts)
- ✅ All dependencies bundled

### Linux Self-Contained Deployment

```bash
# Publish for Linux (x64)
dotnet publish src/MakeItOffline/MakeItOffline.Avalonia.csproj `
  -c Release `
  -r linux-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -o publish/linux-x64
```

### macOS Self-Contained Deployment

```bash
# Publish for macOS (x64)
dotnet publish src/MakeItOffline/MakeItOffline.Avalonia.csproj `
  -c Release `
  -r osx-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -o publish/osx-x64

# For Apple Silicon (ARM64)
dotnet publish src/MakeItOffline/MakeItOffline.Avalonia.csproj `
  -c Release `
  -r osx-arm64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -o publish/osx-arm64
```

## Framework-Dependent Deployment

Smaller package size but requires .NET 9.0 runtime on target machine:

```bash
# Windows
dotnet publish src/MakeItOffline/MakeItOffline.Avalonia.csproj `
  -c Release `
  -r win-x64 `
  --self-contained false `
  -o publish/win-x64-framework

# Linux
dotnet publish src/MakeItOffline/MakeItOffline.Avalonia.csproj `
  -c Release `
  -r linux-x64 `
  --self-contained false `
  -o publish/linux-x64-framework

# macOS
dotnet publish src/MakeItOffline/MakeItOffline.Avalonia.csproj `
  -c Release `
  -r osx-x64 `
  --self-contained false `
  -o publish/osx-x64-framework
```

## Creating Installers

### Windows Installer (MSI/EXE)

**Option 1: WiX Toolset** (Recommended for MSI)

1. Install WiX Toolset: https://wixtoolset.org/
2. Create WiX configuration (see `installer/windows/` directory - TBD)
3. Build installer:

```bash
# TBD - WiX configuration needed
```

**Option 2: Inno Setup** (Free, creates EXE installer)

1. Install Inno Setup: https://jrsoftware.org/isinfo.php
2. Create Inno Setup script (`.iss` file)
3. Compile to create installer

**Option 3: NSIS**

1. Install NSIS: https://nsis.sourceforge.io/
2. Create NSIS script
3. Compile installer

### Linux Package (DEB/RPM)

**DEB Package (Debian/Ubuntu)**

```bash
# Create DEB package structure
mkdir -p package/make-it-offline_0.1.0_amd64/DEBIAN
mkdir -p package/make-it-offline_0.1.0_amd64/usr/bin
mkdir -p package/make-it-offline_0.1.0_amd64/usr/share/applications
mkdir -p package/make-it-offline_0.1.0_amd64/usr/share/make-it-offline

# Copy published files
cp -r publish/linux-x64/* package/make-it-offline_0.1.0_amd64/usr/share/make-it-offline/

# Create control file
cat > package/make-it-offline_0.1.0_amd64/DEBIAN/control << EOF
Package: make-it-offline
Version: 0.1.0
Section: utils
Priority: optional
Architecture: amd64
Depends: python3 (>= 3.6)
Maintainer: Make-It-Offline Team
Description: Modern video downloading and library management application
 A fast, cross-platform replacement for Tartube with cloud sync,
 playlist management, and comprehensive video library features.
EOF

# Build DEB package
dpkg-deb --build package/make-it-offline_0.1.0_amd64
```

**RPM Package (Fedora/CentOS/RHEL)**

```bash
# TBD - RPM spec file needed
```

### macOS Installer (DMG/PKG)

**DMG Disk Image** (Drag-and-drop installer)

```bash
# Create app bundle structure
mkdir -p "MakeItOffline.app/Contents/MacOS"
mkdir -p "MakeItOffline.app/Contents/Resources"

# Copy executable
cp publish/osx-x64/MakeItOffline.Avalonia "MakeItOffline.app/Contents/MacOS/"

# Create Info.plist
cat > "MakeItOffline.app/Contents/Info.plist" << EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleExecutable</key>
    <string>MakeItOffline.Avalonia</string>
    <key>CFBundleIconFile</key>
    <string>icon.icns</string>
    <key>CFBundleIdentifier</key>
    <string>com.makeitoffline.app</string>
    <key>CFBundleName</key>
    <string>Make-It-Offline</string>
    <key>CFBundleVersion</key>
    <string>0.1.0</string>
</dict>
</plist>
EOF

# Create DMG
hdiutil create -volname "Make-It-Offline" -srcfolder MakeItOffline.app -ov -format UDZO MakeItOffline-0.1.0.dmg
```

## Portable ZIP Distributions

Create ZIP files for manual installation:

```bash
# Windows
cd publish/win-x64
7z a ../../Make-It-Offline-0.1.0-win-x64.zip *

# Linux
cd publish/linux-x64
tar -czf ../../Make-It-Offline-0.1.0-linux-x64.tar.gz *

# macOS
cd publish/osx-x64
tar -czf ../../Make-It-Offline-0.1.0-osx-x64.tar.gz *
```

## Verification Checklist

Before distributing, verify the deployment package includes:

- ✅ Main executable (MakeItOffline.Avalonia.exe / MakeItOffline.Avalonia)
- ✅ `tools/` folder with Python scripts
  - ✅ `tools/convert_tartube_db.py`
  - ✅ Other utility scripts
- ✅ All runtime dependencies (if self-contained)
- ✅ Configuration files (if any)
- ✅ README or documentation

## Testing Deployment

### Test on Clean Machine

1. **Copy deployment to test machine** (without .NET installed)
2. **Run the executable**
3. **Verify functionality:**
   - Application starts successfully
   - Database initializes
   - Telemetry works (Splunk logging)
   - Tartube import can find `convert_tartube_db.py`
   - Download functionality works
   - Settings persist correctly

### Test Tartube Import

1. Open the application
2. Navigate to Import Wizard
3. Select a Tartube `.db` file
4. Verify converter script is found
5. Verify Python conversion works (requires Python 3.6+ on target machine)

## Distribution

### GitHub Releases

1. Tag the release: `git tag v0.1.0-alpha`
2. Push tag: `git push origin v0.1.0-alpha`
3. Create GitHub Release
4. Upload deployment packages:
   - `Make-It-Offline-0.1.0-win-x64.zip`
   - `Make-It-Offline-0.1.0-linux-x64.tar.gz`
   - `Make-It-Offline-0.1.0-osx-x64.tar.gz`
   - Installers (MSI, DEB, DMG if created)

### Release Notes Template

```markdown
# Make-It-Offline v0.1.0-alpha

## ✨ Features
- Basic download functionality
- Tartube database import
- Comprehensive telemetry (Splunk integration)
- Download queue management
- Settings persistence

## 🐛 Bug Fixes
- Fixed Tartube converter script not found (#XX)
- Fixed pickle module import errors (#XX)
- Improved error display with copy functionality (#XX)

## 📦 Downloads
- **Windows**: Make-It-Offline-0.1.0-win-x64.zip (Self-contained)
- **Linux**: Make-It-Offline-0.1.0-linux-x64.tar.gz (Self-contained)
- **macOS**: Make-It-Offline-0.1.0-osx-x64.tar.gz (Self-contained)

## 📋 Requirements
- **Python 3.6+** (for Tartube import conversion)
- **yt-dlp** (for downloading videos)
- **FFmpeg** (for media processing)

## 🚀 Installation
1. Download the appropriate package for your platform
2. Extract to a folder
3. Run `MakeItOffline.Avalonia.exe` (Windows) or `./MakeItOffline.Avalonia` (Linux/Mac)
4. Install dependencies: yt-dlp, FFmpeg, Python (if using Tartube import)
```

## Automated Build Script

Create a build script to automate deployments:

**build-all.ps1** (PowerShell - Windows)

```powershell
# Build all platforms
$version = "0.1.0"
$project = "src/MakeItOffline/MakeItOffline.Avalonia.csproj"

Write-Host "Building Make-It-Offline v$version for all platforms..."

# Clean previous builds
Remove-Item -Recurse -Force publish -ErrorAction SilentlyContinue

# Windows x64
Write-Host "Building Windows x64..."
dotnet publish $project -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -o publish/win-x64

# Linux x64
Write-Host "Building Linux x64..."
dotnet publish $project -c Release -r linux-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -o publish/linux-x64

# macOS x64
Write-Host "Building macOS x64..."
dotnet publish $project -c Release -r osx-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -o publish/osx-x64

# Create ZIP archives
Write-Host "Creating distribution archives..."
Compress-Archive -Path publish/win-x64/* -DestinationPath "Make-It-Offline-$version-win-x64.zip" -Force

Write-Host "Build complete! Packages created in root directory."
```

## Troubleshooting

### "tools/convert_tartube_db.py not found"

**Cause**: MSBuild didn't copy the tools folder to output
**Fix**: Ensure `.csproj` has the ItemGroup to copy tools (already added)

### "Python not found"

**Cause**: Python not installed or not in PATH
**Solution**:
- Install Python 3.6+ from python.org
- Add Python to PATH
- Alternative: Export JSON directly from Tartube (no Python needed)

### Application won't start

**Cause**: Missing runtime dependencies
**Solution**: Use self-contained deployment (`--self-contained true`)

## Next Steps

1. ✅ Create build automation script
2. ⬜ Set up CI/CD pipeline (GitHub Actions)
3. ⬜ Create installer packages (MSI, DEB, DMG)
4. ⬜ Code signing certificates (Windows, macOS)
5. ⬜ Auto-update mechanism

## References

- [.NET Publishing Documentation](https://learn.microsoft.com/en-us/dotnet/core/deploying/)
- [Avalonia Deployment Guide](https://docs.avaloniaui.net/docs/deployment/)
- [WiX Toolset](https://wixtoolset.org/)
- [Inno Setup](https://jrsoftware.org/isinfo.php)
