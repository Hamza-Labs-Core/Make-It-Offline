using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.ViewModels;
using Xunit;

namespace MakeItOffline.Tests.Services;

/// <summary>Free space per drive and the "pause before a drive fills up" rule (issue plan 02, story 10).</summary>
public class DriveSpaceTests
{
    private const long Gb = 1024L * 1024 * 1024;

    /// <summary>Drives by root (any OS: roots are matched as text); a null free space is a drive that is not available.</summary>
    internal sealed class FakeDrives(params (string Root, long? Free)[] drives) : IDriveInfoProvider
    {
        public List<string> Asked { get; } = new();

        public DriveSpace? Get(string root)
        {
            Asked.Add(root);
            var drive = drives.FirstOrDefault(d => string.Equals(d.Root, root, StringComparison.OrdinalIgnoreCase));
            return drive.Free is { } free ? new DriveSpace(root, free, 1000 * Gb) : null;
        }

        public string? RootOf(string path) => drives
            .Select(d => d.Root)
            .Where(r => path.StartsWith(r, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(r => r.Length)
            .FirstOrDefault();
    }

    [Fact]
    public void Drives_ShouldGroupFoldersByDriveAndReadEachDriveOnce()
    {
        var provider = new FakeDrives(("C:\\", 50 * Gb), ("D:\\", 5 * Gb));

        var drives = DiskSpace.Drives(
            ["C:\\Videos\\Make-It-Offline", "d:\\Channels\\One", "D:\\Channels\\Two", "D:\\Channels\\Two", null, "relative\\folder"],
            provider);

        drives.Should().HaveCount(2);
        drives[0].Root.Should().Be("C:\\");
        drives[0].Folders.Should().Equal("C:\\Videos\\Make-It-Offline");
        drives[0].SpaceText.Should().Be("50.0 GB free of 1000.0 GB");
        drives[1].Folders.Should().Equal("d:\\Channels\\One", "D:\\Channels\\Two");
        provider.Asked.Should().HaveCount(2, "each drive is read once");
    }

    [Fact]
    public void Drives_ShouldReportADriveThatIsNotAvailable_NeverAsFullOrEmpty()
    {
        var drives = DiskSpace.Drives(["O:\\Tartube\\Channel"], new FakeDrives(("O:\\", null)));

        drives.Should().ContainSingle();
        drives[0].IsAvailable.Should().BeFalse();
        drives[0].SpaceText.Should().Be("Not available");
    }

    [Fact]
    public void BelowLimit_ShouldUseTheDriveOfTheOutputFolder()
    {
        var provider = new FakeDrives(("C:\\", 50 * Gb), ("E:\\", 1 * Gb));

        DiskSpace.BelowLimit("E:\\Channel\\%(title)s.%(ext)s", 2, provider)!.Root.Should().Be("E:\\");
        DiskSpace.BelowLimit("C:\\Videos\\%(title)s.%(ext)s", 2, provider).Should().BeNull();
        DiskSpace.BelowLimit("E:\\Channel", 0, provider).Should().BeNull("0 turns the limit off");
        DiskSpace.BelowLimit("X:\\Gone", 2, provider).Should().BeNull("a drive that is not there is handled by the drive check, not as full");
        DiskSpace.BelowLimit("E:\\Channel", 0.5, provider).Should().BeNull("1 GB is above half a GB");
    }

    [Fact]
    public void LowSpaceMessage_ShouldNameTheDriveItsFreeSpaceAndTheLimit()
    {
        DiskSpace.LowSpaceMessage(new DriveSpace("E:\\", Gb + Gb / 2, 10 * Gb), 2)
            .Should().StartWith("Not enough free space on E:\\: 1.5 GB free, downloads pause below 2 GB.");
    }

    [Fact]
    public void SystemProvider_ShouldUseTheFakeFreeSpaceOfTheTestsAndCallAMissingDriveNotAvailable()
    {
        var root = Path.GetPathRoot(Path.GetTempPath())!;

        var space = SystemDriveInfoProvider.Instance.Get(root);

        space.Should().NotBeNull();
        space!.FreeBytes.Should().Be(100000 * Gb, "the test module sets the fake free space");
        SystemDriveInfoProvider.Instance.Get("").Should().BeNull();
    }

    [Fact]
    public void StatusBar_ShouldShowTheFreeSpaceOnlyUnderTwiceTheLimit()
    {
        StatusBarViewModel.LowDiskSpaceLabel(new DriveSpace("C:\\", 3 * Gb, 100 * Gb), 2).Should().Be("C:\\ 3.0 GB free");
        StatusBarViewModel.LowDiskSpaceLabel(new DriveSpace("C:\\", 5 * Gb, 100 * Gb), 2).Should().BeEmpty();
        StatusBarViewModel.LowDiskSpaceLabel(new DriveSpace("C:\\", 0, 100 * Gb), 0).Should().BeEmpty("the limit is off");
        StatusBarViewModel.LowDiskSpaceLabel(null, 2).Should().BeEmpty("a drive that is not available is not shown as full");
    }
}
