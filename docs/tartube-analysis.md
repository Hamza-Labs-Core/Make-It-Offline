# Tartube Database Analysis

**Date**: 2025-10-11  
**Tartube Version Analyzed**: Latest (from GitHub main branch)  
**Repository**: https://github.com/axcore/tartube

## Executive Summary

**CRITICAL FINDING**: Tartube uses **Python Pickle serialization**, NOT JSON files for its main database.

## Database Format

### Storage Method
- **Format**: Python Pickle binary format (`.db` files)
- **Location**: 
  - Linux: `~/.config/tartube/tartube.db`
  - Windows: `%APPDATA%\Tartube\tartube.db`
- **Backup Location**: `.backups/` subdirectory

### Database Structure

The database is a Python dictionary (`save_dict`) that is serialized using `pickle.dump()`. The main structure contains:

```python
save_dict = {
    # Metadata
    'script_name': 'tartube',
    'script_version': '2.x.xxx',
    'save_date': 'DD Mon YYYY',
    'save_time': 'HH:MM:SS',
    
    # Media data objects (THE CORE DATA)
    'media_reg_count': int,  # Total count of media objects
    'media_reg_dict': dict,  # Dictionary of ALL media objects (channels, playlists, videos)
    'container_reg_dict': dict,  # Container objects
    'container_top_level_list': list,  # Top-level folders/channels
    
    # Fixed folders
    'fixed_all_folder': Folder,
    'fixed_bookmark_folder': Folder,
    'fixed_fav_folder': Folder,
    'fixed_live_folder': Folder,
    'fixed_new_folder': Folder,
    'fixed_recent_folder': Folder,
    # ... more fixed folders
    
    # Download options
    'options_reg_count': int,
    'options_reg_dict': dict,
    # ... more configuration
}
```

### Media Object Hierarchy

Tartube has the following media object types (all inherit from base classes):

#### 1. **Video** (class `Video(GenericMedia)`)
Key properties:
- `dbid`: Unique database ID (integer)
- `name`: Video filename
- `nickname`: Display title
- `source`: URL
- `vid`: Video ID (e.g., YouTube video ID)
- `parent_obj`: Reference to parent Channel/Playlist/Folder
- `dl_flag`: Boolean - downloaded and confirmed to exist
- `file_size`: Size in bytes
- `upload_time`: Unix timestamp
- `receive_time`: Download timestamp
- `duration`: Duration in seconds
- `file_name`, `file_ext`: Filename and extension
- `descrip`: Full description
- `live_mode`: 0=normal, 1=scheduled, 2=live
- `file_path`: (calculated, not stored)

#### 2. **Channel** (class `Channel(GenericRemoteContainer)`)
Key properties:
- `dbid`: Unique database ID
- `name`: Channel name
- `nickname`: Display name
- `source`: Channel URL
- `parent_obj`: Parent folder (or None)
- `child_list`: List of Video objects
- `options_obj`: Download options (or None to inherit)
- `external_dir`: External download directory
- `master_dbid`: Alternative download destination
- `slave_dbid_list`: List of channels using this as master
- `dl_no_db_flag`, `dl_disable_flag`, `dl_sim_flag`: Download flags
- `rss`: RSS feed URL

#### 3. **Playlist** (class `Playlist(GenericRemoteContainer)`)
Similar to Channel:
- `dbid`: Unique database ID
- `name`: Playlist name
- `nickname`: Display name
- `source`: Playlist URL
- `parent_obj`: Parent folder or channel
- `child_list`: List of Video objects

#### 4. **Folder** (class `Folder(GenericContainer)`)
- `dbid`: Unique database ID
- `name`: Folder name
- `child_list`: List of channels, playlists, videos, or subfolders

### All Objects Stored in `media_reg_dict`

The `media_reg_dict` is a dictionary where:
- **Key**: `dbid` (integer)
- **Value**: The actual object instance (Video, Channel, Playlist, or Folder)

This means ALL media objects are stored in a single flat dictionary, with relationships maintained through object references (parent_obj, child_list).

## Import Challenge: Pickle to JSON/C#

### Problem
Python Pickle is a **binary format specific to Python** that serializes Python objects, including:
- Object instances with methods
- Custom classes
- Object references and circular references

### Cannot Directly Import Pickle in C#

**It is NOT possible to directly load a Python Pickle file in C#** because:
1. Pickle is Python-specific serialization
2. Contains Python object instances and bytecode
3. No native C# library can deserialize Python pickle files

### Solution Approaches

