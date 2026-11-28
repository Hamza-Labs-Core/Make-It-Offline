using System;
using System.Formats.Tar;
using System.IO;
using System.IO.Compression;
using System.Text;
using FluentAssertions;
using MakeItOffline.Avalonia.Services;
using Xunit;

namespace MakeItOffline.Tests.Services;

public class UpdateArchiveExtractorTests : IDisposable
{
    private readonly string _tempDir;

    public UpdateArchiveExtractorTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"mio-extract-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, true);
        }
        catch { }
    }

    [Fact]
    public void Extract_ZipArchive_ShouldExtractNestedFiles()
    {
        var zipPath = Path.Combine(_tempDir, "release.zip");
        using (var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create))
        {
            WriteZipEntry(archive, "MakeItOffline.Avalonia.exe", "fake-exe");
            WriteZipEntry(archive, "tools/convert.py", "print('ok')");
        }

        var dest = Path.Combine(_tempDir, "out-zip");
        UpdateArchiveExtractor.Extract(zipPath, dest);

        File.ReadAllText(Path.Combine(dest, "MakeItOffline.Avalonia.exe")).Should().Be("fake-exe");
        File.ReadAllText(Path.Combine(dest, "tools", "convert.py")).Should().Be("print('ok')");
    }

    [Fact]
    public void Extract_ZipArchiveWithPathTraversal_ShouldThrowSecurityException()
    {
        var zipPath = Path.Combine(_tempDir, "evil.zip");
        using (var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create))
        {
            WriteZipEntry(archive, "../escaped.txt", "pwned");
        }

        var dest = Path.Combine(_tempDir, "out-evil-zip");
        var act = () => UpdateArchiveExtractor.Extract(zipPath, dest);

        act.Should().Throw<InvalidDataException>().WithMessage("*escapes*");
        File.Exists(Path.Combine(_tempDir, "escaped.txt")).Should().BeFalse();
    }

    [Fact]
    public void Extract_TarGzArchive_ShouldExtractNestedFiles()
    {
        var tarGzPath = Path.Combine(_tempDir, "release.tar.gz");
        using (var fileStream = File.Create(tarGzPath))
        using (var gzip = new GZipStream(fileStream, CompressionMode.Compress))
        using (var writer = new TarWriter(gzip))
        {
            WriteTarEntry(writer, "MakeItOffline.Avalonia", "fake-elf");
            WriteTarEntry(writer, "libvlc/osx-arm64/libvlc.dylib", "fake-dylib");
        }

        var dest = Path.Combine(_tempDir, "out-tar");
        UpdateArchiveExtractor.Extract(tarGzPath, dest);

        File.ReadAllText(Path.Combine(dest, "MakeItOffline.Avalonia")).Should().Be("fake-elf");
        File.ReadAllText(Path.Combine(dest, "libvlc", "osx-arm64", "libvlc.dylib")).Should().Be("fake-dylib");
    }

    [Fact]
    public void Extract_TarGzWithPathTraversal_ShouldThrowInvalidDataException()
    {
        var tarGzPath = Path.Combine(_tempDir, "evil.tar.gz");
        using (var fileStream = File.Create(tarGzPath))
        using (var gzip = new GZipStream(fileStream, CompressionMode.Compress))
        using (var writer = new TarWriter(gzip))
        {
            WriteTarEntry(writer, "../../escaped.txt", "pwned");
        }

        var dest = Path.Combine(_tempDir, "out-evil-tar");
        var act = () => UpdateArchiveExtractor.Extract(tarGzPath, dest);

        act.Should().Throw<InvalidDataException>().WithMessage("*escapes*");
        File.Exists(Path.Combine(_tempDir, "escaped.txt")).Should().BeFalse();
    }

    [Fact]
    public void Extract_TarGzWithSymlink_ShouldRejectUnsafeLink()
    {
        var tarGzPath = Path.Combine(_tempDir, "symlink.tar.gz");
        using (var fileStream = File.Create(tarGzPath))
        using (var gzip = new GZipStream(fileStream, CompressionMode.Compress))
        using (var writer = new TarWriter(gzip))
        {
            var entry = new PaxTarEntry(TarEntryType.SymbolicLink, "bad-link")
            {
                LinkName = "/etc/passwd"
            };
            writer.WriteEntry(entry);
        }

        var dest = Path.Combine(_tempDir, "out-symlink");
        var act = () => UpdateArchiveExtractor.Extract(tarGzPath, dest);

        act.Should().Throw<InvalidDataException>().WithMessage("*link*");
    }

    private static void WriteZipEntry(ZipArchive archive, string entryName, string content)
    {
        var entry = archive.CreateEntry(entryName);
        using var stream = entry.Open();
        using var writer = new StreamWriter(stream, Encoding.UTF8);
        writer.Write(content);
    }

    private static void WriteTarEntry(TarWriter writer, string entryName, string content)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        var entry = new PaxTarEntry(TarEntryType.RegularFile, entryName)
        {
            DataStream = new MemoryStream(bytes)
        };
        writer.WriteEntry(entry);
    }
}
