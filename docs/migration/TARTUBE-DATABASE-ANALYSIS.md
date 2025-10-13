# Tartube Database Structure Analysis

**Research Date**: 2025-10-12
**Tartube Repository**: https://github.com/axcore/tartube
**Purpose**: Migration tool development for Make-It-Offline

---

## Executive Summary

Tartube uses **Python's pickle module** for database serialization, storing all data in a single binary file (`tartube.db`). The database is NOT SQLite-based but rather a pickled Python dictionary containing hierarchical media objects. This analysis provides the complete data model needed to build a migration tool for importing Tartube databases into Make-It-Offline.

---

## 1. Storage Format

### Database File
- **Format**: Python pickle (binary serialization)
- **File Name**: `tartube.db`
- **Default Location**: `~/tartube-data/tartube.db`
- **Backup Location**: `~/tartube-data/.backups/`

### Serialization Method
- **Module**: Python's `pickle` module (NOT JSON, NOT SQLite)
- **Loading**: `pickle.load(file_handle)` with binary read mode (`'rb'`)
- **Saving**: `pickle.dump(data_dict, file_handle)` with binary write mode (`'wb'`)

### Key Characteristics
- **Single file database**: All data stored in one pickled file
- **Version compatibility issues**: Files from Tartube v1.1.0 and earlier have serialization issues
- **Corruption risks**: Power loss during save operations can corrupt the file
- **Backup strategy**: Automatic backups with configurable modes (default/single/daily/always)

### Backup Modes
1. **default**: Temporary backup during save, deleted after successful save
2. **single**: Replace existing persistent backup
3. **daily**: One backup per day with date stamp
4. **always**: Create timestamped backup every time

---

## 2. Data Model Overview

### Entity Hierarchy

```
GenericMedia (abstract base)
├── Video
└── GenericContainer (abstract)
    ├── Folder
    └── GenericRemoteContainer (abstract)
        ├── Channel
        └── Playlist
```

### Class Inheritance Structure

1. **GenericMedia**: Base class for all media objects
2. **GenericContainer**: Base for containers (folders, channels, playlists)
3. **GenericRemoteContainer**: Base for remote media sources (channels, playlists)
4. **Video**: Individual video entity
5. **Channel**: YouTube channel or equivalent
6. **Playlist**: YouTube playlist or equivalent
7. **Folder**: Local organization folder

---

## 3. Detailed Entity Schemas

### 3.1 Video Class

**Purpose**: Represents an individual video

**Instance Variables** (45+ fields):

#### Identification
- `dbid` (int): Unique database identifier
- `name` (str): Video name/title
- `nickname` (str): User-assigned nickname
- `natname` (str): Natural name for sorting
- `source` (str | None): Source URL
- `vid` (str | None): Video ID (e.g., YouTube video ID)

#### File Information
- `file_name` (str | None): Filename without extension
- `file_ext` (str | None): File extension (e.g., ".mp4", ".webm")
- `file_size` (int | None): File size in bytes

#### Relationships
- `parent_obj` (GenericContainer | None): Parent container (channel/playlist/folder)
- `options_obj` (OptionsManager | None): Download options
- `orig_parent_obj` (object | None): Original parent before move

#### Download Status Flags
- `dl_flag` (bool): Has been downloaded (default: False)
- `dl_sim_flag` (bool): Has been checked/simulated (default: False)
- `split_flag` (bool): Video has been split (default: False)
- `block_flag` (bool): Download blocked by user (default: False)

#### Timestamps
- `upload_time` (int | None): Upload timestamp (Unix epoch)
- `receive_time` (int | None): Download/receive timestamp (Unix epoch)
- `duration` (int | None): Video duration in seconds

#### Metadata
- `descrip` (str | None): Full video description
- `short` (str | None): Short description
- `index` (int | None): Index in playlist

#### Live Stream Information
- `live_mode` (int): Live stream mode (0 = not live)
- `live_debut_flag` (bool): Is a premiere/debut (default: False)
- `was_live_flag` (bool): Was previously live (default: False)
- `live_time` (int): Live stream time (default: 0)
- `live_msg` (str): Live stream message

