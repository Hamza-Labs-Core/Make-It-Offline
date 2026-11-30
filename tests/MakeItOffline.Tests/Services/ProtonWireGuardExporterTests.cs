using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Services.Proton;
using Xunit;

namespace MakeItOffline.Tests.Services;

public sealed class ProtonWireGuardExporterTests
{
    [Fact]
    public async Task ExportPool_ShouldReturnEveryEligibleServerSortedByScoreWithOneKey()
    {
        var transport = new FakeTransport(
            userJson: """{"VPN":{"MaxTier":1,"MaxConnect":10}}""",
            logicalsJson: Logicals(
                Server("Slow", 1, 30, 0, 1, "192.0.2.30", "slow-public", "US"),
                Server("Fast", 0, 10, 0, 1, "192.0.2.10", "fast-public", "CA"),
                Server("Secure", 0, 1, 1, 1, "192.0.2.1", "secure-public", "CH"),
                Server("Tor", 0, 2, 2, 1, "192.0.2.4", "tor-public", "CH"),
                Server("Offline", 0, 2, 0, 0, "192.0.2.2", "offline-public", "US"),
                Server("Paid", 2, 3, 0, 1, "192.0.2.3", "paid-public", "US")
            ));
        transport.Keys.Enqueue(KeyPair(Enumerable.Repeat((byte)1, 32).ToArray(), "client-public-one"));

        var result = await ProtonWireGuardExporter.ExportPoolAsync(transport, createKey: true);

        result.Servers.Select(server => server.Name).Should().Equal("Fast", "Slow");
        result.Servers[0].ExitCountry.Should().Be("CA");
        result.Servers[0].EntryIp.Should().Be("192.0.2.10");
        result.Servers[0].PublicKey.Should().Be("fast-public");
        result.MaxConnections.Should().Be(10);
        result.PrivateKey.Should().Be(ExpectedWireGuardKey(Enumerable.Repeat((byte)1, 32).ToArray()));

        transport.Posts.Should().ContainSingle();
        using var request = JsonDocument.Parse(transport.Posts[0].Body);
        request.RootElement.GetProperty("ClientPublicKey").GetString().Should().Be("client-public-one");
        request.RootElement.GetProperty("Mode").GetString().Should().Be("persistent");
        request.RootElement.GetProperty("DeviceName").GetString().Should().Be("Make-It-Offline");
        // Not bound to one server: Proton's apps register keys without a peer, and the key works everywhere.
        request.RootElement.GetProperty("Features").TryGetProperty("peerName", out _).Should().BeFalse();
        request.RootElement.GetProperty("Features").GetProperty("platform").GetString().Should().Be("Windows");
    }

    [Fact]
    public async Task ExportPool_WhenAKeyIsAlreadyStored_ShouldOnlyRefreshTheServerList()
    {
        var transport = new FakeTransport(
            """{"VPN":{"MaxTier":0}}""",
            Logicals(Server("Fast", 0, 10, 0, 1, "192.0.2.10", "fast-public", "US")));

        var result = await ProtonWireGuardExporter.ExportPoolAsync(transport, createKey: false);

        result.PrivateKey.Should().BeNull();
        result.Servers.Should().ContainSingle();
        result.MaxConnections.Should().Be(1);
        transport.Keys.Should().BeEmpty();
        transport.Posts.Should().BeEmpty();
    }

    [Fact]
    public async Task ExportPool_WithNoUsableServers_ShouldFailWithoutCreatingAKey()
    {
        var transport = new FakeTransport(
            """{"VPN":{"MaxTier":0}}""",
            Logicals(Server("Paid", 2, 10, 0, 1, "192.0.2.10", "paid-public", "US")));

        var act = () => ProtonWireGuardExporter.ExportPoolAsync(transport, createKey: true);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*no WireGuard servers*");
        transport.Posts.Should().BeEmpty();
    }

