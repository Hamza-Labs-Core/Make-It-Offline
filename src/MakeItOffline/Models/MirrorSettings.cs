using System;
using System.Collections.Generic;
using System.Linq;

namespace MakeItOffline.Avalonia.Models;

/// <summary>
/// Kind of alternative frontend mirror supported for YouTube URLs.
/// </summary>
public enum MirrorKind
{
    Invidious,
    Piped,
    Custom
}

/// <summary>
/// A configured alternative frontend instance (Invidious, Piped, or custom mirror).
/// </summary>
public class MirrorInstance
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Name { get; set; } = string.Empty;

    public string BaseUrl { get; set; } = string.Empty;

    public MirrorKind Kind { get; set; } = MirrorKind.Invidious;

    public bool IsEnabled { get; set; } = true;

    public long? LastLatencyMs { get; set; }

    public DateTime? LastHealthCheckUtc { get; set; }

    public bool? LastHealthy { get; set; }

    public MirrorInstance Clone() => new()
    {
        Id = Id,
        Name = Name,
        BaseUrl = BaseUrl,
        Kind = Kind,
        IsEnabled = IsEnabled,
        LastLatencyMs = LastLatencyMs,
        LastHealthCheckUtc = LastHealthCheckUtc,
        LastHealthy = LastHealthy
    };
}

/// <summary>
/// Configuration for Invidious, Piped, and custom YouTube mirrors.
/// </summary>
public class MirrorSettings
{
    /// <summary>
    /// Master toggle for mirror features (browser URL rewriting and optional download fallback).
    /// Default: false.
    /// </summary>
    public bool Enabled { get; set; } = false;

    /// <summary>
    /// Rewrite YouTube URLs to the active mirror when opening videos/channels in the browser.
    /// Default: true (takes effect when <see cref="Enabled"/> is true).
    /// </summary>
    public bool UseMirrorForOpenInBrowser { get; set; } = true;

    /// <summary>
    /// Fall back to the active mirror URL for downloads/checks if YouTube fails or blocks access.
    /// Default: false.
    /// </summary>
    public bool UseMirrorFallbackForDownloads { get; set; } = false;

    /// <summary>
    /// ID of the currently selected active mirror instance.
    /// </summary>
    public string? ActiveMirrorId { get; set; } = DefaultPrimaryMirrorId;

    /// <summary>
    /// Configured mirror instances (seeded with well-known editable examples).
    /// </summary>
    public List<MirrorInstance> Instances { get; set; } = CreateDefaultInstances();

    public const string DefaultPrimaryMirrorId = "invidious-yewtu";

    /// <summary>
    /// Creates sensible, editable default mirror presets.
    /// </summary>
    public static List<MirrorInstance> CreateDefaultInstances() =>
    [
        new MirrorInstance
        {
            Id = DefaultPrimaryMirrorId,
            Name = "yewtu.be (Invidious)",
            BaseUrl = "https://yewtu.be",
            Kind = MirrorKind.Invidious,
            IsEnabled = true
        },
        new MirrorInstance
        {
            Id = "invidious-nadeko",
            Name = "inv.nadeko.net (Invidious)",
            BaseUrl = "https://inv.nadeko.net",
            Kind = MirrorKind.Invidious,
            IsEnabled = true
        },
        new MirrorInstance
        {
            Id = "piped-video",
            Name = "piped.video (Piped)",
            BaseUrl = "https://piped.video",
            Kind = MirrorKind.Piped,
            IsEnabled = true
        }
    ];

    public MirrorSettings Clone() => new()
    {
        Enabled = Enabled,
        UseMirrorForOpenInBrowser = UseMirrorForOpenInBrowser,
        UseMirrorFallbackForDownloads = UseMirrorFallbackForDownloads,
        ActiveMirrorId = ActiveMirrorId,
        Instances = Instances?.Select(i => i.Clone()).ToList() ?? []
    };
}