#### User Organization Flags
- `archive_flag` (bool): Marked as archived (default: False)
- `bookmark_flag` (bool): Bookmarked by user (default: False)
- `fav_flag` (bool): Marked as favorite (default: False)
- `missing_flag` (bool): File is missing (default: False)
- `new_flag` (bool): Newly added (default: False)
- `waiting_flag` (bool): In waiting folder (default: False)

#### Lists and Collections
- `subs_list` (list): List of subtitles
- `stamp_list` (list): Timestamp markers from description
- `slice_list` (list): Video slice information
- `comment_list` (list): Comments
- `error_list` (list): Download/processing errors
- `warning_list` (list): Warnings

#### Dummy Video Support (for undownloaded/external videos)
- `dummy_flag` (bool): Is a dummy/placeholder video (default: False)
- `dummy_dir` (str | None): Directory path for dummy video
- `dummy_path` (str | None): Full path for dummy video
- `dummy_format` (str | None): Format for dummy video
- `dummy_sblock_flag` (bool): Sponsorblock flag for dummy (default: False)
- `dummy_dl_flag` (bool): Download flag for dummy (default: False)

**Key Methods**:
- `get_actual_path()`: Returns full filesystem path to video file
- `extract_timestamps_from_descrip()`: Extracts chapter timestamps from description
- `set_video_descrip()`: Sets video description and extracts timestamps
- `prepare_export()`: Prepares dictionary for JSON export

---

### 3.2 Channel Class

**Purpose**: Represents a video channel (e.g., YouTube channel)

**Inherits From**: `GenericRemoteContainer`

**Constructor Parameters**:
- `app_obj` (TartubeApp): Main application object
- `dbid` (int): Unique database ID
- `name` (str): Channel name
- `parent_obj` (Folder | None): Parent folder (default: None)
- `options_obj` (OptionsManager | None): Download options (default: None)

**Inherited Instance Variables** (from GenericRemoteContainer and GenericContainer):
- `dbid` (int): Unique identifier
- `name` (str): Channel name
- `nickname` (str | None): User-assigned nickname
- `natname` (str): Natural name for sorting
- `source` (str | None): Channel URL
- `parent_obj` (Folder | None): Parent folder
- `options_obj` (OptionsManager | None): Download options
- `child_list` (list): List of child videos
- `error_list` (list): Error messages
- `warning_list` (list): Warning messages

**Key Methods**:
- `add_child()`: Adds a video to the channel
- `sort_children()`: Sorts child videos by various criteria
- `compile_all_videos()`: Recursively compiles all videos
- `prepare_export()`: Exports channel structure to dictionary

---

### 3.3 Playlist Class

**Purpose**: Represents a video playlist

**Inherits From**: `GenericRemoteContainer`

**Structure**: Nearly identical to Channel class, with same inherited variables and methods.

**Constructor Parameters**:
- `app_obj` (TartubeApp): Main application object
- `dbid` (int): Unique database ID
- `name` (str): Playlist name
- `parent_obj` (Folder | None): Parent folder (default: None)
- `options_obj` (OptionsManager | None): Download options (default: None)

**Note**: Playlists and Channels share the same base class (GenericRemoteContainer) and have virtually identical structures, differing primarily in semantic meaning and how they're used.

---

### 3.4 Folder Class

**Purpose**: Local organizational folder for grouping media

**Inherits From**: `GenericContainer`

**Constructor Parameters**:
- `app_obj` (TartubeApp): Main application object
- `dbid` (int): Unique database ID
- `name` (str): Folder name
- `parent_obj` (Folder | None): Parent folder (default: None)
- `options_obj` (OptionsManager | None): Download options (default: None)

**Inherited Instance Variables**:
- `dbid` (int): Unique identifier
- `name` (str): Folder name
- `nickname` (str | None): User-assigned nickname
- `natname` (str): Natural name for sorting
- `parent_obj` (Folder | None): Parent folder (supports nesting)
- `options_obj` (OptionsManager | None): Download options
- `child_list` (list): List of child objects (videos, channels, playlists, subfolders)
- `error_list` (list): Error messages
- `warning_list` (list): Warning messages

**Key Characteristics**:
- **Hierarchical**: Folders can contain other folders (recursive nesting)
- **Mixed content**: Can contain videos, channels, playlists, and subfolders
- **System folders**: Several predefined folders cannot be removed:
  - All Videos (shows all videos)
  - Bookmarks
  - Favourite Videos
  - Livestreams
  - Waiting Videos
  - Temporary Videos (cleared on restart)
  - Unsorted Videos
  - Video Clips