    [Fact]
    public void ToX25519PrivateKey_ShouldHashOnlyTheSeedOfAPkcs8Key()
    {
        var seed = Enumerable.Range(1, 32).Select(value => (byte)value).ToArray();
        var pkcs8 = Convert.FromHexString("302E020100300506032B657004220420").Concat(seed).ToArray();

        ProtonWireGuardExporter.ToX25519PrivateKey(Convert.ToBase64String(pkcs8))
            .Should().Be(ExpectedWireGuardKey(seed))
            .And.Be(ProtonWireGuardExporter.ToX25519PrivateKey(Convert.ToBase64String(seed)));
    }

    [Fact]
    public void ToX25519PrivateKey_ShouldRejectAnUnknownKeyFormat()
    {
        var act = () => ProtonWireGuardExporter.ToX25519PrivateKey(Convert.ToBase64String(new byte[40]));

        act.Should().Throw<InvalidOperationException>().WithMessage("*unexpected format (40 bytes)*");
    }

    [Fact]
    public async Task ExportPool_ShouldReadLoadFromTheLogicalServer()
    {
        var transport = new FakeTransport(
            """{"VPN":{"MaxTier":0}}""",
            """{"LogicalServers":[{"Name":"US#1","Tier":0,"Status":1,"Features":0,"Score":1,"Load":37,"ExitCountry":"US","Servers":[{"EntryIP":"192.0.2.1","X25519PublicKey":"pub"}]}]}""");

        var result = await ProtonWireGuardExporter.ExportPoolAsync(transport, createKey: false);

        result.Servers.Single().Load.Should().Be(37);
    }

    [Fact]
    public void BuildConfig_ShouldUseProtonsFixedTunnelAddressForEveryServer()
    {
        var config = ProtonWireGuardExporter.BuildConfig("private-key", "US-NY#12", "192.0.2.10", "server-public");

        config.Should().Contain("PrivateKey = private-key")
            .And.Contain("Address = 10.2.0.2/32")
            .And.Contain("DNS = 10.2.0.1")
            .And.Contain("PublicKey = server-public")
            .And.Contain("Endpoint = 192.0.2.10:51820")
            .And.Contain("AllowedIPs = 0.0.0.0/0, ::/0")
            .And.Contain("# US-NY#12");
    }

    private static string KeyPair(byte[] privateKey, string publicKey) => JsonSerializer.Serialize(new
    {
        PrivateKey = $"-----BEGIN PRIVATE KEY-----\n{Convert.ToBase64String(privateKey)}\n-----END PRIVATE KEY-----",
        PublicKey = publicKey
    });

    private static string ExpectedWireGuardKey(byte[] privateKey)
    {
        var key = SHA512.HashData(privateKey)[..32];
        key[0] &= 0xf8;
        key[31] &= 0x7f;
        key[31] |= 0x40;
        return Convert.ToBase64String(key);
    }

    private static string Logicals(params object[] servers) => JsonSerializer.Serialize(new { LogicalServers = servers });

    private static object Server(
        string name,
        int tier,
        int score,
        int features,
        int status,
        string entryIp,
        string publicKey,
        string country = "US") => new
        {
            Name = name,
            ExitCountry = country,
            City = "City",
            Tier = tier,
            Score = score,
            Features = features,
            Status = status,
            Servers = new[]
        {
            new { EntryIP = entryIp, X25519PublicKey = publicKey, Enabled = true, Load = score }
        }
        };

    private sealed class FakeTransport : IProtonApiTransport
    {
        private readonly string _userJson;
        private readonly string _logicalJson;

        public FakeTransport(string userJson, string logicalsJson)
        {
            _userJson = userJson;
            _logicalJson = logicalsJson;
        }

        public Queue<string> Keys { get; } = new();
        public List<(string Path, string Body)> Posts { get; } = new();

        public Task<string> GetAsync(string path, CancellationToken cancellationToken)
        {
            if (path == "vpn/v2")
                return Task.FromResult(_userJson);
            if (path.StartsWith("vpn/v1/logicals", StringComparison.Ordinal))
                return Task.FromResult(_logicalJson);
            if (path == "vpn/v1/certificate/key/EC")
                return Task.FromResult(Keys.Dequeue());
            throw new InvalidOperationException(path);
        }

        public Task<string> PostAsync(string path, object body, CancellationToken cancellationToken)
        {
            Posts.Add((path, JsonSerializer.Serialize(body)));
            return Task.FromResult("{}");
        }
    }
}
