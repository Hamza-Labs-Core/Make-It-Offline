using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for testing proxy connections and retrieving public IP information
/// </summary>
public interface IProxyTestService
{
    /// <summary>
    /// Test proxy connection by attempting to connect through the proxy
    /// </summary>
    /// <param name="settings">Proxy settings to test</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Test result with success status, latency, and public IP</returns>
    Task<ProxyTestResult> TestProxyConnectionAsync(
        ProxySettings settings,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get the public IP address as seen by external services
    /// </summary>
    /// <param name="proxySettings">Optional proxy settings to use for the request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Public IP address or null if failed</returns>
    Task<string?> GetPublicIpAsync(
        ProxySettings? proxySettings = null,
        CancellationToken cancellationToken = default);
}
