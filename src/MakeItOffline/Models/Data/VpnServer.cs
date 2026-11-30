using System;

namespace MakeItOffline.Avalonia.Models.Data;

/// <summary>
/// A VPN server the app may route downloads through. Rows hold only public server data; the
/// WireGuard private key lives in a local file, never in the database.
/// A server marked blocked (for example YouTube refused its IP) is never picked again.
/// </summary>
public class VpnServer
{
    public int Id { get; set; }

    /// <summary>Provider that owns the server, e.g. "Proton".</summary>
    public required string Provider { get; set; }

    /// <summary>Provider's server name, e.g. "US-NY#12". Unique per provider.</summary>
    public required string Name { get; set; }

    /// <summary>ISO 3166 country code of the exit IP (Proton uses "UK" for the United Kingdom).</summary>
    public string ExitCountry { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public required string EntryIp { get; set; }

    /// <summary>The server's WireGuard public key.</summary>
    public required string PublicKey { get; set; }

    public int Tier { get; set; }

    /// <summary>Provider's recommendation score; lower is better.</summary>
    public double Score { get; set; }

    public int Load { get; set; }

    /// <summary>False when the server disappeared from the provider's latest list.</summary>
    public bool IsAvailable { get; set; } = true;

    public bool IsBlocked { get; set; }

    public DateTime? BlockedAt { get; set; }

    public string? BlockReason { get; set; }

    public DateTime? LastUsedAt { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
