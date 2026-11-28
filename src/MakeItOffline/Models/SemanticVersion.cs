using System;
using System.Globalization;

namespace MakeItOffline.Avalonia.Models;

/// <summary>
/// Semantic Versioning 2.0 version value with prerelease precedence comparison.
/// </summary>
public sealed class SemanticVersion : IComparable<SemanticVersion>, IEquatable<SemanticVersion>
{
    public int Major { get; }
    public int Minor { get; }
    public int Patch { get; }
    public string? Prerelease { get; }
    public bool IsPrerelease => !string.IsNullOrEmpty(Prerelease);

    private readonly string[] _prereleaseParts;

    public SemanticVersion(int major, int minor, int patch, string? prerelease = null)
    {
        if (major < 0) throw new ArgumentOutOfRangeException(nameof(major));
        if (minor < 0) throw new ArgumentOutOfRangeException(nameof(minor));
        if (patch < 0) throw new ArgumentOutOfRangeException(nameof(patch));

        Major = major;
        Minor = minor;
        Patch = patch;
        Prerelease = string.IsNullOrWhiteSpace(prerelease) ? null : prerelease.Trim();
        _prereleaseParts = Prerelease == null
            ? Array.Empty<string>()
            : Prerelease.Split('.');
    }

    public static SemanticVersion Parse(string input)
    {
        if (!TryParse(input, out var version) || version == null)
            throw new FormatException($"Invalid semantic version: '{input}'.");
        return version;
    }

    public static bool TryParse(string? input, out SemanticVersion? version)
    {
        version = null;
        if (string.IsNullOrWhiteSpace(input))
            return false;

        var raw = input.Trim();
        if (raw.StartsWith('v') || raw.StartsWith('V'))
            raw = raw[1..];

        if (string.IsNullOrEmpty(raw))
            return false;

        // Strip +build metadata (ignored in precedence per SemVer 2.0)
        var plusIndex = raw.IndexOf('+');
        if (plusIndex >= 0)
            raw = raw[..plusIndex];

        string? prerelease = null;
        var dashIndex = raw.IndexOf('-');
        if (dashIndex >= 0)
        {
            prerelease = raw[(dashIndex + 1)..];
            raw = raw[..dashIndex];
            if (!IsValidPrerelease(prerelease))
                return false;
        }

        var parts = raw.Split('.');
        if (parts.Length is < 3 or > 4)
            return false;

        if (!TryParseNonNegativeInt(parts[0], out var major) ||
            !TryParseNonNegativeInt(parts[1], out var minor) ||
            !TryParseNonNegativeInt(parts[2], out var patch))
        {
            return false;
        }

        // Allow 4-part AssemblyVersion format (e.g., 0.3.4.0)
        if (parts.Length == 4 && !TryParseNonNegativeInt(parts[3], out _))
            return false;

        version = new SemanticVersion(major, minor, patch, prerelease);
        return true;
    }

    private static bool IsValidPrerelease(string prerelease)
    {
        if (string.IsNullOrWhiteSpace(prerelease))
            return false;

        var identifiers = prerelease.Split('.');
        foreach (var id in identifiers)
        {
            if (string.IsNullOrEmpty(id))
                return false;

            var allDigits = true;
            foreach (var ch in id)
            {
                var isDigit = ch is >= '0' and <= '9';
                var isAllowed = isDigit || ch is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or '-';
                if (!isAllowed)
                    return false;
                if (!isDigit)
                    allDigits = false;
            }

            // SemVer 2.0 §9: numeric identifiers MUST NOT include leading zeroes
            if (allDigits && id.Length > 1 && id[0] == '0')
                return false;
        }

        return true;
    }

    private static bool TryParseNonNegativeInt(string text, out int value)
    {
        value = 0;
        if (string.IsNullOrEmpty(text))
            return false;

        foreach (var ch in text)
        {
            if (ch < '0' || ch > '9')
                return false;
        }

        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }

    public int CompareTo(SemanticVersion? other)
    {
        if (other is null) return 1;

        var cmp = Major.CompareTo(other.Major);
        if (cmp != 0) return cmp;

        cmp = Minor.CompareTo(other.Minor);
        if (cmp != 0) return cmp;

        cmp = Patch.CompareTo(other.Patch);
        if (cmp != 0) return cmp;

        // Stable release has higher precedence than a prerelease of the same core version
        if (!IsPrerelease && !other.IsPrerelease) return 0;
        if (!IsPrerelease) return 1;
        if (!other.IsPrerelease) return -1;

        var minLen = Math.Min(_prereleaseParts.Length, other._prereleaseParts.Length);
        for (var i = 0; i < minLen; i++)
        {
            var left = _prereleaseParts[i];
            var right = other._prereleaseParts[i];

            var leftNum = TryParseNonNegativeInt(left, out var leftInt);
            var rightNum = TryParseNonNegativeInt(right, out var rightInt);

            if (leftNum && rightNum)
            {
                cmp = leftInt.CompareTo(rightInt);
                if (cmp != 0) return cmp;
            }
            else if (leftNum != rightNum)
            {
                // Numeric identifiers always have lower precedence than non-numeric identifiers
                return leftNum ? -1 : 1;
            }
            else
            {
                cmp = string.Compare(left, right, StringComparison.Ordinal);
                if (cmp != 0) return cmp;
            }
        }

        return _prereleaseParts.Length.CompareTo(other._prereleaseParts.Length);
    }

    public bool Equals(SemanticVersion? other) => other is not null && CompareTo(other) == 0;

    public override bool Equals(object? obj) => obj is SemanticVersion other && Equals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Major);
        hash.Add(Minor);
        hash.Add(Patch);
        foreach (var part in _prereleaseParts)
        {
            if (TryParseNonNegativeInt(part, out var num))
                hash.Add(num);
            else
                hash.Add(part, StringComparer.Ordinal);
        }
        return hash.ToHashCode();
    }

    public override string ToString() => IsPrerelease ? $"{Major}.{Minor}.{Patch}-{Prerelease}" : $"{Major}.{Minor}.{Patch}";

    public static bool operator <(SemanticVersion? left, SemanticVersion? right) =>
        left is null ? right is not null : left.CompareTo(right) < 0;

    public static bool operator >(SemanticVersion? left, SemanticVersion? right) =>
        left is not null && left.CompareTo(right) > 0;

    public static bool operator <=(SemanticVersion? left, SemanticVersion? right) =>
        left is null || left.CompareTo(right) <= 0;

    public static bool operator >=(SemanticVersion? left, SemanticVersion? right) =>
        left is null ? right is null : left.CompareTo(right) >= 0;

    public static bool operator ==(SemanticVersion? left, SemanticVersion? right) =>
        ReferenceEquals(left, right) || (left is not null && left.Equals(right));

    public static bool operator !=(SemanticVersion? left, SemanticVersion? right) => !(left == right);
}
