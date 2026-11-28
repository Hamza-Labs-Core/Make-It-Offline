using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using Xunit;

namespace MakeItOffline.Tests.Models;

public class SemanticVersionTests
{
    [Theory]
    [InlineData("0.3.4", 0, 3, 4, null)]
    [InlineData("v0.3.4", 0, 3, 4, null)]
    [InlineData("V1.2.3", 1, 2, 3, null)]
    [InlineData("0.3.4-beta", 0, 3, 4, "beta")]
    [InlineData("v0.3.4-beta.1", 0, 3, 4, "beta.1")]
    [InlineData("0.3.4-beta+abc1234", 0, 3, 4, "beta")]
    [InlineData("1.0.0+20261128", 1, 0, 0, null)]
    [InlineData("0.3.4.0", 0, 3, 4, null)]
    public void TryParse_WithValidVersions_ShouldParseComponents(
        string input, int major, int minor, int patch, string? prerelease)
    {
        var ok = SemanticVersion.TryParse(input, out var version);

        ok.Should().BeTrue();
        version.Should().NotBeNull();
        version!.Major.Should().Be(major);
        version.Minor.Should().Be(minor);
        version.Patch.Should().Be(patch);
        version.Prerelease.Should().Be(prerelease);
        version.IsPrerelease.Should().Be(!string.IsNullOrEmpty(prerelease));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-a-version")]
    [InlineData("v")]
    [InlineData("1.2")]
    [InlineData("1.2.x")]
    [InlineData("-1.0.0")]
    [InlineData("1.0.0-beta..1")]
    [InlineData("1.0.0-01")]
    public void TryParse_WithInvalidVersions_ShouldReturnFalse(string? input)
    {
        SemanticVersion.TryParse(input, out var version).Should().BeFalse();
        version.Should().BeNull();
    }

    [Theory]
    [InlineData("0.3.3-beta", "0.3.4-beta")]
    [InlineData("0.3.4-alpha", "0.3.4-beta")]
    [InlineData("0.3.4-beta", "0.3.4-beta.1")]
    [InlineData("0.3.4-beta.2", "0.3.4-beta.10")]
    [InlineData("0.3.4-beta", "0.3.4-rc.1")]
    [InlineData("0.3.4-beta", "0.3.4")]
    [InlineData("0.3.4", "0.4.0-beta")]
    [InlineData("0.9.9", "1.0.0-alpha")]
    [InlineData("1.0.0-alpha.1", "1.0.0-alpha.beta")]
    public void CompareTo_ShouldFollowSemVer2Precedence(string lower, string higher)
    {
        var vLow = SemanticVersion.Parse(lower);
        var vHigh = SemanticVersion.Parse(higher);

        vLow.CompareTo(vHigh).Should().BeLessThan(0);
        vHigh.CompareTo(vLow).Should().BeGreaterThan(0);
        (vLow < vHigh).Should().BeTrue();
        (vHigh > vLow).Should().BeTrue();
    }

    [Theory]
    [InlineData("0.3.4-beta", "v0.3.4-beta")]
    [InlineData("0.3.4-beta+commit1", "0.3.4-beta+commit2")]
    [InlineData("1.2.3", "1.2.3.0")]
    public void Equality_ShouldIgnorePrefixAndBuildMetadata(string left, string right)
    {
        var v1 = SemanticVersion.Parse(left);
        var v2 = SemanticVersion.Parse(right);

        v1.CompareTo(v2).Should().Be(0);
        v1.Should().Be(v2);
        v1.GetHashCode().Should().Be(v2.GetHashCode());
    }
}
