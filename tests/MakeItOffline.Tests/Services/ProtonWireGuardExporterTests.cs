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
    public async Task ExportAsync_ShouldSelectEligibleServersAndCreateMatchingConfigs()
    {
        var transport = new FakeTransport(
            userJson: """{"VPN":{"MaxTier":1}}""",
            logicalsJson: Logicals(
                Server("Slow", 1, 30, 1, 0, "192.0.2.30", "slow-public"),
                Server("Fast", 0, 10, 0, 1, "192.0.2.10", "fast-public"),
                Server("Existing", 0, 5, 0, 1, "192.0.2.5", "existing-public"),
                Server("Secure", 0, 1, 1, 1, "192.0.2.1", "secure-public"),
                Server("Offline", 0, 2, 0, 0, "192.0.2.2", "offline-public"),
                Server("Paid", 2, 3, 0, 1, "192.0.2.3", "paid-public"),
                Server("Second", 1, 20, 0, 1, "192.0.2.20", "second-public")
            ));
        transport.Keys.Enqueue(KeyPair(Enumerable.Repeat((byte)1, 32).ToArray(), "client-public-one"));
        transport.Keys.Enqueue(KeyPair(Enumerable.Repeat((byte)2, 32).ToArray(), "client-public-two"));

        var result = await ProtonWireGuardExporter.ExportAsync(transport, ["Existing"], maximumConfigs: 2);

        result.Select(config => config.ServerName).Should().Equal("Fast", "Second");
        result[0].Content.Should().Contain("Address = 10.2.0.2/32")
            .And.Contain("Endpoint = 192.0.2.10:51820")
            .And.Contain("PublicKey = fast-public")
            .And.Contain("AllowedIPs = 0.0.0.0/0, ::/0")
            .And.Contain($"PrivateKey = {ExpectedWireGuardKey(Enumerable.Repeat((byte)1, 32).ToArray())}");
        result[1].Content.Should().Contain("Address = 10.3.0.2/32")
            .And.Contain("Endpoint = 192.0.2.20:51820")
            .And.Contain("PublicKey = second-public");
        result.Select(config => config.DeviceName).Should().Equal(
            "Make-It-Offline - Fast", "Make-It-Offline - Second");

        transport.Posts.Should().HaveCount(2);
        using var firstRequest = JsonDocument.Parse(transport.Posts[0].Body);
        firstRequest.RootElement.GetProperty("ClientPublicKey").GetString().Should().Be("client-public-one");
        firstRequest.RootElement.GetProperty("Mode").GetString().Should().Be("persistent");
        firstRequest.RootElement.GetProperty("DeviceName").GetString().Should().Be("Make-It-Offline - Fast");
        firstRequest.RootElement.GetProperty("Features").GetProperty("peerIp").GetString().Should().Be("192.0.2.10");
        firstRequest.RootElement.GetProperty("Features").GetProperty("platform").GetString().Should().Be("Windows");
    }

    [Fact]
    public async Task ExportAsync_WhenEveryServerIsAlreadyImported_ShouldNotCreateKeysOrCertificates()
    {
        var transport = new FakeTransport(
            """{"VPN":{"MaxTier":0}}""",
            Logicals(Server("Fast", 0, 10, 0, 1, "192.0.2.10", "fast-public")));

        var result = await ProtonWireGuardExporter.ExportAsync(transport, ["Make-It-Offline - Fast"]);

        result.Should().BeEmpty();
        transport.Keys.Should().BeEmpty();
        transport.Posts.Should().BeEmpty();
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
        string publicKey) => new
        {
            Name = name,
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
