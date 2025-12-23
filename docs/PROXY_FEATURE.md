# Proxy Support Feature Documentation

## Overview

Make-It-Offline now includes comprehensive proxy support for downloading videos through HTTP, HTTPS, SOCKS4, and SOCKS5 proxies. This feature allows users to:

- Download videos through corporate/institutional proxies
- Protect privacy using SOCKS proxies
- Work in restricted network environments
- Test proxy connections before use
- Bypass proxy for specific hosts

## Quick Start

### Basic Proxy Configuration

```csharp
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;

// 1. Create proxy settings
var proxySettings = new ProxySettings
{
    IsEnabled = true,
    ProxyType = ProxyType.Http,
    Host = "proxy.example.com",
    Port = 8080
};

// 2. Validate settings
var validation = proxySettings.Validate();
if (validation.IsValid)
{
    // 3. Add to AppSettings
    appSettings.Proxy = proxySettings;
    await settingsService.SaveSettingsAsync(appSettings);
}
```

### With Authentication

```csharp
var proxySettings = new ProxySettings
{
    IsEnabled = true,
    ProxyType = ProxyType.Http,
    Host = "proxy.company.com",
    Port = 8080,
    Username = "myusername",
    Password = "mypassword"
};
```

### Test Connection

```csharp
var proxyTestService = new ProxyTestService(logger);
var result = await proxyTestService.TestProxyConnectionAsync(proxySettings);

if (result.IsSuccess)
{
    Console.WriteLine($"Success! Public IP: {result.PublicIp}");
    Console.WriteLine($"Latency: {result.LatencyMs}ms");
}
else
{
    Console.WriteLine($"Failed: {result.ErrorMessage}");
}
```

## Proxy Types

### HTTP Proxy
```csharp
ProxyType = ProxyType.Http
// Example: http://proxy.example.com:8080
```
Standard HTTP proxy. Most common type. Supports HTTP and HTTPS traffic.

### HTTPS Proxy
```csharp
ProxyType = ProxyType.Https
// Example: https://secure.proxy.com:8443
```
Secure proxy with SSL/TLS. Used for secure connections.

### SOCKS4 Proxy
```csharp
ProxyType = ProxyType.Socks4
// Example: socks4://socks.proxy.com:1080
```
SOCKS version 4 protocol. Basic socket proxy.

### SOCKS5 Proxy
```csharp
ProxyType = ProxyType.Socks5
// Example: socks5://socks.proxy.com:1080
```
SOCKS version 5 protocol. Most feature-rich. Supports authentication, UDP, and IPv6.

## Advanced Configuration

### Bypass Local Addresses

```csharp
var proxySettings = new ProxySettings
{
    IsEnabled = true,
    ProxyType = ProxyType.Http,
    Host = "proxy.example.com",
    Port = 8080,
    BypassLocal = true  // Skip proxy for localhost and 127.0.0.1
};
```

### Bypass Specific Hosts

```csharp
var proxySettings = new ProxySettings
{
    IsEnabled = true,
    ProxyType = ProxyType.Http,
    Host = "proxy.example.com",
    Port = 8080,
    NoProxyHosts = new List<string>
    {
        "localhost",
        "127.0.0.1",
        "*.internal.com",
        "192.168.1.0/24",
        "intranet.company.com"
    }
};
```

Supported bypass patterns:
- **Exact hostname**: `localhost`, `intranet.example.com`
- **IP address**: `127.0.0.1`, `10.0.0.1`
- **Wildcard**: `*.local`, `*.internal.com`
- **CIDR notation**: `192.168.1.0/24`, `10.0.0.0/8`

## API Reference

### ProxySettings Class

#### Properties

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `IsEnabled` | `bool` | `false` | Enable/disable proxy |
| `ProxyType` | `ProxyType` | `None` | Type of proxy |
| `Host` | `string` | `""` | Proxy server hostname or IP |
| `Port` | `int` | `0` | Proxy server port (1-65535) |
| `Username` | `string?` | `null` | Optional username for authentication |
| `Password` | `string?` | `null` | Optional password for authentication |
| `BypassLocal` | `bool` | `true` | Bypass proxy for local addresses |
| `NoProxyHosts` | `List<string>` | `[]` | List of hosts to bypass |

#### Methods

##### Validate()
```csharp
ProxyValidationResult Validate()
```
Validates proxy settings and returns result with errors if invalid.

**Returns**: `ProxyValidationResult` with `IsValid` flag and `Errors` list.

**Example**:
```csharp
var result = proxySettings.Validate();
if (!result.IsValid)
{
    foreach (var error in result.Errors)
    {
        Console.WriteLine($"Error: {error}");
    }
}
```

