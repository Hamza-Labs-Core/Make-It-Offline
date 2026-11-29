using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace MakeItOffline.Avalonia.Services.Proton;

public sealed record ProtonExportedConfig(string ServerName, string DeviceName, string Content);

internal interface IProtonApiTransport
{
    Task<string> GetAsync(string path, CancellationToken cancellationToken);
    Task<string> PostAsync(string path, object body, CancellationToken cancellationToken);
}

internal static class ProtonWireGuardExporter
{
    internal static async Task<IReadOnlyList<ProtonExportedConfig>> ExportAsync(
        IProtonApiTransport transport,
        IReadOnlyCollection<string> existingServerNames,
        int maximumConfigs = 3,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var userJson = await transport.GetAsync("vpn/v2", cancellationToken);
        var logicalsJson = await transport.GetAsync("vpn/v1/logicals?WithIpV6=1", cancellationToken);
        var maxTier = ReadMaxTier(userJson);
        var servers = ReadServers(logicalsJson)
            .Where(server => server.Tier <= maxTier && server.Status == 1 && (server.Features & 3) == 0)
            .Where(server => !existingServerNames.Contains(server.Name, StringComparer.OrdinalIgnoreCase) &&
                !existingServerNames.Contains(DeviceName(server.Name), StringComparer.OrdinalIgnoreCase))
            .OrderBy(server => server.Score)
            .ThenBy(server => server.Load)
            .Take(maximumConfigs)
            .ToList();

        var exported = new List<ProtonExportedConfig>();
        for (var index = 0; index < servers.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var server = servers[index];
            progress?.Report($"Creating WireGuard config for {server.Name}...");
            var keyJson = await transport.GetAsync("vpn/v1/certificate/key/EC", cancellationToken);
            using var keyDocument = JsonDocument.Parse(keyJson);
            var privateKey = Unarmor(keyDocument.RootElement.GetProperty("PrivateKey").GetString() ?? "");
            var publicKey = Unarmor(keyDocument.RootElement.GetProperty("PublicKey").GetString() ?? "");
            if (privateKey.Length == 0 || publicKey.Length == 0)
                throw new InvalidOperationException("Proton returned an empty WireGuard key pair.");
            var wireGuardPrivateKey = ToX25519PrivateKey(privateKey);
            var deviceName = DeviceName(server.Name);
            await transport.PostAsync("vpn/v1/certificate", new
            {
                ClientPublicKey = publicKey,
                Mode = "persistent",
                DeviceName = deviceName,
                Features = new Dictionary<string, object>
                {
                    ["peerName"] = server.Name,
                    ["peerIp"] = server.EntryIp,
                    ["peerPublicKey"] = server.PublicKey,
                    ["platform"] = "Windows"
                }
            }, cancellationToken);
            exported.Add(new ProtonExportedConfig(server.Name, deviceName,
                BuildConfig(wireGuardPrivateKey, deviceName, server, index)));
        }

        return exported;
    }

    internal static string ToX25519PrivateKey(string privateKey)
    {
        var hash = SHA512.HashData(Convert.FromBase64String(privateKey));
        var key = hash[..32];
        key[0] &= 0xf8;
        key[31] &= 0x7f;
        key[31] |= 0x40;
        return Convert.ToBase64String(key);
    }

    private static int ReadMaxTier(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty("VPN").TryGetProperty("MaxTier", out var value) && value.ValueKind == JsonValueKind.Number
            ? value.GetInt32()
            : 0;
    }

    private static IEnumerable<ProtonServerChoice> ReadServers(string json)
    {
        using var document = JsonDocument.Parse(json);
        foreach (var logical in document.RootElement.GetProperty("LogicalServers").EnumerateArray())
        {
            var name = logical.GetProperty("Name").GetString();
            if (string.IsNullOrWhiteSpace(name))
                continue;
            var servers = logical.TryGetProperty("Servers", out var instances) && instances.ValueKind == JsonValueKind.Array
                ? instances.EnumerateArray()
                    .Where(instance => !instance.TryGetProperty("Enabled", out var enabled) ||
                        enabled.ValueKind != JsonValueKind.False && (enabled.ValueKind != JsonValueKind.Number || enabled.GetInt32() != 0))
                    .Where(instance => instance.TryGetProperty("X25519PublicKey", out var key) && !string.IsNullOrWhiteSpace(key.GetString()))
                    .Select(instance => new
                    {
                        EntryIp = instance.GetProperty("EntryIP").GetString(),
                        PublicKey = instance.GetProperty("X25519PublicKey").GetString(),
                        Load = instance.TryGetProperty("Load", out var load) && load.ValueKind == JsonValueKind.Number ? load.GetInt32() : int.MaxValue
                    })
                    .Where(instance => !string.IsNullOrWhiteSpace(instance.EntryIp))
                    .OrderBy(instance => instance.Load)
                    .ToList()
                : [];
            var selected = servers.FirstOrDefault();
            if (selected == null)
                continue;
            yield return new ProtonServerChoice(
                name,
                selected.EntryIp!,
                selected.PublicKey!,
                logical.GetProperty("Tier").GetInt32(),
                logical.TryGetProperty("Features", out var features) ? features.GetInt32() : 0,
                logical.TryGetProperty("Status", out var status) ? status.GetInt32() : 1,
                logical.TryGetProperty("Score", out var score) && score.ValueKind == JsonValueKind.Number ? score.GetDouble() : double.MaxValue,
                selected.Load);
        }
    }

    private static string BuildConfig(string privateKey, string deviceName, ProtonServerChoice server, int index)
    {
        var subnet = index + 2;
        return $"""
            [Interface]
            # Key for {deviceName}
            PrivateKey = {privateKey}
            Address = 10.{subnet}.0.2/32
            DNS = 10.{subnet}.0.1

            [Peer]
            # {server.Name}
            PublicKey = {server.PublicKey}
            AllowedIPs = 0.0.0.0/0, ::/0
            Endpoint = {server.EntryIp}:51820
            PersistentKeepalive = 25
            """;
    }

    private static string DeviceName(string serverName) => $"Make-It-Offline - {serverName}";

    private static string Unarmor(string key) => string.Concat(
        key.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Where(line => !line.StartsWith("---", StringComparison.Ordinal)));

    private sealed record ProtonServerChoice(
        string Name,
        string EntryIp,
        string PublicKey,
        int Tier,
        int Features,
        int Status,
        double Score,
        int Load);
}
