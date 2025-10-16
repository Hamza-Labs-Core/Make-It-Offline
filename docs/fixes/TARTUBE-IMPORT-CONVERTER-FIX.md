# Tartube Import Converter Script Fix

## Issue

When attempting to import a Tartube database (`.db` file) through the application UI, users encountered an error message displayed in red:

> **"Tartube converter script (convert_tartube_db.py) not found. Please reinstall the application or ensure the tools directory is present."**

## Root Cause

The Python converter script (`tools/convert_tartube_db.py`) was not being copied to the build output directory during compilation. The `TartubeImportCoordinator` class looks for the script at runtime in these locations relative to the application executable:

1. `tools/convert_tartube_db.py`
2. `../tools/convert_tartube_db.py`
3. `../../tools/convert_tartube_db.py`

However, when running with `dotnet run` or after building, the script wasn't present in any of these locations.

## Solution

Added MSBuild configuration to automatically copy the `tools` folder to the output directory during build.

### Changes Made

**File**: [src/MakeItOffline/MakeItOffline.Avalonia.csproj](../../src/MakeItOffline/MakeItOffline.Avalonia.csproj)

Added the following ItemGroup after line 14:

```xml
<!-- Copy tools folder (Python converter scripts) to output directory -->
<ItemGroup>
  <None Include="..\..\tools\**\*" Link="tools\%(RecursiveDir)%(Filename)%(Extension)">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
</ItemGroup>
```

This configuration:
- Includes all files in the `tools` folder (two levels up from the project directory)
- Copies them to the `tools` subfolder in the build output directory
- Uses `PreserveNewest` to avoid unnecessary copying when files haven't changed

## Verification

After the fix, the `tools` folder is properly copied to the build output:

```
src/MakeItOffline/bin/Debug/net9.0/tools/
├── convert_tartube_db.py       ← Python converter script
├── create-all-issues.sh
└── create-github-issues.sh
```

The application can now find and execute the converter script when importing Tartube databases.

## Testing

To verify the fix:

1. Build the project: `dotnet build src/MakeItOffline/MakeItOffline.Avalonia.csproj`
2. Verify the tools folder exists: `ls src/MakeItOffline/bin/Debug/net9.0/tools/`
3. Run the application and navigate to the Tartube import form
4. Select a Tartube `.db` file and click "Next"
5. The converter should now work (requires Python 3.6+ installed on the system)

## Related Code

- [TartubeImportCoordinator.cs:248-269](../../src/MakeItOffline/Services/Import/TartubeImportCoordinator.cs#L248-L269) - Script location search logic
- [TartubeImportCoordinator.cs:175-243](../../src/MakeItOffline/Services/Import/TartubeImportCoordinator.cs#L175-L243) - Converter script execution
- [tools/convert_tartube_db.py](../../tools/convert_tartube_db.py) - Python converter script

## Requirements

For Tartube database import to work, users must have:
- **Python 3.6+** installed and available in PATH
- The Tartube `.db` file (pickle format)

If Python is not available, users can alternatively export JSON directly from Tartube:
- File > Database preferences > Dump database to JSON

## Date Fixed

October 15, 2025