---

## 4. Serialization Structure

### JSON Export Format

Tartube provides a JSON export feature (`File > Database preferences > Dump database to JSON`) that reveals the internal structure:

```json
{
  "script_name": "tartube",
  "script_version": "2.x.xxx",
  "save_date": "YYYY-MM-DD",
  "save_time": "HH:MM:SS",
  "file_type": "db_export",
  "db_dict": {
    "1": {
      "type": "folder",
      "dbid": 1,
      "name": "Root Folder",
      "nickname": null,
      "db_dict": {
        "2": {
          "type": "channel",
          "dbid": 2,
          "name": "Example Channel",
          "source": "https://www.youtube.com/c/ExampleChannel",
          "vid": null,
          "file": null,
          "db_dict": {
            "3": {
              "type": "video",
              "dbid": 3,
              "name": "Example Video",
              "vid": "dQw4w9WgXcQ",
              "file": "example-video.mp4",
              "source": "https://www.youtube.com/watch?v=dQw4w9WgXcQ",
              "db_dict": {}
            }
          }
        }
      }
    }
  }
}
```

### Export Dictionary Structure

Each media object exports with these common fields:

**Common Fields**:
- `type`: "video" | "channel" | "playlist" | "folder"
- `dbid`: Unique integer identifier
- `name`: Object name
- `nickname`: User-assigned nickname (can be null)
- `db_dict`: Dictionary of child objects (key = child dbid)

**Video-Specific Fields**:
- `vid`: Video ID (e.g., YouTube video ID)
- `file`: Filename with extension
- `source`: Video URL

**Container-Specific Fields** (Channel, Playlist, Folder):
- `source`: Source URL (for channels/playlists)
- `db_dict`: Nested dictionary of children

### Pickle Format (Actual Database)

The `tartube.db` file contains a pickled Python dictionary with this structure:

```python
{
    'media_reg_dict': {
        1: FolderObject,
        2: ChannelObject,
        3: VideoObject,
        # ... more media objects keyed by dbid
    },
    # Other application state dictionaries
    'options_dict': {...},
    'scheduled_dict': {...},
    # ... more application data
}
```

**Note**: The exact top-level dictionary keys are inferred from the codebase structure. The `media_reg_dict` likely contains all media objects indexed by their `dbid`.

---

## 5. Database File Operations

### Loading Process (Pseudo-code)

```python
import pickle
import os

def load_db(db_file_path):
    """Load Tartube database from pickle file"""

    # Open database file in binary read mode
    with open(db_file_path, 'rb') as fh:
        # Load pickled data
        load_dict = pickle.load(fh)

    # Extract media registry
    media_reg_dict = load_dict.get('media_reg_dict', {})

    # Reconstruct media objects
    # Each object is a Python class instance (Video, Channel, Playlist, Folder)

    return load_dict
```

### Saving Process (Pseudo-code)

```python
def save_db(db_file_path, data_dict, backup_mode='default'):
    """Save Tartube database to pickle file"""

    # Create backup based on mode
    if backup_mode != 'default':
        create_backup(db_file_path, backup_mode)

    # Create temporary backup
    temp_backup = db_file_path + '.tmp'
    if os.path.exists(db_file_path):
        shutil.copy2(db_file_path, temp_backup)

    try:
        # Save database
        with open(db_file_path, 'wb') as fh:
            pickle.dump(data_dict, fh)

        # Delete temporary backup on success
        if backup_mode == 'default' and os.path.exists(temp_backup):
            os.remove(temp_backup)

    except Exception as e:
        # Restore from temporary backup on failure
        if os.path.exists(temp_backup):
            shutil.copy2(temp_backup, db_file_path)
        raise
```

### File Paths

**Linux/macOS**:
- Database: `~/tartube-data/tartube.db`
- Backups: `~/tartube-data/.backups/`
- Lock file: `~/tartube-data/.lock`

