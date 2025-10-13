# Tartube Migration - Quick Reference Guide

**Quick summary for developers implementing the Tartube migration tool**

---

## Key Facts

### Database Format
- **Format**: Python pickle (binary serialization)
- **File**: `tartube.db`
- **Location**: `~/tartube-data/tartube.db`
- **NOT SQLite**: It's a pickled Python dictionary

### Best Migration Strategy
✅ **Use JSON Export** (Recommended)
- Have users export via: `File > Database preferences > Dump database to JSON`
- Parse the JSON in C#
- Clean, documented format

✅ **Python Converter Script** (Alternative)
- Use `convert_tartube_db.py` (included in this repo)
- Converts pickle to JSON automatically
- Bundle with installer

❌ **Don't use IronPython/Python.NET**
- Too complex, large deployment

---

## Data Model (4 Entity Types)

```
GenericMedia (base)
├── Video          ← Individual videos
└── GenericContainer (base)
    ├── Folder     ← Local organization
    └── GenericRemoteContainer (base)
        ├── Channel   ← YouTube channels
        └── Playlist  ← YouTube playlists
```

### Video Entity (45+ fields)

**Most Important Fields:**
- `dbid` → Don't preserve, auto-generate new IDs
- `name` → Title
- `source` → URL
- `vid` → YouTube video ID
- `file_name` + `file_ext` → File path
- `dl_flag` → Is downloaded
- `bookmark_flag` → User bookmarked
- `fav_flag` → User favorited
- `upload_time` → Unix timestamp
- `parent_obj` → Parent channel/playlist/folder

**See TARTUBE-DATABASE-ANALYSIS.md for complete field list**

### Channel/Playlist Entities

Nearly identical structure:
- `dbid` → Unique ID
- `name` → Name
- `source` → URL
- `parent_obj` → Parent folder
- `child_list` → List of videos

### Folder Entity

- `dbid` → Unique ID
- `name` → Folder name
- `parent_obj` → Parent folder (recursive nesting)
- `child_list` → Mixed: videos, channels, playlists, subfolders

