using System;
using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using Xunit;

namespace MakeItOffline.Tests.Models;

/// <summary>
/// Unit tests for BandwidthSettings model
/// </summary>
public class BandwidthSettingsTests
{
    [Fact]
    public void Constructor_ShouldInitializeWithDefaults()
    {
        // Act
        var settings = new BandwidthSettings();

        // Assert
        settings.LimitEnabled.Should().BeFalse();
        settings.LimitKbps.Should().Be(1024); // Default 1 MB/s
        settings.ScheduleEnabled.Should().BeFalse();
        settings.ScheduleStart.Should().Be(TimeSpan.Zero);
        settings.ScheduleEnd.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public void LimitEnabled_ShouldBeSettable()
    {
        // Arrange
        var settings = new BandwidthSettings();

        // Act
        settings.LimitEnabled = true;

        // Assert
        settings.LimitEnabled.Should().BeTrue();
    }

    [Theory]
    [InlineData(128)]   // 128 KB/s
    [InlineData(512)]   // 512 KB/s
    [InlineData(1024)]  // 1 MB/s
    [InlineData(5120)]  // 5 MB/s
    [InlineData(10240)] // 10 MB/s
    public void LimitKbps_ShouldAcceptValidValues(int kbps)
    {
        // Arrange
        var settings = new BandwidthSettings();

        // Act
        settings.LimitKbps = kbps;

        // Assert
        settings.LimitKbps.Should().Be(kbps);
    }

    [Fact]
    public void ScheduleEnabled_ShouldBeSettable()
    {
        // Arrange
        var settings = new BandwidthSettings();

        // Act
        settings.ScheduleEnabled = true;

        // Assert
        settings.ScheduleEnabled.Should().BeTrue();
    }

    [Fact]
    public void ScheduleTimes_ShouldBeSettable()
    {
        // Arrange
        var settings = new BandwidthSettings();
        var startTime = new TimeSpan(9, 0, 0);  // 9:00 AM
        var endTime = new TimeSpan(17, 0, 0);   // 5:00 PM

        // Act
        settings.ScheduleStart = startTime;
        settings.ScheduleEnd = endTime;

        // Assert
        settings.ScheduleStart.Should().Be(startTime);
        settings.ScheduleEnd.Should().Be(endTime);
    }

    [Fact]
    public void ToYtDlpOptions_WhenDisabled_ShouldReturnEmptyList()
    {
        // Arrange
        var settings = new BandwidthSettings
        {
            LimitEnabled = false,
            LimitKbps = 1024
        };

        // Act
        var options = settings.ToYtDlpOptions();

        // Assert
        options.Should().BeEmpty();
    }

    [Fact]
    public void ToYtDlpOptions_WhenEnabledWithoutSchedule_ShouldReturnLimitRate()
    {
        // Arrange
        var settings = new BandwidthSettings
        {
            LimitEnabled = true,
            LimitKbps = 2048, // 2 MB/s
            ScheduleEnabled = false
        };

        // Act
        var options = settings.ToYtDlpOptions();

        // Assert
        options.Should().ContainInOrder("--limit-rate", "2048K");
    }

    [Fact]
    public void ToYtDlpOptions_WhenEnabledWithScheduleOutsideWindow_ShouldReturnEmptyList()
    {
        // Arrange
        var now = DateTime.Now;
        var settings = new BandwidthSettings
        {
            LimitEnabled = true,
            LimitKbps = 512,
            ScheduleEnabled = true,
            ScheduleStart = now.AddHours(1).TimeOfDay,  // Start in 1 hour
            ScheduleEnd = now.AddHours(2).TimeOfDay     // End in 2 hours
        };

        // Act
        var options = settings.ToYtDlpOptions();

        // Assert
        options.Should().BeEmpty();
    }

    [Fact]
    public void ToYtDlpOptions_WhenEnabledWithScheduleInsideWindow_ShouldReturnLimitRate()
    {
        // Arrange
        var now = DateTime.Now;
        var settings = new BandwidthSettings
        {
            LimitEnabled = true,
            LimitKbps = 1024,
            ScheduleEnabled = true,
            ScheduleStart = now.AddHours(-1).TimeOfDay,  // Started 1 hour ago
            ScheduleEnd = now.AddHours(1).TimeOfDay      // Ends in 1 hour
        };

        // Act
        var options = settings.ToYtDlpOptions();

        // Assert
        options.Should().ContainInOrder("--limit-rate", "1024K");
    }

    [Fact]
    public void ToYtDlpOptions_WithScheduleAcrossMidnight_ShouldHandleCorrectly()
    {
        // Arrange - Schedule from 11 PM to 1 AM (crosses midnight)
        var now = new DateTime(2025, 1, 1, 23, 30, 0); // 11:30 PM
        var settings = new BandwidthSettings
        {
            LimitEnabled = true,
            LimitKbps = 512,
            ScheduleEnabled = true,
            ScheduleStart = new TimeSpan(23, 0, 0),  // 11 PM
            ScheduleEnd = new TimeSpan(1, 0, 0)      // 1 AM
        };

        // Act
        var options = settings.ToYtDlpOptions(now);

        // Assert - Should be within window at 11:30 PM
        options.Should().ContainInOrder("--limit-rate", "512K");
    }

    [Fact]
    public void ToYtDlpOptions_WithScheduleAcrossMidnight_OutsideWindow_ShouldReturnEmpty()
    {
        // Arrange - Schedule from 11 PM to 1 AM (crosses midnight)
        var now = new DateTime(2025, 1, 1, 10, 0, 0); // 10 AM
        var settings = new BandwidthSettings
        {
            LimitEnabled = true,
            LimitKbps = 512,
            ScheduleEnabled = true,
            ScheduleStart = new TimeSpan(23, 0, 0),  // 11 PM
            ScheduleEnd = new TimeSpan(1, 0, 0)      // 1 AM
        };

        // Act
        var options = settings.ToYtDlpOptions(now);

        // Assert - Should be outside window at 10 AM
        options.Should().BeEmpty();
    }

    [Fact]
    public void GetDescription_WhenDisabled_ShouldReturnDisabledMessage()
    {
        // Arrange
        var settings = new BandwidthSettings
        {
            LimitEnabled = false
        };

        // Act
        var description = settings.GetDescription();

        // Assert
        description.Should().Be("Bandwidth limiting disabled");
    }

    [Fact]
    public void GetDescription_WhenEnabledWithoutSchedule_ShouldShowLimit()
    {
        // Arrange
        var settings = new BandwidthSettings
        {
            LimitEnabled = true,
            LimitKbps = 2048,
            ScheduleEnabled = false
        };

        // Act
        var description = settings.GetDescription();

        // Assert
        description.Should().Be("Limited to 2.0 MB/s");
    }

    [Fact]
    public void GetDescription_WhenEnabledWithSchedule_ShouldShowLimitAndSchedule()
    {
        // Arrange
        var settings = new BandwidthSettings
        {
            LimitEnabled = true,
            LimitKbps = 1024,
            ScheduleEnabled = true,
            ScheduleStart = new TimeSpan(9, 0, 0),
            ScheduleEnd = new TimeSpan(17, 0, 0)
        };

        // Act
        var description = settings.GetDescription();

        // Assert
        description.Should().Contain("1.0 MB/s");
        description.Should().Contain("09:00");
        description.Should().Contain("17:00");
    }

    [Fact]
    public void Clone_ShouldCreateDeepCopy()
    {
        // Arrange
        var original = new BandwidthSettings
        {
            LimitEnabled = true,
            LimitKbps = 2048,
            ScheduleEnabled = true,
            ScheduleStart = new TimeSpan(9, 0, 0),
            ScheduleEnd = new TimeSpan(17, 0, 0)
        };

        // Act
        var clone = original.Clone();

        // Assert
        clone.Should().NotBeSameAs(original);
        clone.LimitEnabled.Should().Be(original.LimitEnabled);
        clone.LimitKbps.Should().Be(original.LimitKbps);
        clone.ScheduleEnabled.Should().Be(original.ScheduleEnabled);
        clone.ScheduleStart.Should().Be(original.ScheduleStart);
        clone.ScheduleEnd.Should().Be(original.ScheduleEnd);
    }

    [Fact]
    public void Clone_ModifyingClone_ShouldNotAffectOriginal()
    {
        // Arrange
        var original = new BandwidthSettings
        {
            LimitEnabled = true,
            LimitKbps = 1024
        };
        var clone = original.Clone();

        // Act
        clone.LimitKbps = 2048;
        clone.LimitEnabled = false;

        // Assert
        original.LimitKbps.Should().Be(1024);
        original.LimitEnabled.Should().BeTrue();
    }

    [Theory]
    [InlineData(128, "128.0 KB/s")]
    [InlineData(512, "512.0 KB/s")]
    [InlineData(1024, "1.0 MB/s")]
    [InlineData(2048, "2.0 MB/s")]
    [InlineData(10240, "10.0 MB/s")]
    public void GetDescription_ShouldFormatSpeedCorrectly(int kbps, string expected)
    {
        // Arrange
        var settings = new BandwidthSettings
        {
            LimitEnabled = true,
            LimitKbps = kbps,
            ScheduleEnabled = false
        };

        // Act
        var description = settings.GetDescription();

        // Assert
        description.Should().Contain(expected);
    }

    [Fact]
    public void IsWithinScheduleWindow_WhenScheduleDisabled_ShouldReturnTrue()
    {
        // Arrange
        var settings = new BandwidthSettings
        {
            LimitEnabled = true,
            ScheduleEnabled = false
        };

        // Act
        var result = settings.IsWithinScheduleWindow();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsWithinScheduleWindow_WhenInsideWindow_ShouldReturnTrue()
    {
        // Arrange
        var now = new DateTime(2025, 1, 1, 12, 0, 0); // Noon
        var settings = new BandwidthSettings
        {
            LimitEnabled = true,
            ScheduleEnabled = true,
            ScheduleStart = new TimeSpan(9, 0, 0),   // 9 AM
            ScheduleEnd = new TimeSpan(17, 0, 0)     // 5 PM
        };

        // Act
        var result = settings.IsWithinScheduleWindow(now);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsWithinScheduleWindow_WhenOutsideWindow_ShouldReturnFalse()
    {
        // Arrange
        var now = new DateTime(2025, 1, 1, 20, 0, 0); // 8 PM
        var settings = new BandwidthSettings
        {
            LimitEnabled = true,
            ScheduleEnabled = true,
            ScheduleStart = new TimeSpan(9, 0, 0),   // 9 AM
            ScheduleEnd = new TimeSpan(17, 0, 0)     // 5 PM
        };

        // Act
        var result = settings.IsWithinScheduleWindow(now);

        // Assert
        result.Should().BeFalse();
    }
}
