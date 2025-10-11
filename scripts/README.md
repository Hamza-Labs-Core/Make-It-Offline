# Tartube to Make-It-Offline Converter

This Python script converts Tartube's Python Pickle database to a JSON format that can be imported by Make-It-Offline.

## Why is this needed?

Tartube stores its database in Python's Pickle format, which is a binary, Python-specific serialization format. C# applications like Make-It-Offline cannot directly read Pickle files. This converter acts as a bridge, extracting the data from Tartube and converting it to a universal JSON format.

## Requirements

- Python 3.6 or later
- Tartube database from version 1.1.008 or later

No additional Python packages are required - uses only standard library modules.

## Usage

### Basic Usage

```bash
python3 tartube_to_json.py <path_to_tartube_database>
```

This will create `tartube_export.json` in the current directory.

### Specify Output File

```bash
python3 tartube_to_json.py <path_to_tartube_database> <output_file.json>
```

### Platform-Specific Examples

**Linux:**
```bash
python3 tartube_to_json.py ~/.config/tartube/tartube.db
```

**Windows:**
```bash
python3 tartube_to_json.py "%APPDATA%\Tartube\tartube.db"
```

**macOS:**
```bash
python3 tartube_to_json.py ~/Library/Application\ Support/tartube/tartube.db
```

## What Gets Converted?

The converter extracts and converts:

### ✅ Channels
- Channel name and URL
- RSS feed (if available)
- Download settings

### ✅ Playlists
- Playlist name and URL
- Parent channel relationship
- Download settings

### ✅ Videos
- Video title, URL, and description
- File information (name, size, duration)
- Upload and download dates
- Channel and playlist relationships
- Download status

### ❌ Not Converted (Limitations)
- Folder structure (videos imported at top level)
- Download history/logs
- Download options and profiles
- Scheduled downloads
- Custom categories and tags

## Output Format

The converter creates a JSON file with this structure:

```json
{
  "version": "1.0",
  "source": "tartube",
  "tartubeVersion": "2.5.098",
  "exportDate": "11 Oct 2025",
  "exportTime": "14:22:10",
  "channels": [...],
  "playlists": [...],
  "videos": [...]
}
```

See `docs/tartube-json-schema.md` for complete schema documentation.

## Import into Make-It-Offline

After conversion:

1. Open Make-It-Offline
2. Go to **File → Import from Tartube...**
3. Select the generated JSON file
4. Follow the import wizard

The wizard will:
- Show statistics about what will be imported
- Let you specify where Tartube stored downloaded files
- Validate file paths and update video statuses
- Import channels, playlists, and videos
- Create all relationships

## File Path Handling

The converter exports video filenames but **not full paths**. During import in Make-It-Offline:

1. You'll be asked for Tartube's downloads folder location
2. Make-It-Offline will reconstruct full paths
3. Files that exist will be marked as "Complete"
4. Missing files will be marked as "Not Started" (can be re-downloaded)

**Tartube default download locations:**
- Linux: `~/.local/share/tartube/downloads/`
- Windows: `%USERPROFILE%\tartube\downloads\`
- macOS: `~/Library/Application Support/tartube/downloads/`

## Troubleshooting

### "Database file not found"
- Check the path to your Tartube database
- Make sure Tartube isn't currently running
- Try using an absolute path instead of relative

### "Not a valid Tartube database"
- Make sure you're pointing to the correct file (usually `tartube.db`)
- Your Tartube version might be too old (needs v1.1.008+)
- The database file might be corrupted

### "Failed to load database"
- Tartube might have the database locked (close Tartube first)
- File permissions issue (make sure you have read access)
- Corrupted database file (check Tartube's `.backups` folder)

### "WARNING: Failed to convert channel/playlist/video"
- Some objects couldn't be converted (usually due to missing data)
- The converter will skip these and continue
- Check the console output for specific errors
- These items won't appear in the JSON export

## Advanced Usage

### Check Database Info Only

You can modify the script to just show information without converting:

```python
converter = TartubeConverter(db_path)
if converter.load_database():
    converter.extract_media_objects()
```

### Custom Filtering

Edit the conversion methods to filter specific content:

```python
# Only export channels with downloads enabled
def serialize_channel(self, dbid: int, channel: Any) -> Optional[Dict]:
    if getattr(channel, 'dl_disable_flag', False):
        return None  # Skip disabled channels
    # ... rest of method
```

## Safety

This converter is **read-only**. It:
- ✅ Only reads the Tartube database
- ✅ Never modifies or deletes any Tartube files
- ✅ Creates a new JSON file
- ✅ Leaves your original Tartube installation untouched

You can safely run it while Tartube is closed, and your Tartube data will remain intact.

## Performance

Typical conversion times:
- Small database (< 1,000 videos): < 1 second
- Medium database (1,000-10,000 videos): 1-5 seconds
- Large database (10,000-100,000 videos): 5-30 seconds

Output file sizes:
- Approximately 1-2 KB per video
- 10,000 videos ≈ 10-20 MB JSON file

## Version History

### 1.0.0 (2025-10-11)
- Initial release
- Support for Tartube v1.1.008 and later
- Exports channels, playlists, and videos
- JSON format v1.0

## Support

For issues with this converter:
- Check this README first
- Review the documentation in `docs/`
- Open an issue on GitHub: https://github.com/meywd/Make-It-Offline/issues

For Tartube-specific issues:
- Visit Tartube's GitHub: https://github.com/axcore/tartube

## License

[To Be Determined]

## Acknowledgments

Thanks to the Tartube project for creating an excellent application. This converter exists to help users migrate to Make-It-Offline while preserving their existing library.
