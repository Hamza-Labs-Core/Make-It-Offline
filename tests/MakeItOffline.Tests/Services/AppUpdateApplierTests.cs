using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;
using Xunit;

namespace MakeItOffline.Tests.Services;

public class AppUpdateApplierTests : IDisposable
{
    private readonly string _tempDir;

    public AppUpdateApplierTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"mio-applier-tests-{Guid.NewGuid():N}");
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
    public async Task ApplyAsync_ShouldReplaceExistingFilesAddNewFilesWriteMarkerAndLog()
    {
        var sourceDir = Directory.CreateDirectory(Path.Combine(_tempDir, "staging", "extracted")).FullName;
        var targetDir = Directory.CreateDirectory(Path.Combine(_tempDir, "install")).FullName;
        var resultFile = Path.Combine(_tempDir, "update-result.json");
        var logFile = Path.Combine(_tempDir, "updater.log");

        // Existing installation
        File.WriteAllText(Path.Combine(targetDir, "MakeItOffline.Avalonia.exe"), "old-binary");
        Directory.CreateDirectory(Path.Combine(targetDir, "tools"));
        File.WriteAllText(Path.Combine(targetDir, "tools", "helper.py"), "old-helper");
        File.WriteAllText(Path.Combine(targetDir, "user-custom.txt"), "keep-me");

        // Staged new release
        File.WriteAllText(Path.Combine(sourceDir, "MakeItOffline.Avalonia.exe"), "new-binary");
        Directory.CreateDirectory(Path.Combine(sourceDir, "tools"));
        File.WriteAllText(Path.Combine(sourceDir, "tools", "helper.py"), "new-helper");
        Directory.CreateDirectory(Path.Combine(sourceDir, "libvlc"));
        File.WriteAllText(Path.Combine(sourceDir, "libvlc", "new.dll"), "new-lib");

        var options = new AppUpdateApplyOptions
        {
            ParentPid = -1,
            SourceDirectory = sourceDir,
            TargetDirectory = targetDir,
            ExecutableName = "MakeItOffline.Avalonia.exe",
            TargetVersion = "0.3.4-beta",
            FromVersion = "0.3.3-beta",
            ResultFilePath = resultFile,
            LogFilePath = logFile,
            NoRelaunch = true
        };

        var exitCode = await AppUpdateApplier.ApplyAsync(options);

        exitCode.Should().Be(0);
        File.ReadAllText(Path.Combine(targetDir, "MakeItOffline.Avalonia.exe")).Should().Be("new-binary");
        File.ReadAllText(Path.Combine(targetDir, "tools", "helper.py")).Should().Be("new-helper");
        File.ReadAllText(Path.Combine(targetDir, "libvlc", "new.dll")).Should().Be("new-lib");
        File.ReadAllText(Path.Combine(targetDir, "user-custom.txt")).Should().Be("keep-me");

        File.Exists(resultFile).Should().BeTrue();
        var marker = JsonSerializer.Deserialize<AppUpdateApplyResult>(File.ReadAllText(resultFile));
        marker.Should().NotBeNull();
        marker!.Success.Should().BeTrue();
        marker.TargetVersion.Should().Be("0.3.4-beta");
        marker.FromVersion.Should().Be("0.3.3-beta");

        File.Exists(logFile).Should().BeTrue();
        File.ReadAllText(logFile).Should().Contain("0.3.4-beta").And.Contain("succeeded");
    }

    [Fact]
    public async Task ApplyAsync_WhenCopyFailsMidway_ShouldRollbackAndRecordFailureMarker()
    {
        var sourceDir = Directory.CreateDirectory(Path.Combine(_tempDir, "staging", "extracted")).FullName;
        var targetDir = Directory.CreateDirectory(Path.Combine(_tempDir, "install")).FullName;
        var resultFile = Path.Combine(_tempDir, "update-result.json");
        var logFile = Path.Combine(_tempDir, "updater.log");

        // Existing installation
        File.WriteAllText(Path.Combine(targetDir, "a-first.bin"), "original-a");
        File.WriteAllText(Path.Combine(targetDir, "z-locked.bin"), "original-z");

        // Staged release: updates a-first, adds b-new, and updates z-locked (which we'll force to fail)
        File.WriteAllText(Path.Combine(sourceDir, "a-first.bin"), "new-a");
        File.WriteAllText(Path.Combine(sourceDir, "b-new.bin"), "brand-new-b");
        File.WriteAllText(Path.Combine(sourceDir, "z-locked.bin"), "new-z");

        var options = new AppUpdateApplyOptions
        {
            ParentPid = -1,
            SourceDirectory = sourceDir,
            TargetDirectory = targetDir,
            ExecutableName = "a-first.bin",
            TargetVersion = "0.3.4-beta",
            FromVersion = "0.3.3-beta",
            ResultFilePath = resultFile,
            LogFilePath = logFile,
            NoRelaunch = true,
            RetryDelayMs = 1,
            CopyRetryCount = 1,
            CopyFileOverride = (src, dst) =>
            {
                if (Path.GetFileName(dst) == "z-locked.bin")
                    throw new IOException("Simulated locked file");
                File.Copy(src, dst, overwrite: true);
            }
        };

        var exitCode = await AppUpdateApplier.ApplyAsync(options);

        exitCode.Should().NotBe(0);
        // Existing files restored to pre-update contents
        File.ReadAllText(Path.Combine(targetDir, "a-first.bin")).Should().Be("original-a");
        File.ReadAllText(Path.Combine(targetDir, "z-locked.bin")).Should().Be("original-z");
        // Newly added file removed during rollback
        File.Exists(Path.Combine(targetDir, "b-new.bin")).Should().BeFalse();

        // Failure marker written
        var marker = JsonSerializer.Deserialize<AppUpdateApplyResult>(File.ReadAllText(resultFile));
        marker.Should().NotBeNull();
        marker!.Success.Should().BeFalse();
        marker.ErrorMessage.Should().Contain("Simulated locked file");

        // Log contains rollback trace
        File.ReadAllText(logFile).Should().Contain("Rollback").And.Contain("Simulated locked file");
    }

    [Fact]
    public void ParseArgs_ShouldRoundTripCommandLineArguments()
    {
        var original = new AppUpdateApplyOptions
        {
            ParentPid = 4242,
            SourceDirectory = @"C:\Temp\My Staging\extracted",
            TargetDirectory = @"C:\Apps\Make It Offline",
            ExecutableName = "MakeItOffline.Avalonia.exe",
            TargetVersion = "0.3.4-beta",
            FromVersion = "0.3.3-beta",
            ResultFilePath = @"C:\Temp\update-result.json",
            LogFilePath = @"C:\Temp\updater.log",
            NoRelaunch = true
        };

        var args = original.ToArguments();
        var parsed = AppUpdateApplyOptions.TryParse(args, out var result);

        parsed.Should().BeTrue();
        result.Should().NotBeNull();
        result!.ParentPid.Should().Be(4242);
        result.SourceDirectory.Should().Be(original.SourceDirectory);
        result.TargetDirectory.Should().Be(original.TargetDirectory);
        result.ExecutableName.Should().Be(original.ExecutableName);
        result.TargetVersion.Should().Be("0.3.4-beta");
        result.FromVersion.Should().Be("0.3.3-beta");
        result.ResultFilePath.Should().Be(original.ResultFilePath);
        result.LogFilePath.Should().Be(original.LogFilePath);
        result.NoRelaunch.Should().BeTrue();
    }

    [Theory]
    [InlineData(@"C:\Windows\System32\cmd.exe")]
    [InlineData("../evil.exe")]
    [InlineData("sub/app.exe")]
    public void TryParse_WithUnsafeExecutableName_ShouldReject(string unsafeExe)
    {
        var args = new[]
        {
            "--apply-update",
            "--pid", "-1",
            "--source", @"C:\staging\extracted",
            "--target", @"C:\install",
            "--exe", unsafeExe,
            "--version", "0.3.4-beta",
            "--result-file", @"C:\staging\result.json",
            "--log", @"C:\staging\updater.log"
        };

        AppUpdateApplyOptions.TryParse(args, out _).Should().BeFalse();
    }
}
