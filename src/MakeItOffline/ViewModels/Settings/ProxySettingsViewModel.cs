using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.ViewModels.Settings;

/// <summary>
/// ViewModel for proxy settings configuration
/// </summary>
public partial class ProxySettingsViewModel : ObservableObject
{
    private readonly ISettingsService _settingsService;
    private readonly IProxyTestService _proxyTestService;
    private readonly ILoggerService _logger;

    [ObservableProperty]
    private bool _isEnabled;

    [ObservableProperty]
    private ProxyType _selectedProxyType;

    [ObservableProperty]
    private string _host = string.Empty;

    [ObservableProperty]
    private int _port;

    [ObservableProperty]
    private string _username = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private bool _bypassLocal;

    [ObservableProperty]
    private string _noProxyHostsText = string.Empty;

    [ObservableProperty]
    private bool _isTesting;

    [ObservableProperty]
    private string _testStatus = string.Empty;

    [ObservableProperty]
    private string _validationErrors = string.Empty;

    [ObservableProperty]
    private string _publicIp = string.Empty;

    [ObservableProperty]
    private long _latencyMs;

    public ObservableCollection<ProxyType> AvailableProxyTypes { get; }

    public ProxySettingsViewModel(
        ISettingsService settingsService,
        IProxyTestService proxyTestService,
        ILoggerService logger)
    {
        _settingsService = settingsService;
        _proxyTestService = proxyTestService;
        _logger = logger;

        AvailableProxyTypes = new ObservableCollection<ProxyType>
        {
            ProxyType.None,
            ProxyType.Http,
            ProxyType.Https,
            ProxyType.Socks4,
            ProxyType.Socks5
        };

        // Note: LoadSettingsAsync should be called by the view/container after construction
    }

    /// <summary>
    /// Load proxy settings from AppSettings
    /// </summary>
    public async Task LoadSettingsAsync()
    {
        _logger.LogDebug("Loading proxy settings from AppSettings");

        var settings = await _settingsService.LoadSettingsAsync();
        if (settings.Proxy != null)
        {
            IsEnabled = settings.Proxy.IsEnabled;
            SelectedProxyType = settings.Proxy.ProxyType;
            Host = settings.Proxy.Host ?? string.Empty;
            Port = settings.Proxy.Port;
            Username = settings.Proxy.Username ?? string.Empty;
            Password = settings.Proxy.Password ?? string.Empty;
            BypassLocal = settings.Proxy.BypassLocal;
            NoProxyHostsText = string.Join(Environment.NewLine, settings.Proxy.NoProxyHosts);
        }

        _logger.LogInformation("Proxy settings loaded: Enabled={Enabled}, Type={Type}, Host={Host}",
            IsEnabled, SelectedProxyType, Host);
    }

    /// <summary>
    /// Save proxy settings to AppSettings
    /// </summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        _logger.LogDebug("Saving proxy settings");

        try
        {
            var proxySettings = CreateProxySettingsFromViewModel();

            // Validate before saving
            var validationResult = proxySettings.Validate();
            if (!validationResult.IsValid)
            {
                ValidationErrors = string.Join(Environment.NewLine, validationResult.Errors);
                _logger.LogWarning("Proxy settings validation failed: {Errors}", ValidationErrors);
                return;
            }

            ValidationErrors = string.Empty;

            var settings = await _settingsService.LoadSettingsAsync();
            settings.Proxy = proxySettings;
            await _settingsService.SaveSettingsAsync(settings);

            _logger.LogInformation("Proxy settings saved successfully: {Description}",
                proxySettings.GetDescription());

            TestStatus = "Settings saved successfully";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save proxy settings");
            TestStatus = $"Failed to save settings: {ex.Message}";
        }
    }

    /// <summary>
    /// Test proxy connection
    /// </summary>
    [RelayCommand]
    private async Task TestConnectionAsync()
    {
        _logger.LogInformation("Testing proxy connection");

        IsTesting = true;
        TestStatus = "Testing connection...";
        PublicIp = string.Empty;
        LatencyMs = 0;
        ValidationErrors = string.Empty;

        try
        {
            var proxySettings = CreateProxySettingsFromViewModel();

            // Validate before testing
            var validationResult = proxySettings.Validate();
            if (!validationResult.IsValid)
            {
                ValidationErrors = string.Join(Environment.NewLine, validationResult.Errors);
                TestStatus = "Validation failed";
                _logger.LogWarning("Proxy settings validation failed: {Errors}", ValidationErrors);
                return;
            }

            // Test the connection
            var result = await _proxyTestService.TestProxyConnectionAsync(proxySettings);

            if (result.IsSuccess)
            {
                PublicIp = result.PublicIp ?? "Unknown";
                LatencyMs = result.LatencyMs;
                TestStatus = $"Connection successful! Latency: {LatencyMs}ms";
                _logger.LogInformation("Proxy connection test successful: PublicIP={PublicIp}, Latency={LatencyMs}ms",
                    PublicIp, LatencyMs);
            }
            else
            {
                TestStatus = $"Connection failed: {result.ErrorMessage}";
                _logger.LogWarning("Proxy connection test failed: {ErrorMessage}", result.ErrorMessage);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception during proxy connection test");
            TestStatus = $"Test failed: {ex.Message}";
        }
        finally
        {
            IsTesting = false;
        }
    }

    /// <summary>
    /// Get current public IP (without proxy)
    /// </summary>
    [RelayCommand]
    private async Task GetCurrentIpAsync()
    {
        _logger.LogDebug("Getting current public IP");

        try
        {
            var ip = await _proxyTestService.GetPublicIpAsync();
            if (ip != null)
            {
                PublicIp = ip;
                TestStatus = $"Current IP: {ip}";
                _logger.LogInformation("Current public IP: {PublicIp}", ip);
            }
            else
            {
                TestStatus = "Failed to retrieve current IP";
                _logger.LogWarning("Failed to retrieve current public IP");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception while getting current IP");
            TestStatus = $"Failed to get IP: {ex.Message}";
        }
    }

    /// <summary>
    /// Reset proxy settings to defaults
    /// </summary>
    [RelayCommand]
    private void Reset()
    {
        _logger.LogDebug("Resetting proxy settings to defaults");

        IsEnabled = false;
        SelectedProxyType = ProxyType.None;
        Host = string.Empty;
        Port = 0;
        Username = string.Empty;
        Password = string.Empty;
        BypassLocal = true;
        NoProxyHostsText = string.Empty;
        TestStatus = string.Empty;
        ValidationErrors = string.Empty;
        PublicIp = string.Empty;
        LatencyMs = 0;

        _logger.LogInformation("Proxy settings reset to defaults");
    }

    /// <summary>
    /// Create ProxySettings model from ViewModel properties
    /// </summary>
    private ProxySettings CreateProxySettingsFromViewModel()
    {
        var noProxyHosts = NoProxyHostsText
            .Split(new[] { Environment.NewLine, "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries)
            .Select(h => h.Trim())
            .Where(h => !string.IsNullOrWhiteSpace(h))
            .ToList();

        return new ProxySettings
        {
            IsEnabled = IsEnabled,
            ProxyType = SelectedProxyType,
            Host = Host,
            Port = Port,
            Username = string.IsNullOrWhiteSpace(Username) ? null : Username,
            Password = string.IsNullOrWhiteSpace(Password) ? null : Password,
            BypassLocal = BypassLocal,
            NoProxyHosts = noProxyHosts
        };
    }
}