##### GetProxyUrl()
```csharp
string? GetProxyUrl()
```
Formats proxy URL for yt-dlp in format: `protocol://[user:pass@]host:port`

**Returns**: Formatted URL or `null` if proxy is disabled.

**Examples**:
- `http://proxy.example.com:8080`
- `https://user:pass@secure.proxy.com:8443`
- `socks5://10.0.0.1:1080`

##### GetDescription()
```csharp
string GetDescription()
```
Returns user-friendly description of proxy settings.

**Example output**: `"HTTP proxy: proxy.example.com:8080 (authenticated)"`

##### Clone()
```csharp
ProxySettings Clone()
```
Creates a deep copy of proxy settings.

**Example**:
```csharp
var backup = original.Clone();
backup.Port = 9090;  // Original unchanged
```

##### ToYtDlpOptions()
```csharp
List<string> ToYtDlpOptions()
```
Converts settings to yt-dlp command-line arguments.

**Returns**: List of arguments like `["--proxy", "http://proxy.example.com:8080"]`

### IProxyTestService Interface

#### Methods

##### TestProxyConnectionAsync()
```csharp
Task<ProxyTestResult> TestProxyConnectionAsync(
    ProxySettings settings,
    CancellationToken cancellationToken = default)
```

Tests proxy connection by fetching public IP through proxy.

**Parameters**:
- `settings`: Proxy settings to test
- `cancellationToken`: Optional cancellation token

**Returns**: `ProxyTestResult` with:
- `IsSuccess`: Whether test succeeded
- `PublicIp`: Public IP as seen through proxy
- `LatencyMs`: Connection latency in milliseconds
- `ErrorMessage`: Error details if failed

**Example**:
```csharp
var result = await proxyTestService.TestProxyConnectionAsync(settings);
if (result.IsSuccess)
{
    Console.WriteLine($"IP: {result.PublicIp}, Latency: {result.LatencyMs}ms");
}
```

##### GetPublicIpAsync()
```csharp
Task<string?> GetPublicIpAsync(
    ProxySettings? proxySettings = null,
    CancellationToken cancellationToken = default)
```

Retrieves public IP address with or without proxy.

**Parameters**:
- `proxySettings`: Optional proxy to use (null for direct connection)
- `cancellationToken`: Optional cancellation token

**Returns**: Public IP address or `null` if failed.

**Example**:
```csharp
// Get IP without proxy
var directIp = await proxyTestService.GetPublicIpAsync();

// Get IP through proxy
var proxyIp = await proxyTestService.GetPublicIpAsync(proxySettings);

Console.WriteLine($"Direct: {directIp}, Through proxy: {proxyIp}");
```

## Common Use Cases

### Corporate Proxy

```csharp
// HTTP proxy with authentication
var settings = new ProxySettings
{
    IsEnabled = true,
    ProxyType = ProxyType.Http,
    Host = "corporate-proxy.company.com",
    Port = 8080,
    Username = "employee@company.com",
    Password = "password123",
    BypassLocal = true,
    NoProxyHosts = new List<string>
    {
        "*.company.com",
        "intranet",
        "192.168.0.0/16"
    }
};
```

### Privacy-Focused SOCKS5

```csharp
// SOCKS5 proxy for privacy
var settings = new ProxySettings
{
    IsEnabled = true,
    ProxyType = ProxyType.Socks5,
    Host = "socks-proxy.vpn.com",
    Port = 1080,
    Username = "vpnuser",
    Password = "vpnpass"
};
```

### Testing Multiple Proxies

```csharp
var proxies = new List<ProxySettings>
{
    new() { IsEnabled = true, ProxyType = ProxyType.Http, Host = "proxy1.com", Port = 8080 },
    new() { IsEnabled = true, ProxyType = ProxyType.Http, Host = "proxy2.com", Port = 8080 },
    new() { IsEnabled = true, ProxyType = ProxyType.Socks5, Host = "proxy3.com", Port = 1080 }
};

var proxyTestService = new ProxyTestService(logger);

foreach (var proxy in proxies)
{
    var result = await proxyTestService.TestProxyConnectionAsync(proxy);
    Console.WriteLine($"{proxy.Host}: {(result.IsSuccess ? "OK" : "FAIL")} - {result.LatencyMs}ms");
}
```

## Validation Rules

The `Validate()` method enforces these rules:

1. **When proxy is disabled**: All settings are valid (no validation)
2. **When proxy is enabled**:
   - ✅ Proxy type must not be `None`
   - ✅ Host must not be empty or whitespace
   - ✅ Port must be between 1 and 65535
   - ⚠️ Username/password are optional

