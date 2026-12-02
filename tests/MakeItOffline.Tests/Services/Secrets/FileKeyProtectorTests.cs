using System;
using System.IO;
using FluentAssertions;
using MakeItOffline.Avalonia.Services.Secrets;
using Xunit;

namespace MakeItOffline.Tests.Services.Secrets;

public sealed class FileKeyProtectorTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "MakeItOfflineTests", $"keys-{Guid.NewGuid():N}");

    private string KeyFile => Path.Combine(_folder, "keys", "credentials.key");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void Protect_ShouldRoundTrip()
    {
        var protector = new FileKeyProtector(KeyFile);

        var stored = protector.Protect("pässwörd 123!");

        stored.Should().NotContain("pässwörd");
        protector.Unprotect(stored).Should().Be("pässwörd 123!");
        new FileKeyProtector(KeyFile).Unprotect(stored).Should().Be("pässwörd 123!", "the key is kept in its file");
    }

    [Fact]
    public void Protect_TwiceTheSameValue_ShouldDiffer()
    {
        var protector = new FileKeyProtector(KeyFile);

        protector.Protect("same").Should().NotBe(protector.Protect("same"), "every value gets its own nonce");
    }

    [Fact]
    public void Unprotect_ATamperedValue_ShouldFail()
    {
        var protector = new FileKeyProtector(KeyFile);
        var bytes = Convert.FromBase64String(protector.Protect("secret"));
        bytes[^1] ^= 0x55;

        var act = () => protector.Unprotect(Convert.ToBase64String(bytes));

        act.Should().Throw<SecretUnavailableException>().Which.Message.Should().NotContain("secret value");
    }

    [Fact]
    public void Unprotect_WithAnotherKey_ShouldFail()
    {
        var stored = new FileKeyProtector(KeyFile).Protect("secret");
        File.Delete(KeyFile);

        var act = () => new FileKeyProtector(KeyFile).Unprotect(stored);

        act.Should().Throw<SecretUnavailableException>();
    }

    [Fact]
    public void KeyFile_ShouldBeReadableByTheUserOnly()
    {
        new FileKeyProtector(KeyFile).Protect("secret");

        File.Exists(KeyFile).Should().BeTrue();
        new FileInfo(KeyFile).Length.Should().Be(32);
        if (!OperatingSystem.IsWindows())
            File.GetUnixFileMode(KeyFile).Should().Be(UnixFileMode.UserRead | UnixFileMode.UserWrite);
    }
}
