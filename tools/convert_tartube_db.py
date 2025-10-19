#!/usr/bin/env python3
"""
convert_tartube_db.py

Convert Tartube pickle database (tartube.db) to JSON format for migration
to Make-It-Offline.

This script can be bundled with Make-It-Offline installer to provide
automated Tartube database conversion.

Usage:
    python convert_tartube_db.py <tartube.db> <output.json>
    python convert_tartube_db.py ~/tartube-data/tartube.db tartube_export.json

Requirements:
    - Python 3.6+
    - No external dependencies (uses only standard library)

Author: Make-It-Offline Team
Based on: Tartube database structure analysis (TARTUBE-DATABASE-ANALYSIS.md)
"""

import pickle
import json
import sys
import os
from pathlib import Path
from datetime import datetime
from typing import Dict, Any, Optional


# Custom unpickler to handle missing Tartube modules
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


class TartubeConverter:
    """Converts Tartube pickle database to JSON format"""

    def __init__(self, pickle_path: str, json_path: str):
        self.pickle_path = Path(pickle_path)
        self.json_path = Path(json_path)
        self.stats = {
            'videos': 0,
            'channels': 0,
            'playlists': 0,
            'folders': 0,
            'errors': 0
        }

    def convert(self) -> bool:
        """
        Main conversion method

        Returns:
            bool: True if conversion successful, False otherwise
        """
        try:
            print(f"Loading Tartube database: {self.pickle_path}")

            # Load pickle file
            db_dict = self._load_pickle()

            print("Converting media objects...")
            print(f"DEBUG: Database keys: {list(db_dict.keys())[:20]}")
            print(f"DEBUG: Database has {len(db_dict)} top-level keys")

            # Extract media registry
            media_reg = db_dict.get('media_reg_dict', {})

            if not media_reg:
                print(f"WARNING: No media objects found in 'media_reg_dict'")
                print(f"DEBUG: Trying alternative keys...")
                # Try alternative keys
                for key in ['media_registry', 'media_dict', 'registry']:
                    if key in db_dict:
                        media_reg = db_dict[key]
                        print(f"DEBUG: Found media registry in '{key}'")
                        break

            print(f"DEBUG: Media registry has {len(media_reg)} items")

            # Convert to export format
            export = self._create_export_dict(media_reg)

            # Write JSON
            print(f"Writing JSON export: {self.json_path}")
            self._write_json(export)

            # Print statistics
            self._print_stats()

            print(f"\nConversion complete! Exported to: {self.json_path}")
            return True

        except Exception as e:
            print(f"ERROR: Conversion failed: {e}", file=sys.stderr)
            import traceback
            traceback.print_exc()
            return False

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

    def _create_export_dict(self, media_reg: Dict[int, Any]) -> Dict[str, Any]:
        """Create export dictionary from media registry"""

        export = {
            'script_name': 'tartube',
            'script_version': 'unknown',
            'save_date': datetime.now().strftime('%Y-%m-%d'),
            'save_time': datetime.now().strftime('%H:%M:%S'),
            'file_type': 'db_export',
            'db_dict': {}
        }

        # Build hierarchy - first pass: identify root objects
        root_objects = {}
        all_objects = {}

        sample_count = 0
        for dbid, obj in media_reg.items():
            try:
                # Convert media object to dictionary
                obj_dict = self._convert_media_object(obj)

                if obj_dict:
                    all_objects[dbid] = {
                        'obj': obj,
                        'dict': obj_dict,
                        'parent_dbid': self._get_parent_dbid(obj)
                    }
                elif sample_count < 3:
                    # Debug: why did conversion fail?
                    print(f"DEBUG: Object {dbid} returned None from conversion")
                    print(f"  Class: {obj.__class__.__name__}")
                    print(f"  Has __dict__: {hasattr(obj, '__dict__')}")
                    if hasattr(obj, 'name'):
                        print(f"  Name: {getattr(obj, 'name', 'N/A')[:50]}")
                    sample_count += 1

            except Exception as e:
                print(f"WARNING: Failed to convert object {dbid}: {e}")
                self.stats['errors'] += 1

        # Second pass: build hierarchy
        for dbid, data in all_objects.items():
            parent_dbid = data['parent_dbid']

            if parent_dbid is None or parent_dbid not in all_objects:
                # Root object (no parent or parent not in registry)
                root_objects[str(dbid)] = data['dict']
            else:
                # Child object - add to parent's db_dict
                parent_dict = all_objects[parent_dbid]['dict']
                if 'db_dict' not in parent_dict:
                    parent_dict['db_dict'] = {}
                parent_dict['db_dict'][str(dbid)] = data['dict']

        export['db_dict'] = root_objects

        return export

    def _convert_media_object(self, obj: Any) -> Optional[Dict[str, Any]]:
        """
        Convert a Tartube media object to dictionary

        Args:
            obj: Tartube media object (Video, Channel, Playlist, Folder)

        Returns:
            Dictionary representation or None if conversion fails
        """
        try:
            # Get object type
            obj_type = self._get_object_type(obj)

            if obj_type is None:
                return None

            # DON'T use prepare_export() - it returns incomplete data
            # Use manual extraction to get ALL fields from __dict__
            # This ensures we capture thumbnails, dl_flag, and all metadata

            # Fallback: manual extraction with ALL important fields
            obj_dict = {
                'type': obj_type,
                'dbid': getattr(obj, 'dbid', None),
                'name': getattr(obj, 'name', ''),
                'nickname': getattr(obj, 'nickname', None),
                'source': getattr(obj, 'source', None),
                'db_dict': {}
            }

            # Extract ALL fields from object's __dict__ for comprehensive import
            # This ensures we don't lose any data from Tartube
            if hasattr(obj, '__dict__'):
                for key, value in obj.__dict__.items():
                    # Skip internal/private fields and parent references
                    if key.startswith('_') or key == 'parent_obj' or key == 'master_dbid':
                        continue

                    # Skip already added fields
                    if key in obj_dict:
                        continue

                    # Only add JSON-serializable types
                    try:
                        obj_dict[key] = self._make_serializable(value)
                    except:
                        # Skip non-serializable fields
                        pass

            # Ensure video-specific critical fields
            if obj_type == 'video':
                if 'vid' not in obj_dict:
                    obj_dict['vid'] = getattr(obj, 'vid', None)
                if 'file' not in obj_dict:
                    obj_dict['file'] = self._get_video_filename(obj)

                # Ensure download status fields
                if 'dl_flag' not in obj_dict:
                    obj_dict['dl_flag'] = getattr(obj, 'dl_flag', None)
                if 'file_name' not in obj_dict:
                    obj_dict['file_name'] = getattr(obj, 'file_name', None)
                if 'file_ext' not in obj_dict:
                    obj_dict['file_ext'] = getattr(obj, 'file_ext', None)
                if 'file_dir' not in obj_dict:
                    obj_dict['file_dir'] = getattr(obj, 'file_dir', None)

                # Ensure thumbnail
                if 'thumbnail' not in obj_dict:
                    obj_dict['thumbnail'] = getattr(obj, 'thumbnail', None)

            self._update_stats(obj_type)
            return obj_dict

        except Exception as e:
            print(f"WARNING: Error converting object: {e}")
            return None

    def _make_serializable(self, value: Any) -> Any:
        """
        Convert a value to JSON-serializable type

        Args:
            value: Any Python value

        Returns:
            JSON-serializable version of the value

        Raises:
            ValueError: If value cannot be serialized
        """
        # Simple types
        if isinstance(value, (str, int, float, bool, type(None))):
            return value

        # Lists/tuples
        if isinstance(value, (list, tuple)):
            return [self._make_serializable(item) for item in value]

        # Dictionaries
        if isinstance(value, dict):
            return {k: self._make_serializable(v) for k, v in value.items()}

        # Everything else is not serializable
        raise ValueError(f"Cannot serialize type {type(value)}")

    _debug_sample_count = 0  # Class variable for debug sampling
    _type_check_count = 0

    def _get_object_type(self, obj: Any) -> Optional[str]:
        """Determine object type from class name"""
        class_name = obj.__class__.__name__.lower()

        # Debug first few calls
        if TartubeConverter._type_check_count < 5:
            print(f"DEBUG _get_object_type called: class_name='{class_name}'")
            TartubeConverter._type_check_count += 1

        if 'video' in class_name:
            return 'video'
        elif 'channel' in class_name:
            return 'channel'
        elif 'playlist' in class_name:
            return 'playlist'
        elif 'folder' in class_name:
            return 'folder'
        else:
            # Try get_type() method
            if hasattr(obj, 'get_type'):
                try:
                    obj_type = obj.get_type()
                    return obj_type
                except:
                    pass

            # Debug: sample first few unknown types
            if TartubeConverter._debug_sample_count < 5:
                print(f"DEBUG _get_object_type: Unknown type for class '{obj.__class__.__name__}'")
                if hasattr(obj, 'get_type'):
                    try:
                        print(f"  get_type() returned: {obj.get_type()}")
                    except Exception as e:
                        print(f"  get_type() failed: {e}")
                TartubeConverter._debug_sample_count += 1

            return None

    def _get_parent_dbid(self, obj: Any) -> Optional[int]:
        """Get parent object's dbid"""
        parent_obj = getattr(obj, 'parent_obj', None)
        if parent_obj is None:
            return None
        return getattr(parent_obj, 'dbid', None)

    def _get_video_filename(self, obj: Any) -> Optional[str]:
        """Get video filename with extension"""
        try:
            # Try get_actual_filename() method
            if hasattr(obj, 'get_actual_filename'):
                return obj.get_actual_filename()

            # Fallback: construct from file_name and file_ext
            file_name = getattr(obj, 'file_name', None)
            file_ext = getattr(obj, 'file_ext', None)

            if file_name and file_ext:
                return f"{file_name}{file_ext}"

            return None

        except:
            return None

    def _update_stats(self, obj_type: str):
        """Update conversion statistics"""
        if obj_type in self.stats:
            self.stats[obj_type + 's'] += 1

    def _write_json(self, export: Dict[str, Any]):
        """Write export dictionary to JSON file"""
        try:
            with open(self.json_path, 'w', encoding='utf-8') as f:
                json.dump(export, f, indent=2, ensure_ascii=False)
        except Exception as e:
            raise Exception(f"Failed to write JSON file: {e}")

    def _print_stats(self):
        """Print conversion statistics"""
        print("\n" + "="*50)
        print("Conversion Statistics:")
        print("="*50)
        print(f"Videos:    {self.stats['videos']}")
        print(f"Channels:  {self.stats['channels']}")
        print(f"Playlists: {self.stats['playlists']}")
        print(f"Folders:   {self.stats['folders']}")
        print(f"Errors:    {self.stats['errors']}")
        print("="*50)


