using System;
using FluentAssertions;
using MakeItOffline.Avalonia.ViewModels;
using Xunit;

namespace MakeItOffline.Tests.ViewModels;

public class LibraryNearDateFilterTests
{
    [Fact]
    public void ApplyNearDate_Uploaded_SetsUploadedWindowAndRaisesFiltersChanged()
    {
        var vm = new LibraryFiltersViewModel();
        var changed = false;
        vm.FiltersChanged += (_, _) => changed = true;

        vm.CanApplyNearDate.Should().BeFalse();

        vm.NearDate = new DateTimeOffset(2025, 6, 15, 0, 0, 0, TimeSpan.Zero);
        vm.NearDateDays = 5;
        vm.NearDateField = "Uploaded";

        vm.CanApplyNearDate.Should().BeTrue();
        vm.ApplyNearDateCommand.Execute(null);

        changed.Should().BeTrue();
        vm.Applied.UploadedAfter.Should().Be(new DateTime(2025, 6, 10));
        vm.Applied.UploadedBefore.Should().Be(new DateTime(2025, 6, 20));
        vm.Applied.DownloadedAfter.Should().BeNull();
        vm.Applied.DownloadedBefore.Should().BeNull();
        vm.ActiveCount.Should().Be(1);
    }

    [Fact]
    public void ApplyNearDate_Downloaded_SetsDownloadedWindowAndClearsUploadedRange()
    {
        var vm = new LibraryFiltersViewModel
        {
            UploadedAfter = new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero),
            NearDate = new DateTimeOffset(2025, 3, 1, 0, 0, 0, TimeSpan.Zero),
            NearDateDays = 3,
            NearDateField = "Downloaded"
        };

        vm.ApplyNearDateCommand.Execute(null);

        vm.Applied.DownloadedAfter.Should().Be(new DateTime(2025, 2, 26));
        vm.Applied.DownloadedBefore.Should().Be(new DateTime(2025, 3, 4));
        vm.Applied.UploadedAfter.Should().BeNull();
        vm.Applied.UploadedBefore.Should().BeNull();

        vm.ResetCommand.Execute(null);
        vm.NearDate.Should().BeNull();
        vm.Applied.DownloadedAfter.Should().BeNull();
    }
}