**Windows**:
- Database: `%USERPROFILE%\tartube-data\tartube.db`
- Backups: `%USERPROFILE%\tartube-data\.backups\`
- Lock file: `%USERPROFILE%\tartube-data\.lock`

---

## 6. Migration Considerations for C#/.NET

### Challenge: Pickle is Python-Specific

Python's pickle format is not natively supported in C#/.NET. Migration strategies:

#### Option 1: Use JSON Export (RECOMMENDED)

**Approach**: Have users export Tartube database to JSON, then import JSON into Make-It-Offline.

**Pros**:
- No pickle parsing needed
- Clean, documented format
- Cross-platform compatible
- Human-readable for debugging

**Cons**:
- Requires user to export from Tartube first
- Limited to metadata (no settings/options exported)

**Implementation**:
```csharp
// C# code to parse Tartube JSON export
public class TartubeImporter
{
    public async Task<ImportResult> ImportFromJson(string jsonPath)
    {
        var json = await File.ReadAllTextAsync(jsonPath);
        var export = JsonSerializer.Deserialize<TartubeExport>(json);

        // Recursively process db_dict
        ProcessMediaDict(export.DbDict);
    }

    private void ProcessMediaDict(Dictionary<string, TartubeMediaObject> dict)
    {
        foreach (var entry in dict.Values)
        {
            switch (entry.Type)
            {
                case "video":
                    ImportVideo(entry);
                    break;
                case "channel":
                    ImportChannel(entry);
                    break;
                case "playlist":
                    ImportPlaylist(entry);
                    break;
                case "folder":
                    ImportFolder(entry);
                    break;
            }

            // Recursively process children
            if (entry.DbDict != null && entry.DbDict.Count > 0)
            {
                ProcessMediaDict(entry.DbDict);
            }
        }
    }
}
```

#### Option 2: Use Python Script to Convert Pickle to JSON

**Approach**: Create a standalone Python script that reads `tartube.db` and outputs JSON.

**Pros**:
- Automated conversion
- Access to full database (including settings)
- Can be bundled with Make-It-Offline installer

**Cons**:
- Requires Python runtime on user's system
- More complex deployment

**Python Conversion Script**:
```python
#!/usr/bin/env python3
"""
Convert Tartube pickle database to JSON for migration
"""
import pickle
import json
import sys
from pathlib import Path

def convert_media_object(obj):
    """Convert a Tartube media object to dictionary"""
    if hasattr(obj, 'prepare_export'):
        return obj.prepare_export()

    # Fallback: extract basic attributes
    return {
        'type': obj.__class__.__name__.lower(),
        'dbid': getattr(obj, 'dbid', None),
        'name': getattr(obj, 'name', ''),
        'source': getattr(obj, 'source', None),
        'vid': getattr(obj, 'vid', None),
    }

def convert_tartube_db(pickle_path, json_path):
    """Convert tartube.db to JSON"""

    # Load pickle file
    with open(pickle_path, 'rb') as f:
        db_dict = pickle.load(f)

    # Convert media objects
    media_reg = db_dict.get('media_reg_dict', {})

    export = {
        'script_name': 'tartube',
        'file_type': 'db_export',
        'media_registry': {}
    }

    for dbid, obj in media_reg.items():
        export['media_registry'][dbid] = convert_media_object(obj)

    # Write JSON
    with open(json_path, 'w', encoding='utf-8') as f:
        json.dump(export, f, indent=2, ensure_ascii=False)

    print(f"Converted {len(media_reg)} objects to {json_path}")

if __name__ == '__main__':
    if len(sys.argv) != 3:
        print("Usage: convert_tartube.py <tartube.db> <output.json>")
        sys.exit(1)

    convert_tartube_db(sys.argv[1], sys.argv[2])