def find_tartube_database() -> Optional[Path]:
    """
    Try to find Tartube database in default locations

    Returns:
        Path to tartube.db or None if not found
    """
    home = Path.home()

    # Common Tartube data directory locations
    locations = [
        home / 'tartube-data' / 'tartube.db',
        home / '.tartube' / 'tartube.db',
        home / 'Documents' / 'tartube-data' / 'tartube.db',
    ]

    for location in locations:
        if location.exists():
            return location

    return None


def main():
    """Main entry point"""
    print("Tartube Database Converter")
    print("="*50)

    # Parse command line arguments
    if len(sys.argv) < 2:
        print("Usage: python convert_tartube_db.py <tartube.db> [output.json]")
        print("\nTrying to find Tartube database automatically...")

        auto_db = find_tartube_database()
        if auto_db:
            print(f"Found database: {auto_db}")
            pickle_path = str(auto_db)
            json_path = "tartube_export.json"
        else:
            print("ERROR: Could not find Tartube database")
            print("Please specify the path manually:")
            print("  python convert_tartube_db.py <path/to/tartube.db> [output.json]")
            sys.exit(1)
    else:
        pickle_path = sys.argv[1]
        json_path = sys.argv[2] if len(sys.argv) > 2 else "tartube_export.json"

    # Validate input file
    if not os.path.exists(pickle_path):
        print(f"ERROR: File not found: {pickle_path}")
        sys.exit(1)

    # Create converter and run
    converter = TartubeConverter(pickle_path, json_path)
    success = converter.convert()

    sys.exit(0 if success else 1)


if __name__ == '__main__':
    main()
