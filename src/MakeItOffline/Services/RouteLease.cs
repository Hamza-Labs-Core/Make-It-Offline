using System;
using System.Threading;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Exclusive use of one VPN connection for one job (a download or a subscription check). Each connection
/// is one server, so one job at a time keeps every job on its own IP. Dispose to give the connection back.
/// </summary>
public sealed class RouteLease : IDisposable
{
    private Action? _release;

    public RouteLease(string route, Action release)
    {
        Route = route;
        _release = release;
    }

    /// <summary>The connection (route name) this job may use.</summary>
    public string Route { get; }

    public void Dispose() => Interlocked.Exchange(ref _release, null)?.Invoke();
}