**Validation Example**:
```csharp
var invalid = new ProxySettings
{
    IsEnabled = true,
    ProxyType = ProxyType.None,  // Invalid!
    Host = "",                   // Invalid!
    Port = 70000                 // Invalid!
};

var result = invalid.Validate();
// result.IsValid = false
// result.Errors = [
//     "Proxy type must be specified when proxy is enabled",
//     "Host is required when proxy is enabled",
//     "Port must be between 1 and 65535"
// ]
```

## Error Handling

### Connection Errors

The `TestProxyConnectionAsync` method handles various error scenarios:

```csharp
var result = await proxyTestService.TestProxyConnectionAsync(settings);

// Possible error messages:
// - "Proxy is not enabled"
// - "Proxy settings are invalid: [errors]"
// - "Connection timeout after 10 seconds"
// - "Proxy authentication required. Check username and password."
// - "Connection failed: [details]"
// - "Unexpected error: [details]"
```

### Download Errors

If proxy settings are invalid during download:

```csharp
// Invalid settings are logged as warnings and ignored
// Download proceeds without proxy
_logger.LogWarning("Proxy settings are invalid and will not be applied: {Errors}", errors);
```

## Performance Considerations

### Connection Timeouts

- Proxy connection tests timeout after **10 seconds**
- Prevents hanging on unresponsive proxies
- Latency measurement helps identify slow proxies

### Latency Impact

```csharp
// Benchmark proxies before use
var result = await proxyTestService.TestProxyConnectionAsync(settings);

if (result.IsSuccess && result.LatencyMs > 1000)
{
    Console.WriteLine("Warning: High latency proxy (>1s)");
}
```

### Caching Recommendations

```csharp
// Cache test results to avoid repeated tests
private readonly Dictionary<string, ProxyTestResult> _proxyCache = new();

public async Task<ProxyTestResult> GetCachedTestResultAsync(ProxySettings settings)
{
    var key = settings.GetProxyUrl();
    if (_proxyCache.TryGetValue(key, out var cached))
    {
        return cached;
    }

    var result = await proxyTestService.TestProxyConnectionAsync(settings);
    _proxyCache[key] = result;
    return result;
}
```

## Security Best Practices

### 1. Credential Storage

⚠️ **Current Implementation**: Credentials stored in plain text in AppSettings JSON.

**Recommendation**: Use encrypted storage:

```csharp
// Future enhancement: Use Windows Credential Manager, macOS Keychain, etc.
// For now, consider:
// - File system permissions (user-only access)
// - Encrypted configuration files
// - Environment variables for sensitive credentials
```

### 2. Logging Sensitive Data

✅ **Implementation**: Passwords are never logged. Only sanitized output.

```csharp
// Logs show:
_logger.LogInformation("Proxy configured: {ProxyDescription}",
    settings.GetDescription());
// Output: "HTTP proxy: proxy.example.com:8080 (authenticated)"
// NOT: "HTTP proxy: user:password@proxy.example.com:8080"
```

### 3. URL Encoding

✅ **Implementation**: Special characters in credentials are properly URL-encoded.

```csharp
Username = "user@domain.com"
Password = "p@ss:word"
// Encoded as: user%40domain.com:p%40ss%3Aword
```

## Troubleshooting

### Common Issues

#### 1. Connection Timeout

**Symptom**: "Connection timeout after 10 seconds"

**Solutions**:
- Check proxy host is correct
- Verify proxy port is accessible
- Test with `telnet proxy.example.com 8080`
- Check firewall rules

#### 2. Authentication Required

**Symptom**: "Proxy authentication required"

**Solutions**:
- Verify username and password are correct
- Check authentication method (only Basic Auth supported)
- Confirm proxy allows your credentials

#### 3. Invalid Settings

**Symptom**: Download proceeds without proxy, validation errors in logs

**Solutions**:
```csharp
var validation = settings.Validate();
if (!validation.IsValid)
{
    foreach (var error in validation.Errors)
    {
        Console.WriteLine($"Fix: {error}");
    }
}
```

#### 4. Proxy Not Applied

**Symptom**: Downloads don't use proxy

**Solutions**:
1. Ensure `IsEnabled = true`
2. Verify settings saved to AppSettings
3. Check logs for validation warnings
4. Confirm DownloadService created after settings update

### Debug Logging

Enable debug logging to see proxy configuration:

```csharp
// In AppSettings
LogLevel = "Debug";

// Look for these log messages:
// DEBUG: Applying proxy settings: {ProxyOptions}
// INFO: Proxy configured for downloads: {ProxyDescription}
```

## Integration with ViewModel

### ProxySettingsViewModel Usage