#### Option 1: Python-Based Converter (RECOMMENDED)
Create a Python script that:
1. Loads the Tartube pickle database
2. Extracts media objects (channels, playlists, videos)
3. Converts to JSON format
4. Make-It-Offline imports the JSON file

**Pros:**
- Can properly deserialize Tartube objects
- Handles all edge cases
- Can be run by user before import

**Cons:**
- Requires Python installation
- Two-step process for user

#### Option 2: Ask Tartube to Add JSON Export
Request Tartube project to add a built-in JSON export feature.

**Pros:**
- Official support
- Maintained by Tartube team

**Cons:**
- Requires upstream changes
- Timeline uncertain

#### Option 3: Manual Migration
Provide instructions for users to manually enter channels/playlists.

**Cons:**
- Poor user experience
- Not automated

## Recommended Implementation Plan

### Phase 1: Create Python Converter Tool
Create a standalone Python script: `tartube-to-json.py`

```python
#!/usr/bin/env python3
import pickle
import json
import sys

def convert_tartube_to_json(db_path, output_path):
    # Load pickle database
    with open(db_path, 'rb') as f:
        db = pickle.load(f)
    
    # Extract and convert media objects
    export_data = {
        'version': '1.0',
        'source': 'tartube',
        'tartube_version': db.get('script_version'),
        'export_date': db.get('save_date'),
        'channels': [],
        'playlists': [],
        'videos': []
    }
    
    # Process media_reg_dict
    for dbid, obj in db.get('media_reg_dict', {}).items():
        obj_type = type(obj).__name__
        
        if obj_type == 'Video':
            export_data['videos'].append(serialize_video(obj))
        elif obj_type == 'Channel':
            export_data['channels'].append(serialize_channel(obj))
        elif obj_type == 'Playlist':
            export_data['playlists'].append(serialize_playlist(obj))
    
    # Save as JSON
    with open(output_path, 'w', encoding='utf-8') as f:
        json.dump(export_data, f, indent=2, ensure_ascii=False)
```

### Phase 2: C# JSON Import Service
Make-It-Offline implements:
1. `TartubeJsonImportService` - reads JSON from Phase 1
2. Maps JSON data to Make-It-Offline entities
3. Imports into SQLite database

## Field Mapping

### Video Mapping
| Tartube Field | MIO Field | Transformation |
|---------------|-----------|----------------|
| `name` | `Title` | Use `nickname` if available, else `name` |
| `source` | `Url` | Direct mapping |
| `descrip` | `Description` | Direct mapping |
| `file_name` + `file_ext` | `FilePath` | Combine and validate existence |
| `file_size` | `FileSizeBytes` | Direct mapping |
| `duration` | `Duration` | Convert seconds to TimeSpan |
| `upload_time` | `UploadDate` | Convert Unix time to DateTime |
| `receive_time` | `DownloadedAt` | Convert Unix time to DateTime |
| `parent_obj.dbid` | `ChannelId` | Look up mapped channel ID |
| `dl_flag` | `Status` | Map to Complete/NotStarted |

### Channel Mapping
| Tartube Field | MIO Field | Transformation |
|---------------|-----------|----------------|
| `name` | `Name` | Use `nickname` if available |
| `source` | `Url` | Direct mapping |
| `descrip` | `Description` | Direct mapping |
| Always False | `IsSubscribed` | Default to true for imported channels |
| `dl_disable_flag` | `AutoDownload` | Invert flag |

### Playlist Mapping
Similar to Channel mapping.

## File Path Handling

Tartube stores files in:
- Linux: `~/.local/share/tartube/downloads/`
- Windows: `%USERPROFILE%\tartube\downloads\`

Within this, structure is:
```
downloads/
  ├── Channel Name/
  │   ├── video1.mp4
  │   ├── video1.info.json
  │   ├── video1.jpg (thumbnail)
  │   └── ...
  └── ...
```

### Import Strategy
1. Ask user for Tartube downloads folder location
2. For each video, check if file exists at original path
3. If exists, preserve absolute path
4. If not exists, mark as `NotStarted` status

## Version Compatibility

- Tartube databases before v1.1.008 cannot be loaded (incompatible pickle)
- Current database version check in load_db()
- Should validate version before import

## Next Steps

1. ✅ Complete research (this document)
2. [ ] Create Python converter script
3. [ ] Test converter with real Tartube database
4. [ ] Define JSON schema for export format
5. [ ] Implement C# JSON import service
6. [ ] Create import wizard UI
7. [ ] Test end-to-end migration

## References

- Tartube source: `/tmp/tartube/tartube/mainapp.py` (save_db, load_db)
- Media classes: `/tmp/tartube/tartube/media.py`
- Tartube docs: https://github.com/axcore/tartube