```

#### Option 3: Use IronPython or Python.NET

**Approach**: Embed Python interpreter in C# application to directly load pickle files.

**Pros**:
- Direct pickle file access
- No user intervention needed

**Cons**:
- Complex dependencies
- Large deployment size
- Potential compatibility issues

**Not Recommended** due to complexity.

---

## 7. Data Mapping to Make-It-Offline Schema

### Entity Mapping

| Tartube Entity | Make-It-Offline Entity | Notes |
|---------------|------------------------|-------|
| Video | Video | Direct mapping |
| Channel | Channel | Direct mapping |
| Playlist | Playlist | Direct mapping |
| Folder | Folder | Direct mapping |

### Field Mapping: Video

| Tartube Field | Make-It-Offline Field | Type | Notes |
|--------------|----------------------|------|-------|
| dbid | Id (auto-generated) | int | Don't preserve original ID |
| name | Title | string | Video title |
| nickname | Nickname | string? | User-assigned name |
| source | Url | string | Source URL |
| vid | ExternalId | string | YouTube ID, etc. |
| file_name | FileName | string? | Without extension |
| file_ext | FileExtension | string? | e.g., ".mp4" |
| file_size | FileSizeBytes | long? | File size |
| upload_time | UploadedAt | DateTime? | Convert from Unix epoch |
| receive_time | DownloadedAt | DateTime? | Convert from Unix epoch |
| duration | DurationSeconds | int? | Duration in seconds |
| descrip | Description | string? | Full description |
| dl_flag | IsDownloaded | bool | Has been downloaded |
| bookmark_flag | IsBookmarked | bool | User bookmarked |
| fav_flag | IsFavorite | bool | User favorite |
| archive_flag | IsArchived | bool | Archived status |
| live_mode | LiveStatus | enum | 0=not live, 1=upcoming, 2=live, 3=was live |
| parent_obj.dbid | ParentId | int | Foreign key to parent |

### Field Mapping: Channel

| Tartube Field | Make-It-Offline Field | Type | Notes |
|--------------|----------------------|------|-------|
| dbid | Id (auto-generated) | int | Don't preserve original ID |
| name | Name | string | Channel name |
| nickname | DisplayName | string? | User-assigned name |
| source | Url | string | Channel URL |
| parent_obj.dbid | ParentFolderId | int? | Parent folder |

### Field Mapping: Playlist

| Tartube Field | Make-It-Offline Field | Type | Notes |
|--------------|----------------------|------|-------|
| dbid | Id (auto-generated) | int | Don't preserve original ID |
| name | Name | string | Playlist name |
| nickname | DisplayName | string? | User-assigned name |
| source | Url | string | Playlist URL |
| parent_obj.dbid | ParentFolderId | int? | Parent folder |

### Field Mapping: Folder

| Tartube Field | Make-It-Offline Field | Type | Notes |
|--------------|----------------------|------|-------|
| dbid | Id (auto-generated) | int | Don't preserve original ID |
| name | Name | string | Folder name |
| nickname | DisplayName | string? | User-assigned name |
| parent_obj.dbid | ParentFolderId | int? | Parent folder (null for root) |

---

## 8. Migration Tool Implementation Plan

### Phase 1: JSON Import Foundation

**Goal**: Import Tartube JSON exports

**Tasks**:
1. Create JSON schema classes matching Tartube export format
2. Implement recursive JSON parser
3. Map Tartube entities to Make-It-Offline entities
4. Handle parent-child relationships
5. Validate imported data

**Deliverable**: Working importer for JSON exports

### Phase 2: Python Conversion Script

**Goal**: Automate pickle-to-JSON conversion

**Tasks**:
1. Write Python script to load `tartube.db`
2. Extract all media objects from pickle
3. Convert to JSON format matching Tartube's export
4. Handle exceptions and corrupted databases
5. Bundle script with Make-It-Offline installer

**Deliverable**: Standalone conversion script

### Phase 3: UI Integration

**Goal**: User-friendly migration workflow

**Tasks**:
1. Add "Import from Tartube" menu option
2. File picker for tartube.db or JSON export
3. Preview import (show what will be imported)
4. Progress bar during import
5. Summary report after import
6. Option to map Tartube folders to Make-It-Offline folders

**Deliverable**: Integrated migration wizard

### Phase 4: Advanced Features

**Goal**: Enhanced migration capabilities

**Tasks**:
1. Import download history and statistics
2. Preserve custom metadata (bookmarks, favorites)
3. Import download options and preferences
4. Handle conflicts (duplicate videos)
5. Selective import (choose which folders/channels to import)

**Deliverable**: Feature-complete migration tool

---

## 9. Code Snippets from Tartube Codebase

### Video Class __init__ (Partial)

```python
class Video(GenericMedia):
    def __init__(self, app_obj, dbid, name, parent_obj=None,
                 options_obj=None, no_sort_flag=False, dummy_flag=False):

        super(Video, self).__init__()

        # Core identification
        self.dbid = dbid
        self.name = name
        self.nickname = None
        self.natname = self.get_natural_name(name)

        # Relationships
        self.parent_obj = parent_obj
        self.options_obj = options_obj
        self.orig_parent_obj = None

        # Source information
        self.source = None
        self.vid = None

        # File information
        self.file_name = None
        self.file_ext = None
        self.file_size = None

        # Download flags
        self.dl_flag = False
        self.dl_sim_flag = False
        self.split_flag = False
        self.block_flag = False

        # Timestamps
        self.upload_time = None
        self.receive_time = None
        self.duration = None
        self.index = None

        # Metadata
        self.descrip = None
        self.short = None

        # Live stream info
        self.live_mode = 0
        self.live_debut_flag = False
        self.was_live_flag = False
        self.live_time = 0
        self.live_msg = ''

        # User organization
        self.archive_flag = False
        self.bookmark_flag = False
        self.fav_flag = False
        self.missing_flag = False
        self.new_flag = False
        self.waiting_flag = False

        # Lists
        self.subs_list = []
        self.stamp_list = []
        self.slice_list = []
        self.comment_list = []
        self.error_list = []
        self.warning_list = []

        # Dummy video support
        self.dummy_flag = dummy_flag
        if dummy_flag:
            self.dummy_dir = None
            self.dummy_path = None
            self.dummy_format = None
            self.dummy_sblock_flag = False
            self.dummy_dl_flag = False
