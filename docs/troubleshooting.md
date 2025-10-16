# Troubleshooting Guide

## Common Issues and Solutions

### Download Issues

#### "yt-dlp not found" Error
**Symptoms**: Error message stating yt-dlp executable cannot be found
**Solutions**:
1. Install yt-dlp: `pip install --upgrade yt-dlp`
2. Check Settings → Download Engine → yt-dlp Path
3. Use full path to executable (e.g., `C:\tools\yt-dlp.exe`)
4. Ensure yt-dlp is in system PATH

#### Downloads Failing with 403/404 Errors
**Symptoms**: Videos fail with "403 Forbidden" or "404 Not Found"
**Solutions**:
1. Update yt-dlp: `yt-dlp -U`
2. Video may be region-locked - try VPN
3. Video may be private or deleted
4. Check if site requires authentication

#### Slow Download Speeds
**Symptoms**: Downloads are slower than expected
**Solutions**:
1. Check internet connection speed
2. Reduce concurrent downloads in Settings
3. Try different quality profile (lower resolution)
4. Check if ISP is throttling video sites
5. Disable other bandwidth-heavy applications

### Application Issues

#### High Memory Usage
**Symptoms**: Application using more than 200MB RAM
**Solutions**:
1. Clear completed items from queue
2. Reduce library view items per page
3. Disable thumbnail caching in Settings
4. Restart application to clear memory leaks

#### Application Won't Start
**Symptoms**: Application crashes on startup
**Solutions**:
1. Delete settings file: `%APPDATA%\Make-It-Offline\appsettings.json`
2. Check .NET 9 is installed: `dotnet --version`
3. Run as administrator (Windows)
4. Check logs in `%APPDATA%\Make-It-Offline\logs\`

#### Database Errors
**Symptoms**: "Database is locked" or corruption errors
**Solutions**:
1. Close all instances of the application
2. Delete lock file: `%APPDATA%\Make-It-Offline\database.db-wal`
3. Run database repair: Settings → Advanced → Repair Database
4. As last resort, delete database file (will lose library)

### Search Issues

#### Search Returns No Results
**Symptoms**: Search doesn't find videos that exist
**Solutions**:
1. Rebuild search index: Settings → Search → Rebuild Index
2. Check search syntax (use quotes for exact phrases)
3. Try simpler search terms
4. Clear search cache

#### Search is Slow
**Symptoms**: Search takes more than 1 second
**Solutions**:
1. Optimize database: Settings → Advanced → Optimize Database
2. Reduce library size (archive old videos)
3. Disable search suggestions
4. Rebuild FTS5 index

### Queue Issues

#### Queue Items Stuck in "Downloading" State
**Symptoms**: Items show as downloading but no progress
**Solutions**:
1. Right-click item → Cancel, then Retry
2. Restart application (queue will persist)
3. Check yt-dlp process in Task Manager
4. Clear item and re-add

#### Queue Not Persisting
**Symptoms**: Queue empties after restart
**Solutions**:
1. Check write permissions on `%APPDATA%\Make-It-Offline\`
2. Disable antivirus temporarily (may block database writes)
3. Check disk space available
4. Enable queue persistence in Settings

### Platform-Specific Issues

#### Windows
- **SmartScreen Warning**: Right-click → Properties → Unblock
- **Missing VCRUNTIME**: Install Visual C++ Redistributables
- **Path too long**: Enable long paths in Windows 10/11

#### Linux
- **Permission denied**: Run `chmod +x MakeItOffline`
- **Library not found**: Install `libicu` and `libssl`
- **Display issues**: Set `AVALONIA_SCREEN_SCALE_FACTOR=1`

#### macOS
- **"Cannot be opened"**: Right-click → Open (first time)
- **Quarantine attribute**: Run `xattr -d com.apple.quarantine MakeItOffline.app`
- **M1/M2 compatibility**: Use Rosetta 2 or ARM64 build

## Error Messages Reference

| Error Code | Message | Solution |
|------------|---------|----------|
| MIO-001 | Database connection failed | Check database file permissions |
| MIO-002 | yt-dlp process timeout | Increase timeout in Settings |
| MIO-003 | Invalid URL format | Check URL is complete and valid |
| MIO-004 | Disk space insufficient | Free up disk space |
| MIO-005 | Network timeout | Check internet connection |
| MIO-006 | Profile not found | Reset to default profile |
| MIO-007 | Queue limit reached | Clear completed items |
| MIO-008 | Search index corrupted | Rebuild search index |

## Log File Locations

- **Windows**: `%APPDATA%\Make-It-Offline\logs\`
- **Linux**: `~/.local/share/Make-It-Offline/logs/`
- **macOS**: `~/Library/Logs/Make-It-Offline/`

Log files are named: `makeitoffline-YYYYMMDD.log`

## Getting Help

1. **Enable Debug Logging**:
   - Settings → Advanced → Log Level → Debug
   - Reproduce issue
   - Share log file

2. **Report Issues**:
   - GitHub Issues: https://github.com/meywd/Make-It-Offline/issues
   - Include: OS, version, steps to reproduce, error message, logs

3. **Community Support**:
   - GitHub Discussions: https://github.com/meywd/Make-It-Offline/discussions
   - Discord: (coming soon)

---

*Last updated: October 2024 | Version 0.2.0-beta*