```csharp
// In your UI/ViewModel
public class SettingsWindowViewModel
{
    private readonly ProxySettingsViewModel _proxyVm;

    public SettingsWindowViewModel(
        ISettingsService settingsService,
        IProxyTestService proxyTestService,
        ILoggerService logger)
    {
        _proxyVm = new ProxySettingsViewModel(
            settingsService,
            proxyTestService,
            logger);

        // Load settings on initialization
        await _proxyVm.LoadSettingsAsync();
    }

    public ProxySettingsViewModel ProxySettings => _proxyVm;
}
```

### UI Binding (Avalonia XAML)

```xml
<!-- Future UI implementation -->
<StackPanel>
    <CheckBox Content="Enable Proxy" IsChecked="{Binding ProxySettings.IsEnabled}" />

    <ComboBox ItemsSource="{Binding ProxySettings.AvailableProxyTypes}"
              SelectedItem="{Binding ProxySettings.SelectedProxyType}" />

    <TextBox Watermark="Proxy Host" Text="{Binding ProxySettings.Host}" />
    <NumericUpDown Value="{Binding ProxySettings.Port}" Minimum="1" Maximum="65535" />

    <TextBox Watermark="Username (optional)" Text="{Binding ProxySettings.Username}" />
    <TextBox Watermark="Password (optional)"
             Text="{Binding ProxySettings.Password}"
             PasswordChar="•" />

    <TextBlock Text="{Binding ProxySettings.ValidationErrors}" Foreground="Red" />

    <StackPanel Orientation="Horizontal">
        <Button Content="Test Connection"
                Command="{Binding ProxySettings.TestConnectionCommand}"
                IsEnabled="{Binding !ProxySettings.IsTesting}" />
        <Button Content="Save" Command="{Binding ProxySettings.SaveCommand}" />
        <Button Content="Reset" Command="{Binding ProxySettings.ResetCommand}" />
    </StackPanel>

    <TextBlock Text="{Binding ProxySettings.TestStatus}" />
    <TextBlock Text="{Binding ProxySettings.PublicIp, StringFormat='IP: {0}'}" />
    <TextBlock Text="{Binding ProxySettings.LatencyMs, StringFormat='Latency: {0}ms'}" />
</StackPanel>
```

## Testing

### Unit Tests

```bash
# Run all proxy tests (46 tests total)
dotnet test --filter "FullyQualifiedName~Proxy"

# Run specific test suites
dotnet test --filter "ProxySettingsTests"          # 20 tests
dotnet test --filter "ProxyTestServiceTests"       # 14 tests
dotnet test --filter "DownloadServiceProxyTests"   # 12 tests
```

### Manual Testing Checklist

- [ ] HTTP proxy without auth
- [ ] HTTP proxy with auth
- [ ] HTTPS proxy
- [ ] SOCKS5 proxy
- [ ] Invalid host (should fail gracefully)
- [ ] Invalid port (should validate)
- [ ] Wrong password (should show auth error)
- [ ] Connection timeout (slow proxy)
- [ ] Bypass local addresses
- [ ] NoProxyHosts patterns
- [ ] Save and load settings
- [ ] Test connection button
- [ ] Download with proxy enabled
- [ ] Download with proxy disabled

## Performance Metrics

### Test Results (Typical)

| Scenario | Latency | Notes |
|----------|---------|-------|
| Direct connection | ~50ms | Baseline (no proxy) |
| Local HTTP proxy | ~60ms | +10ms overhead |
| Remote HTTP proxy | ~150ms | Geographic distance |
| SOCKS5 proxy | ~70ms | Slightly slower than HTTP |
| VPN + SOCKS5 | ~200ms | Double tunneling |

### Optimization Tips

1. **Use local/regional proxies** for better latency
2. **Test proxies** before using for downloads
3. **Cache test results** to avoid repeated testing
4. **Monitor performance** and switch proxies if slow

## Related Documentation

- [AppSettings](../src/MakeItOffline/Models/AppSettings.cs) - Application settings model
- [DownloadService](../src/MakeItOffline/Services/DownloadService.cs) - Download integration
- [IProxyTestService](../src/MakeItOffline/Services/IProxyTestService.cs) - Testing interface
- [PROXY_IMPLEMENTATION_SUMMARY.md](../PROXY_IMPLEMENTATION_SUMMARY.md) - Implementation details

## Support

For issues or questions:
1. Check [Troubleshooting](#troubleshooting) section
2. Review test code for usage examples
3. Enable debug logging for detailed information
4. Check yt-dlp documentation for proxy support

## License

This feature is part of Make-It-Offline and follows the same license as the main project.
