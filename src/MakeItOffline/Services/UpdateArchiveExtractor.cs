using System;
using System.Formats.Tar;
using System.IO;
using System.IO.Compression;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Safely extracts release archives (.zip and .tar.gz) with path traversal protection,
/// symlink/hardlink rejection, and safe Unix permission preservation.
/// </summary>
public static class UpdateArchiveExtractor
{
    private const int UnixPermissionMask = 0x1FF;
    private const int UnixFileTypeMask = 0xF000;
    private const int UnixSymlinkType = 0xA000;

    public static void Extract(string archivePath, string destinationDirectory)
    {
        if (string.IsNullOrWhiteSpace(archivePath))
            throw new ArgumentException("Archive path is required.", nameof(archivePath));
        if (string.IsNullOrWhiteSpace(destinationDirectory))
            throw new ArgumentException("Destination directory is required.", nameof(destinationDirectory));
        if (!File.Exists(archivePath))
            throw new FileNotFoundException("Release archive not found.", archivePath);

        Directory.CreateDirectory(destinationDirectory);
        var normalizedRoot = EnsureTrailingSeparator(Path.GetFullPath(destinationDirectory));

        if (archivePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            ExtractZip(archivePath, normalizedRoot);
        }
        else if (archivePath.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase) ||
                 archivePath.EndsWith(".tgz", StringComparison.OrdinalIgnoreCase))
        {
            ExtractTarGz(archivePath, normalizedRoot);
        }
        else
        {
            throw new NotSupportedException($"Unsupported update archive format: {Path.GetFileName(archivePath)}");
        }
    }

    public static void EnsureExecutablePermissions(string filePath)
    {
        if (OperatingSystem.IsWindows() || !File.Exists(filePath))
            return;

        try
        {
            var mode = File.GetUnixFileMode(filePath);
            mode |= UnixFileMode.UserRead | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute;
            File.SetUnixFileMode(filePath, mode);
        }
        catch
        {
            // Ignore on filesystems that do not support Unix permissions
        }
    }

    private static void ExtractZip(string archivePath, string normalizedRoot)
    {
        using var archive = ZipFile.OpenRead(archivePath);
        foreach (var entry in archive.Entries)
        {
            if (string.IsNullOrEmpty(entry.FullName))
                continue;

            var unixMode = (entry.ExternalAttributes >> 16) & 0xFFFF;
            if ((unixMode & UnixFileTypeMask) == UnixSymlinkType)
            {
                throw new InvalidDataException($"Archive contains unsupported link entry: {entry.FullName}");
            }

            var destinationPath = ResolveSafePath(normalizedRoot, entry.FullName);
            if (destinationPath == null)
                continue;

            if (entry.FullName.EndsWith('/') || entry.FullName.EndsWith('\\'))
            {
                Directory.CreateDirectory(destinationPath);
                continue;
            }

            var parentDir = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(parentDir))
                Directory.CreateDirectory(parentDir);

            entry.ExtractToFile(destinationPath, overwrite: true);

            if (!OperatingSystem.IsWindows() && unixMode != 0)
            {
                var permissions = (UnixFileMode)(unixMode & UnixPermissionMask);
                if (permissions != UnixFileMode.None)
                {
                    try { File.SetUnixFileMode(destinationPath, permissions); }
                    catch { }
                }
            }
        }
    }

    private static void ExtractTarGz(string archivePath, string normalizedRoot)
    {
        using var fileStream = File.OpenRead(archivePath);
        using var gzipStream = new GZipStream(fileStream, CompressionMode.Decompress);
        using var tarReader = new TarReader(gzipStream);

        while (tarReader.GetNextEntry() is { } entry)
        {
            if (string.IsNullOrWhiteSpace(entry.Name))
                continue;

            if (entry.EntryType is TarEntryType.SymbolicLink or TarEntryType.HardLink)
            {
                throw new InvalidDataException($"Archive contains unsupported link entry: {entry.Name}");
            }

            if (entry.EntryType is TarEntryType.GlobalExtendedAttributes or TarEntryType.ExtendedAttributes)
                continue;

            var destinationPath = ResolveSafePath(normalizedRoot, entry.Name);
            if (destinationPath == null)
                continue;

            if (entry.EntryType == TarEntryType.Directory)
            {
                Directory.CreateDirectory(destinationPath);
                continue;
            }

            if (entry.EntryType is not (TarEntryType.RegularFile or TarEntryType.V7RegularFile or TarEntryType.ContiguousFile))
            {
                throw new InvalidDataException($"Archive contains unsupported entry type '{entry.EntryType}': {entry.Name}");
            }

            var parentDir = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(parentDir))
                Directory.CreateDirectory(parentDir);

            using (var output = File.Create(destinationPath))
            {
                entry.DataStream?.CopyTo(output);
            }

            if (!OperatingSystem.IsWindows())
            {
                // Strip setuid/setgid/sticky bits and keep only rwx permissions
                var safeMode = entry.Mode & (UnixFileMode)UnixPermissionMask;
                if (safeMode != UnixFileMode.None)
                {
                    try { File.SetUnixFileMode(destinationPath, safeMode); }
                    catch { }
                }
            }
        }
    }

    private static string? ResolveSafePath(string normalizedRoot, string entryName)
    {
        var relative = entryName.Replace('\\', '/').TrimStart('/');
        if (string.IsNullOrWhiteSpace(relative) || relative is "." or "./")
            return null;

        var combined = Path.GetFullPath(Path.Combine(normalizedRoot, relative));
        var rootWithoutSlash = Path.TrimEndingDirectorySeparator(normalizedRoot);
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        if (string.Equals(combined, rootWithoutSlash, comparison))
            return null;

        if (!combined.StartsWith(normalizedRoot, comparison))
        {
            throw new InvalidDataException($"Archive entry '{entryName}' escapes destination directory.");
        }

        return combined;
    }

    private static string EnsureTrailingSeparator(string path) =>
        path.EndsWith(Path.DirectorySeparatorChar) ? path : path + Path.DirectorySeparatorChar;
}