```

### prepare_export() Method

```python
def prepare_export(self, include_video_flag=True,
                   include_channel_flag=True,
                   include_playlist_flag=True):
    """
    Prepares a dictionary for JSON export.

    Returns:
        dict: Export dictionary with structure:
            {
                'type': 'video'|'channel'|'playlist'|'folder',
                'dbid': int,
                'name': str,
                'nickname': str|None,
                'source': str|None,
                'vid': str|None,
                'file': str|None,
                'db_dict': dict  # Nested children
            }
    """
    export_dict = {
        'type': self.get_type(),
        'dbid': self.dbid,
        'name': self.name,
        'nickname': self.nickname,
    }

    if self.get_type() == 'video':
        export_dict['vid'] = self.vid
        export_dict['file'] = self.get_actual_filename()
        export_dict['source'] = self.source
        export_dict['db_dict'] = {}
    else:
        # Container type (folder, channel, playlist)
        export_dict['source'] = self.source
        export_dict['db_dict'] = {}

        # Recursively export children
        for child in self.child_list:
            if self.filter_export(child, include_video_flag,
                                include_channel_flag,
                                include_playlist_flag):
                child_dict = child.prepare_export(
                    include_video_flag,
                    include_channel_flag,
                    include_playlist_flag
                )
                export_dict['db_dict'][str(child.dbid)] = child_dict

    return export_dict
