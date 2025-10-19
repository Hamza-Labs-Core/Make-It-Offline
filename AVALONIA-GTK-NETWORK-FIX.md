# Avalonia GTK File Chooser Network Location Fix

## Problem Statement

GTK file chooser dialogs in Avalonia on Linux **do not show network locations** (SMB shares, SFTP mounts, NFS, etc.) even when they are properly mounted via GVFS. This affects all Avalonia applications on Linux when using native file picker dialogs.

### Impact
- Users cannot browse to network shares in file/folder picker dialogs
- SMB/CIFS shares mounted via GVFS are invisible
- SFTP, NFS, and other network protocols are hidden
- Forces users to manually type network paths instead of browsing

### Affected Files
Users report this issue on:
- Ubuntu 24.04 LTS
- Other GNOME-based Linux distributions
- Any system using GTK3 file choosers

## Root Cause Analysis

### Technical Details

GTK file choosers have a setting `local_only` that controls whether network locations are shown:
- **Default**: `TRUE` (hides network locations)
- **For network support**: Must be set to `FALSE`

**GTK Documentation:**
```c
void gtk_file_chooser_set_local_only (GtkFileChooser *chooser, gboolean local_only);
```
> "Sets whether only local files can be selected in the file selector. If local_only is TRUE (the default), then the selected file or files are guaranteed to be accessible through the operating systems native file system and therefore the application only needs to worry about the filename functions in GtkFileChooser."

### Current Avalonia Implementation

**File**: `src/Avalonia.X11/NativeDialogs/GtkNativeFileDialogs.cs`

Avalonia creates GTK file chooser dialogs but **never calls `gtk_file_chooser_set_local_only()`**, which means it inherits GTK's restrictive default behavior.

Current code flow:
```csharp
IntPtr dlg = gtk_file_chooser_dialog_new(name, IntPtr.Zero, action, IntPtr.Zero);
gtk_window_set_modal(dlg, true);
// Sets multiple selection, filters, buttons, etc.
// BUT NEVER calls gtk_file_chooser_set_local_only()
```

### Precedent from Other Frameworks

**PyQt5** had the identical issue and fixed it the same way:
- **Stack Overflow**: https://stackoverflow.com/questions/42997657/pyqt5-filedialog-show-network-folders
- **Solution**: Call `setOption(QFileDialog.DontUseNativeDialog, False)` and `gtk_file_chooser_set_local_only(false)`

This is a well-known limitation in GTK file choosers that affects multiple UI frameworks.

## Proposed Fix

### Changes Required

The fix requires **two small additions** to Avalonia's GTK file chooser implementation:

#### 1. Add P/Invoke Declaration

**File**: `src/Avalonia.X11/NativeDialogs/Gtk.cs`

Add this P/Invoke declaration with the other GTK file chooser methods:

```csharp
[DllImport(GtkName)]
public static extern void gtk_file_chooser_set_local_only(IntPtr chooser, bool local_only);
```

#### 2. Call After Dialog Creation

**File**: `src/Avalonia.X11/NativeDialogs/GtkNativeFileDialogs.cs`

In the `GtkSystemDialog` class, immediately after creating the dialog, add the call to enable network locations:

```csharp
IntPtr dlg = gtk_file_chooser_dialog_new(name, IntPtr.Zero, action, IntPtr.Zero);
gtk_window_set_modal(dlg, true);
gtk_file_chooser_set_local_only(dlg, false); // ← ADD THIS LINE
```

### Complete Context (GtkNativeFileDialogs.cs)

The change should be made in the dialog creation section:

```csharp
// Before (current code)
IntPtr dlg = gtk_file_chooser_dialog_new(name, IntPtr.Zero, action, IntPtr.Zero);
gtk_window_set_modal(dlg, true);

if (multiSelect)
{
    gtk_file_chooser_set_select_multiple(dlg, true);
}

// After (with fix)
IntPtr dlg = gtk_file_chooser_dialog_new(name, IntPtr.Zero, action, IntPtr.Zero);
gtk_window_set_modal(dlg, true);
gtk_file_chooser_set_local_only(dlg, false); // Enable network locations

if (multiSelect)
{
    gtk_file_chooser_set_select_multiple(dlg, true);
}
```

