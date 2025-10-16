# Tartube Pickle Module Error Fix

## Issue

When attempting to convert a Tartube pickle database, the Python converter script failed with:

```
ERROR: Conversion failed: Failed to load pickle file: No module named 'downloads'
ModuleNotFoundError: No module named 'downloads'
```

This occurred because Tartube's pickle database contains serialized Python objects from Tartube's custom modules (`downloads`, `media`, etc.), which don't exist in a standard Python environment.

## Root Cause

Python's `pickle.load()` attempts to import all modules referenced in the pickled data. When unpickling Tartube's database:
1. Pickle encounters references to `downloads.Video`, `media.Channel`, etc.
2. Attempts to `import downloads`, `import media`, etc.
3. Fails because these modules are Tartube-specific and not installed

## Solution

Implemented a **custom unpickler** (`TartubeUnpickler`) that dynamically creates stub classes for missing Tartube modules, allowing the pickle file to load without requiring Tartube to be installed.

### Changes Made

**File**: [tools/convert_tartube_db.py](../../tools/convert_tartube_db.py)

#### 1. Added Custom Unpickler Class (Lines 32-56)

```python
class TartubeUnpickler(pickle.Unpickler):
    """Custom unpickler that creates stub classes for missing Tartube modules"""

    def find_class(self, module, name):
        """Override to handle missing Tartube modules"""
        # Try normal import first
        try:
            return super().find_class(module, name)
        except (ModuleNotFoundError, AttributeError):
            # Create a stub class for unknown Tartube classes
            print(f"INFO: Creating stub for {module}.{name}")

            # Create a dynamic class that preserves __dict__
            def stub_init(self, *args, **kwargs):
                # Store all attributes
                for key, value in kwargs.items():
                    setattr(self, key, value)

            stub_class = type(name, (object,), {
                '__init__': stub_init,
                '__module__': module,
            })

            return stub_class
```

**How It Works:**
- Overrides `find_class()` method called by pickle when deserializing objects
- First attempts normal module import
- If module not found, creates a **stub class** dynamically using `type()`
- Stub class preserves all object attributes via `__dict__`
- Objects can still be accessed and converted to JSON even without original Tartube code

#### 2. Updated `_load_pickle()` Method (Lines 114-126)

```python
def _load_pickle(self) -> Dict[str, Any]:
    """Load Tartube pickle database using custom unpickler"""
    if not self.pickle_path.exists():
        raise FileNotFoundError(f"Database file not found: {self.pickle_path}")

    try:
        with open(self.pickle_path, 'rb') as f:
            # Use custom unpickler to handle missing Tartube modules
            unpickler = TartubeUnpickler(f)
            db_dict = unpickler.load()
        return db_dict
    except Exception as e:
        raise Exception(f"Failed to load pickle file: {e}")
```

Changed from `pickle.load(f)` to `TartubeUnpickler(f).load()`

## Benefits

✅ **No Tartube Installation Required**: Converter works on clean Python installations
✅ **Preserves Data**: All object attributes are maintained via stub classes
✅ **Informative Logging**: Shows which modules/classes are being stubbed
✅ **Backward Compatible**: Still works with standard pickle files
✅ **Robust Error Handling**: Gracefully handles unknown modules

## Example Output

When converting a Tartube database, you'll see:

```
Loading Tartube database: /path/to/tartube.db
INFO: Creating stub for downloads.Video
INFO: Creating stub for media.Channel
INFO: Creating stub for media.Playlist
Converting media objects...
==================================================
Conversion Statistics:
==================================================
Videos:    142
Channels:  8
Playlists: 3
Folders:   2
Errors:    0
==================================================

Conversion complete! Exported to: tartube_export.json
```

## Technical Details

### Stub Class Creation

The dynamic stub class:
- Has the same `__name__` and `__module__` as the original Tartube class
- Stores all instance attributes via `__dict__`
- Can be accessed like a normal object via `getattr(obj, 'attribute_name')`
- Works with the existing `_convert_media_object()` method

### Attribute Access

After unpickling with stubs, objects can still be accessed:

```python
video = stub_video_object
title = getattr(video, 'title', 'Unknown')  # Works!
url = getattr(video, 'source', None)        # Works!
```

The converter's `_convert_media_object()` uses `getattr()` extensively, so stub objects work perfectly.

## Related Files

- [convert_tartube_db.py](../../tools/convert_tartube_db.py) - Python converter script
- [TartubeImportCoordinator.cs](../../src/MakeItOffline/Services/Import/TartubeImportCoordinator.cs) - C# import coordinator
- [TARTUBE-IMPORT-CONVERTER-FIX.md](TARTUBE-IMPORT-CONVERTER-FIX.md) - Previous converter fix

## Testing

To test the fix:

1. Ensure you have Python 3.6+ installed
2. Run the application
3. Navigate to the Tartube import wizard
4. Select a Tartube `.db` file (pickle database)
5. Click "Next" to start conversion
6. The converter should now successfully load the pickle file and create JSON

## Alternative: Direct JSON Export

If conversion still fails, users can export JSON directly from Tartube:
- Open Tartube
- Go to: **File > Database preferences > Dump database to JSON**
- Import the resulting JSON file (no Python conversion needed)

## Date Fixed

October 15, 2025