**System Folders to Handle:**
- All Videos (virtual, don't import)
- Bookmarks → Map to bookmarks feature
- Favourite Videos → Map to favorites feature
- Temporary Videos → Skip (cleared on restart)
- Waiting Videos → Map to "Watch Later"
- Unsorted Videos → Import as regular folder

---

## JSON Export Structure

```json
{
  "script_name": "tartube",
  "script_version": "2.x.xxx",
  "db_dict": {
    "1": {
      "type": "folder",
      "dbid": 1,
      "name": "My Folder",
      "db_dict": {
        "2": {
          "type": "channel",
          "dbid": 2,
          "name": "Example Channel",
          "source": "https://youtube.com/c/Example",
          "db_dict": {
            "3": {
              "type": "video",
              "dbid": 3,
              "name": "Example Video",
              "vid": "dQw4w9WgXcQ",
              "file": "example.mp4",
              "source": "https://youtube.com/watch?v=dQw4w9WgXcQ"
            }
          }
        }
      }
    }
  }
}
```

**Recursive Structure:**
- Each object has a `db_dict` containing children
- Children keyed by their `dbid` as string
- Preserves hierarchy

---

## Field Mapping Cheat Sheet

| Tartube | Make-It-Offline | Type | Notes |
|---------|----------------|------|-------|
| `dbid` | Auto-generate | int | Don't preserve |
| `name` | `Title` | string | Video/channel name |
| `nickname` | `Nickname` | string? | User-assigned |
| `source` | `Url` | string | Source URL |
| `vid` | `ExternalId` | string | YouTube ID |
| `file_name` | `FileName` | string? | Without extension |
| `file_ext` | `FileExtension` | string? | e.g., ".mp4" |
| `dl_flag` | `IsDownloaded` | bool | Downloaded? |
| `bookmark_flag` | `IsBookmarked` | bool | Bookmarked? |
| `fav_flag` | `IsFavorite` | bool | Favorited? |
| `upload_time` | `UploadedAt` | DateTime | Unix → DateTime |
| `receive_time` | `DownloadedAt` | DateTime | Unix → DateTime |

---

## Implementation Checklist

### Phase 1: JSON Import
- [ ] Create C# models (`TartubeImportModels.cs`)
- [ ] Parse JSON with `System.Text.Json`
- [ ] Recursive traversal of `db_dict`
- [ ] Map entities to Make-It-Offline models
- [ ] Preserve parent-child relationships
- [ ] Handle missing files gracefully

### Phase 2: Python Converter
- [ ] Test `convert_tartube_db.py` script
- [ ] Bundle with installer (optional)
- [ ] Add auto-detection of `tartube.db` location
- [ ] Handle pickle version compatibility

### Phase 3: UI Integration
- [ ] "Import from Tartube" menu option
- [ ] File picker (JSON or .db)
- [ ] Preview import (show counts)
- [ ] Progress bar
- [ ] Post-import summary

### Phase 4: Polish
- [ ] Error handling (corrupted files)
- [ ] Conflict resolution (duplicate videos)
- [ ] Selective import (choose folders)
- [ ] File path resolution
- [ ] System folder mapping

---

## Code Files in This Repo

1. **TARTUBE-DATABASE-ANALYSIS.md** (14 pages)
   - Complete analysis with all details
   - Database structure
   - Entity schemas
   - Migration strategies

2. **TartubeImportModels.cs**
   - C# data models for JSON import
   - `TartubeExport`, `TartubeMediaObject`, etc.
   - Ready to use with `System.Text.Json`

3. **TartubeImporter.cs**
   - Sample importer service
   - Shows recursive import logic
   - Progress reporting
   - Error handling

4. **convert_tartube_db.py**
   - Python script to convert pickle → JSON
   - Standalone, no dependencies
   - Can be bundled with installer

5. **TARTUBE-MIGRATION-QUICK-REFERENCE.md** (this file)
   - Quick reference for developers

---

## Testing Strategy

**Test with:**
1. Empty database
2. Single video
3. Nested folders (3+ levels)
4. Channel with 100+ videos
5. Mixed hierarchy (folders > channels > videos)
6. Special characters (emoji, Unicode)
7. Large database (1000+ videos)
8. Corrupted/partial data

**Use sample databases from real Tartube users if possible**

---

## Common Issues & Solutions

### Issue: File paths don't exist
**Solution**: Prompt user for Tartube data directory, or import metadata only

### Issue: Duplicate videos
**Solution**: Conflict resolution strategy (skip/update/duplicate/ask)

### Issue: Corrupted pickle file
**Solution**: Python converter script with error handling, or ask user to export JSON from Tartube

### Issue: Missing parent references
**Solution**: Import orphaned items to root or "Unsorted" folder

### Issue: System folders
**Solution**: Map to equivalent features, skip virtual folders

---

## Example Usage

```csharp
// Using the importer
var importer = new TartubeImporter(logger, videoRepo, channelRepo, playlistRepo, folderRepo);

var options = new TartubeImportOptions
{
    SourcePath = "tartube_export.json",
    TartubeDataDirectory = "~/tartube-data",
    ImportVideos = true,
    ImportChannels = true,
    ImportPlaylists = true,
    ImportFolders = true,
    SkipMissingFiles = true,
    SkipSystemFolders = true
};

var progress = new Progress<ImportProgress>(p =>
{
    Console.WriteLine($"{p.Stage}: {p.Percentage}%");
});

var result = await importer.ImportFromJsonAsync(
    options.SourcePath,
    options,
    progress
);

Console.WriteLine(result.GetSummary());
// Output: "Imported: 1523 items (1234 videos, 12 channels, 8 playlists, 269 folders) | Skipped: 45 | Errors: 2 | Duration: 12.3s"
```

---

## Resources

- **Tartube GitHub**: https://github.com/axcore/tartube
- **Main Code**: `tartube/mainapp.py` (6000+ lines)
- **Media Classes**: `tartube/media.py` (3000+ lines)
- **Python Pickle Docs**: https://docs.python.org/3/library/pickle.html

---

## Security Warning

⚠️ **Pickle files can execute arbitrary code**

- Only load trusted Tartube databases
- Use JSON export when possible
- Run Python converter in sandboxed environment if needed

---

**For complete details, see TARTUBE-DATABASE-ANALYSIS.md**