## Testing Plan

### Prerequisites
- Linux system with GNOME/GTK3
- GVFS installed (`apt install gvfs gvfs-backends`)
- Network share mounted (SMB, SFTP, NFS, etc.)

### Test Steps

1. **Mount a network location:**
   ```bash
   # Example: Mount SMB share
   gio mount smb://server/share

   # Verify it's mounted
   ls ~/Desktop  # Should show network location icon
   ```

2. **Test OpenFileDialog:**
   - Run Avalonia app with file picker
   - Open file dialog
   - Navigate to "Other Locations" or network section
   - **Expected**: Network shares should be visible
   - **Before fix**: Network locations hidden
   - **After fix**: Network locations visible

3. **Test OpenFolderDialog:**
   - Run Avalonia app with folder picker
   - Open folder dialog
   - Navigate to network locations
   - **Expected**: Can browse and select network folders

4. **Test SaveFileDialog:**
   - Run Avalonia app with save dialog
   - Navigate to network location
   - **Expected**: Can save to network shares

### Test Cases

| Test Case | Before Fix | After Fix |
|-----------|------------|-----------|
| Local filesystem browsing | ✅ Works | ✅ Works (unchanged) |
| SMB/CIFS shares via GVFS | ❌ Hidden | ✅ Visible |
| SFTP mounts | ❌ Hidden | ✅ Visible |
| NFS mounts | ❌ Hidden | ✅ Visible |
| UNC paths (//server/share) | ❌ Hidden | ✅ Visible |

### Regression Testing

Verify that existing functionality remains intact:
- Local file browsing still works
- File filters work correctly
- Multiple file selection works
- Initial directory setting works
- Dialog buttons function properly

## Implementation Checklist

- [ ] Fork Avalonia repository
- [ ] Create feature branch: `fix/gtk-network-locations`
- [ ] Add P/Invoke declaration to `Gtk.cs`
- [ ] Call `gtk_file_chooser_set_local_only(dlg, false)` in `GtkNativeFileDialogs.cs`
- [ ] Build Avalonia locally to verify compilation
- [ ] Test with network shares mounted via GVFS
- [ ] Verify local file browsing still works (regression test)
- [ ] Commit with clear message following Avalonia guidelines
- [ ] Create pull request with detailed description
- [ ] Link to this document for context

## PR Submission Guidelines

### Commit Message Format

```
Fix GTK file chooser to show network locations on Linux

GTK file choosers default to local_only=TRUE, which hides network
locations (SMB, SFTP, NFS) mounted via GVFS. This change calls
gtk_file_chooser_set_local_only(FALSE) to enable network browsing.

Fixes browsing to network shares in OpenFileDialog, OpenFolderDialog,
and SaveFileDialog on Linux.

Tested on Ubuntu 24.04 with SMB and SFTP mounts.
```

### PR Title

```
Fix: Enable network location browsing in GTK file chooser dialogs
```

### PR Description Template

```markdown
## Description
Fixes GTK file chooser dialogs to show network locations (SMB, SFTP, NFS) on Linux.

## Problem
GTK file choosers in Avalonia currently hide network locations because they inherit GTK's default `local_only=TRUE` behavior. This prevents users from browsing to GVFS-mounted network shares.

## Solution
- Added `gtk_file_chooser_set_local_only()` P/Invoke declaration to `Gtk.cs`
- Call `gtk_file_chooser_set_local_only(dlg, false)` after dialog creation in `GtkNativeFileDialogs.cs`

## Changes
- `src/Avalonia.X11/NativeDialogs/Gtk.cs`: Added P/Invoke declaration
- `src/Avalonia.X11/NativeDialogs/GtkNativeFileDialogs.cs`: Added call to enable network locations

## Testing
Tested on Ubuntu 24.04 with:
- SMB/CIFS shares mounted via GVFS ✅
- SFTP mounts ✅
- Local file browsing (regression test) ✅

## References
- GTK Documentation: https://docs.gtk.org/gtk3/method.FileChooser.set_local_only.html
- Similar fix in PyQt5: https://stackoverflow.com/questions/42997657/pyqt5-filedialog-show-network-folders

## Impact
- Improves usability for Linux users with network shares
- No breaking changes to existing functionality
- Non-controversial bug fix
```

## Build Instructions (For Local Testing)

### Prerequisites
```bash
# Install .NET SDK
sudo apt install dotnet-sdk-9.0

# Install GTK3 development libraries
sudo apt install libgtk-3-dev

# Install GVFS for testing
sudo apt install gvfs gvfs-backends
```

### Build Avalonia
```bash
# Clone your fork
git clone https://github.com/YOUR_USERNAME/Avalonia.git
cd Avalonia

# Create feature branch
git checkout -b fix/gtk-network-locations

# Make the changes (see "Proposed Fix" above)

# Build Avalonia
./build.sh

# Or use dotnet directly
dotnet build
```

### Test with Make-It-Offline (Optional)

To test the patched Avalonia with Make-It-Offline before submitting PR:

1. **Build Avalonia as NuGet packages:**
   ```bash
   cd Avalonia
   ./build.sh --target Package
   ```

2. **Add local NuGet source in Make-It-Offline:**
   ```bash
   cd Make-It-Offline
   dotnet nuget add source /path/to/Avalonia/artifacts/nuget -n "Local-Avalonia"
   ```

3. **Update Make-It-Offline to use local Avalonia build:**
   Edit `Directory.Packages.props`:
   ```xml
   <PackageVersion Include="Avalonia" Version="11.3.999-local" />
   ```

4. **Test the fix:**
   - Run Make-It-Offline
   - Open Settings > Browse for Download Folder
   - Verify network locations are visible

## References

### GTK Documentation
- **gtk_file_chooser_set_local_only**: https://docs.gtk.org/gtk3/method.FileChooser.set_local_only.html
- **GtkFileChooser**: https://docs.gtk.org/gtk3/iface.FileChooser.html

### Related Issues
- PyQt5 network folder issue: https://stackoverflow.com/questions/42997657/pyqt5-filedialog-show-network-folders
- GVFS integration: https://wiki.gnome.org/Projects/gvfs

### Avalonia Documentation
- Contributing guidelines: https://github.com/AvaloniaUI/Avalonia/blob/master/CONTRIBUTING.md
- Build instructions: https://github.com/AvaloniaUI/Avalonia/blob/master/docs/build.md

## Timeline Expectations

### If submitting PR to Avalonia:
- PR submission: Immediate (once changes are ready)
- Review time: 1-2 weeks (typical for bug fixes)
- Merge time: 2-4 weeks
- Release: Next Avalonia minor/patch version
- Benefit: Fix available to ALL Avalonia users

### If using local fork:
- Immediate: Fix available in Make-It-Offline
- Maintenance: Must track upstream Avalonia changes
- Distribution: Need to package custom Avalonia build

## Recommendation

**Submit PR to upstream Avalonia** because:
1. This is a genuine bug affecting all Linux users
2. The fix is simple, safe, and non-breaking
3. It helps the entire Avalonia community
4. No ongoing maintenance burden
5. Official support once merged

The current workaround (manual path entry with watermarks/tooltips) works fine until the PR is merged.

---

## Document Metadata

- **Created**: 2025-10-16
- **Author**: Make-It-Offline Development Team
- **Purpose**: Guide for submitting GTK network location fix to Avalonia
- **Status**: Ready for implementation
- **Target**: Avalonia 11.4+ or 12.0

## Contact

For questions about this fix or the Make-It-Offline project:
- GitHub: https://github.com/meywd/Make-It-Offline
- Issue tracker: https://github.com/meywd/Make-It-Offline/issues
