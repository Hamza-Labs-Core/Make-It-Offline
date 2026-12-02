using System;
using System.Collections.Generic;
using System.IO;
using FluentAssertions;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.Services.Secrets;
using Xunit;

namespace MakeItOffline.Tests.Services.Secrets;

/// <summary>
/// Stands in for the Keychain or keyring: keeps secrets in memory by reference, and can be made to fail.
/// </summary>
internal sealed class FakeOsSecretStore(string scheme = "keychain") : ISecretProtector
{
    public Dictionary<string, string> Items { get; } = new();

    public List<string> Deleted { get; } = [];

    public bool Fails { get; set; }

    public string Scheme => scheme;

    public string Protect(string secret)
    {
        if (Fails)
            throw new InvalidOperationException("the store is locked");
        var reference = Guid.NewGuid().ToString("N");
        Items[reference] = secret;
        return reference;
    }

    public string Unprotect(string stored) =>
        Items.TryGetValue(stored, out var secret) ? secret : throw new SecretUnavailableException("not here");

    public void Delete(string stored)
    {
        Deleted.Add(stored);
        Items.Remove(stored);
    }
}

public sealed class SecretStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "MakeItOfflineTests", $"store-{Guid.NewGuid():N}");

    private FileKeyProtector File() => new(Path.Combine(_folder, "credentials.key"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void Protect_ShouldUseThePreferredStoreAndPrefixItsScheme()
    {
        var os = new FakeOsSecretStore();
        var store = new SecretStore(os, File());

        var stored = store.Protect("hunter2");

        stored.Should().StartWith("keychain:").And.NotContain("hunter2");
        os.Items.Should().ContainValue("hunter2");
        store.Unprotect(stored).Should().Be("hunter2");
        store.FallbackWarning.Should().BeNull();
    }

    [Fact]
    public void Protect_WhenTheStoreFails_ShouldFallBackToTheKeyFileAndWarn()
    {
        var store = new SecretStore(new FakeOsSecretStore { Fails = true }, File());

        var stored = store.Protect("hunter2");

        stored.Should().StartWith("aesgcm:");
        store.Unprotect(stored).Should().Be("hunter2");
        store.FallbackWarning.Should().Be(SecretStore.KeyFileWarning);
    }

    [Fact]
    public void Unprotect_AnOldValue_ShouldUseTheOldKey()
    {
        var store = new SecretStore(File(), File());
        var old = LegacyCredentialCipher.Encrypt("from v0.3.17", Environment.MachineName, Environment.UserName);

        SecretStore.IsLegacy(old).Should().BeTrue();
        store.Unprotect(old).Should().Be("from v0.3.17");
    }

    [Fact]
    public void Unprotect_AValueOfAStoreThisComputerLacks_ShouldSaySo()
    {
        var store = new SecretStore(File(), File());

        var act = () => store.Unprotect("keychain:0123456789");

        SecretStore.IsLegacy("keychain:0123456789").Should().BeFalse();
        act.Should().Throw<SecretUnavailableException>();
    }

    [Fact]
    public void Delete_ShouldRemoveTheItemFromTheOsStore()
    {
        var os = new FakeOsSecretStore();
        var store = new SecretStore(os, File());
        var stored = store.Protect("hunter2");

        store.Delete(stored);

        os.Items.Should().BeEmpty();
        os.Deleted.Should().ContainSingle();
    }

    [Fact]
    public void CreateDefault_InTests_ShouldUseTheKeyFileUnderTheTestDataRoot()
    {
        var store = SecretStore.CreateDefault();

        store.PreferredScheme.Should().Be("aesgcm", "tests must never touch the real Keychain, keyring or DPAPI secrets");
        store.Protect("x");
        FileKeyProtector.DefaultKeyFile.Should().StartWith(AppPaths.LocalRoot);
        System.IO.File.Exists(FileKeyProtector.DefaultKeyFile).Should().BeTrue();
    }

    [Fact]
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    public void WindowsDpapi_ShouldRoundTripForThisUser()
    {
        if (!OperatingSystem.IsWindows())
            return;

        // DPAPI keeps nothing outside the value, so this touches no store of the user's
        var protector = new WindowsDpapiProtector();
        var stored = protector.Protect("hunter2");

        protector.Unprotect(stored).Should().Be("hunter2");
        Assert.Throws<SecretUnavailableException>(() => protector.Unprotect(Convert.ToBase64String(new byte[64])));
    }
}