```

---

## 10. Testing Strategy

### Test Cases for Migration Tool

1. **Empty Database**
   - Import empty Tartube database
   - Verify no entities created

2. **Single Video**
   - Import database with one video
   - Verify all video fields mapped correctly
   - Verify file path resolution

3. **Nested Folders**
   - Import database with folder hierarchy
   - Verify parent-child relationships preserved
   - Verify folder nesting (3+ levels deep)

4. **Channel with Videos**
   - Import channel with multiple videos
   - Verify channel created
   - Verify all videos associated with channel
   - Verify video order preserved

5. **Playlist with Videos**
   - Import playlist with multiple videos
   - Verify playlist created
   - Verify video order preserved
   - Verify `index` field respected

6. **Mixed Hierarchy**
   - Folders containing channels containing videos
   - Folders containing playlists containing videos
   - Folders containing folders containing videos

7. **Special Flags**
   - Videos with bookmarks, favorites, archive flags
   - Verify flags imported correctly

8. **Live Streams**
   - Upcoming live streams
   - Currently live videos
   - Past live streams (was_live_flag)

9. **Dummy Videos**
   - Videos not yet downloaded (dummy_flag=True)
   - Verify placeholder created correctly

10. **Unicode and Special Characters**
    - Video names with emoji, foreign characters
    - File paths with special characters

11. **Large Database**
    - 1000+ videos
    - 100+ channels
    - Performance testing

12. **Corrupted Data**
    - Missing required fields
    - Invalid file paths
    - Broken parent references
    - Graceful error handling

---

## 11. Recommendations

### For Make-It-Offline Development Team

1. **Use JSON Export as Primary Import Method**
   - Most reliable and documented format
   - Encourage users to export from Tartube before switching
   - Provide clear instructions in documentation

2. **Create Python Conversion Script as Fallback**
   - For users who can't launch Tartube (corrupted database)
   - Bundle with installer or provide as separate download
   - Test with multiple Tartube versions

3. **Implement Robust Error Handling**
   - Tartube databases can be corrupted
   - Missing files are common
   - Invalid URLs and broken references
   - Provide detailed error reports to users

4. **Preserve User Organization**
   - System folders (Bookmarks, Favorites, etc.)
   - Custom folder hierarchy
   - Bookmarks and favorite flags
   - Archive status

5. **File Path Resolution**
   - Tartube stores relative paths in some cases
   - May need to prompt user for Tartube data directory
   - Verify files exist before importing
   - Option to import metadata only (without files)

6. **Preview Before Import**
   - Show user what will be imported
   - Statistics: X videos, Y channels, Z playlists
   - Allow selective import (choose which folders)

7. **Import Progress Feedback**
   - Progress bar for large databases
   - Current operation (e.g., "Importing channel: Example")
   - Cancel option with rollback

8. **Post-Import Summary**
   - Successfully imported: X videos, Y channels
   - Skipped: Z videos (missing files)
   - Errors: N items (with details)
   - Link to error log

9. **Database Schema Considerations**
   - Don't preserve original `dbid` values (auto-generate new IDs)
   - Create mapping table: Tartube dbid → Make-It-Offline Id
   - Handle orphaned videos (no parent)
   - Resolve duplicate videos (same URL in multiple places)

10. **Testing with Real Data**
    - Request sample databases from Tartube users
    - Test with databases from different Tartube versions
    - Test with very large databases (10,000+ videos)
    - Test with corrupted databases

---

## 12. Additional Resources

### Tartube Repository
- **Main Repo**: https://github.com/axcore/tartube
- **Main Application**: `tartube/mainapp.py` (6000+ lines)
- **Media Classes**: `tartube/media.py` (3000+ lines)
- **Configuration**: `tartube/config.py`

### Tartube Documentation
- **Website**: https://tartube.sourceforge.io/
- **README**: https://github.com/axcore/tartube/blob/master/README.rst
- **Changelog**: https://github.com/axcore/tartube/blob/master/CHANGES

### Key Issues to Review
- Database loading failures: #505, #534, #356
- JSON export discussions: #141, #713
- Import/export features: #446, #117

### Python Pickle Documentation
- **Official Docs**: https://docs.python.org/3/library/pickle.html
- **Security Warning**: Pickle files can execute arbitrary code; only load trusted files

---

## 13. Appendix: Tartube System Folders

Tartube includes several predefined system folders that cannot be deleted:

| Folder Name | Purpose | Auto-Clear? |
|------------|---------|-------------|
| All Videos | Shows every video in database | No |
| Bookmarks | User-bookmarked videos | No |
| Favourite Videos | User-favorited videos | No |
| Livestreams | Live and upcoming streams | No |
| Waiting Videos | Videos to watch (auto-removed when watched) | Yes (on watch) |
| Temporary Videos | Temporary downloads | Yes (on restart) |
| Unsorted Videos | Videos without channel/playlist | No |
| Video Clips | Extracted video clips | No |

**Migration Consideration**: These system folders should be handled specially in Make-It-Offline:
- Map to equivalent Make-It-Offline features (bookmarks, favorites)
- Don't import "Temporary Videos" (cleared on restart anyway)
- "Waiting Videos" could map to a "Watch Later" playlist

---

## 14. Summary Checklist for Migration Tool

- [ ] JSON parser for Tartube export format
- [ ] Python script for pickle-to-JSON conversion
- [ ] Entity mapping (Video, Channel, Playlist, Folder)
- [ ] Recursive hierarchy processing
- [ ] Parent-child relationship preservation
- [ ] File path resolution and validation
- [ ] User flag migration (bookmarks, favorites, archive)
- [ ] Live stream status handling
- [ ] Error handling for corrupted data
- [ ] Progress indication for large imports
- [ ] Preview before import
- [ ] Post-import summary report
- [ ] Unit tests for all entity types
- [ ] Integration tests with sample databases
- [ ] Documentation for end users
- [ ] Error logging and diagnostics

---

**End of Document**
