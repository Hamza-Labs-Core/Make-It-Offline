using System;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;
using Moq;
using Xunit;

namespace MakeItOffline.Tests.Services;

/// <summary>
/// Tests for DownloadService proxy integration
/// </summary>
public class DownloadServiceProxyTests
{
    private readonly Mock<IVideoRepository> _mockVideoRepository;
    private readonly Mock<ILoggerService> _mockLogger;
    private readonly string _testDownloadFolder;

    public DownloadServiceProxyTests()
    {
        _mockVideoRepository = new Mock<IVideoRepository>();
        _mockLogger = new Mock<ILoggerService>();
        _testDownloadFolder = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            "MakeItOffline_Tests",
            Guid.NewGuid().ToString());
    }

    [Fact]
    public void Constructor_WithProxySettings_ShouldNotThrow()
    {
        // Arrange
        var settings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            Proxy = new ProxySettings
            {
                IsEnabled = true,
                ProxyType = ProxyType.Http,
                Host = "proxy.example.com",
                Port = 8080
            }
        };

        // Act
        Action act = () => new DownloadService(settings, _mockVideoRepository.Object, _mockLogger.Object, null);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void Constructor_WithNullProxySettings_ShouldUseDefaults()
    {
        // Arrange
        var settings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            Proxy = null!
        };

        // Act
        Action act = () => new DownloadService(settings, _mockVideoRepository.Object, _mockLogger.Object, null);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void BuildOptionsFromProfile_WithHttpProxy_ShouldIncludeProxyOption()
    {
        // This test verifies that proxy settings are read from AppSettings
        // The actual proxy configuration is passed to yt-dlp via the --proxy argument
        // We can't directly test the private BuildOptionsFromProfile method,
        // but we can verify the settings are stored correctly

        // Arrange
        var settings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            Proxy = new ProxySettings
            {
                IsEnabled = true,
                ProxyType = ProxyType.Http,
                Host = "proxy.example.com",
                Port = 8080
            }
        };

        var service = new DownloadService(settings, _mockVideoRepository.Object, _mockLogger.Object, null);

        // Act & Assert
        service.Should().NotBeNull();
        settings.Proxy.GetProxyUrl().Should().Be("http://proxy.example.com:8080");
    }

    [Fact]
    public void ProxyConfiguration_WithHttpsProxy_ShouldFormatCorrectly()
    {
        // Arrange
        var settings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            Proxy = new ProxySettings
            {
                IsEnabled = true,
                ProxyType = ProxyType.Https,
                Host = "secure.proxy.com",
                Port = 8443
            }
        };

        // Act
        var proxyUrl = settings.Proxy.GetProxyUrl();

        // Assert
        proxyUrl.Should().Be("https://secure.proxy.com:8443");
    }

    [Fact]
    public void ProxyConfiguration_WithSocks5Proxy_ShouldFormatCorrectly()
    {
        // Arrange
        var settings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            Proxy = new ProxySettings
            {
                IsEnabled = true,
                ProxyType = ProxyType.Socks5,
                Host = "socks.proxy.com",
                Port = 1080
            }
        };

        // Act
        var proxyUrl = settings.Proxy.GetProxyUrl();

        // Assert
        proxyUrl.Should().Be("socks5://socks.proxy.com:1080");
    }

    [Fact]
    public void ProxyConfiguration_WithAuthentication_ShouldIncludeCredentials()
    {
        // Arrange
        var settings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            Proxy = new ProxySettings
            {
                IsEnabled = true,
                ProxyType = ProxyType.Http,
                Host = "proxy.example.com",
                Port = 8080,
                Username = "testuser",
                Password = "testpass"
            }
        };

        // Act
        var proxyUrl = settings.Proxy.GetProxyUrl();

        // Assert
        proxyUrl.Should().Be("http://testuser:testpass@proxy.example.com:8080");
    }

    [Fact]
    public void ProxyConfiguration_WhenDisabled_ShouldReturnNull()
    {
        // Arrange
        var settings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            Proxy = new ProxySettings
            {
                IsEnabled = false,
                ProxyType = ProxyType.Http,
                Host = "proxy.example.com",
                Port = 8080
            }
        };

        // Act
        var proxyUrl = settings.Proxy.GetProxyUrl();

        // Assert
        proxyUrl.Should().BeNull();
    }

    [Theory]
    [InlineData(ProxyType.Http, "http://proxy.example.com:8080")]
    [InlineData(ProxyType.Https, "https://proxy.example.com:8080")]
    [InlineData(ProxyType.Socks4, "socks4://proxy.example.com:8080")]
    [InlineData(ProxyType.Socks5, "socks5://proxy.example.com:8080")]
    public void ProxyConfiguration_WithDifferentTypes_ShouldFormatCorrectly(
        ProxyType proxyType,
        string expectedUrl)
    {
        // Arrange
        var settings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            Proxy = new ProxySettings
            {
                IsEnabled = true,
                ProxyType = proxyType,
                Host = "proxy.example.com",
                Port = 8080
            }
        };

        // Act
        var proxyUrl = settings.Proxy.GetProxyUrl();

        // Assert
        proxyUrl.Should().Be(expectedUrl);
    }

    [Fact]
    public void ProxyConfiguration_ShouldIntegrateWithBandwidthSettings()
    {
        // Verify that proxy settings work alongside bandwidth settings
        // Arrange
        var settings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            Proxy = new ProxySettings
            {
                IsEnabled = true,
                ProxyType = ProxyType.Http,
                Host = "proxy.example.com",
                Port = 8080
            },
            Bandwidth = new BandwidthSettings
            {
                LimitEnabled = true,
                LimitKbps = 1024
            }
        };

        var service = new DownloadService(settings, _mockVideoRepository.Object, _mockLogger.Object, null);

        // Act & Assert
        service.Should().NotBeNull();
        settings.Proxy.GetProxyUrl().Should().Be("http://proxy.example.com:8080");
        settings.Bandwidth.ToYtDlpOptions().Should().Contain("--limit-rate");
    }

    [Fact]
    public void ProxySettings_Validation_ShouldEnforceRequiredFields()
    {
        // Arrange
        var invalidSettings = new ProxySettings
        {
            IsEnabled = true,
            ProxyType = ProxyType.Http,
            Host = "",  // Invalid: empty host
            Port = 8080
        };

        // Act
        var result = invalidSettings.Validate();

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain("Host is required when proxy is enabled");
    }

    [Fact]
    public void ProxySettings_Validation_ShouldEnforceValidPortRange()
    {
        // Arrange
        var invalidSettings = new ProxySettings
        {
            IsEnabled = true,
            ProxyType = ProxyType.Http,
            Host = "proxy.example.com",
            Port = 99999  // Invalid: port out of range
        };

        // Act
        var result = invalidSettings.Validate();

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain("Port must be between 1 and 65535");
    }

    [Fact]
    public void ProxySettings_BypassLocal_ShouldBeConfigurable()
    {
        // Arrange
        var settings = new ProxySettings
        {
            IsEnabled = true,
            ProxyType = ProxyType.Http,
            Host = "proxy.example.com",
            Port = 8080,
            BypassLocal = true
        };

        // Act & Assert
        settings.BypassLocal.Should().BeTrue();
    }

    [Fact]
    public void ProxySettings_NoProxyHosts_ShouldSupportMultipleEntries()
    {
        // Arrange
        var settings = new ProxySettings
        {
            IsEnabled = true,
            ProxyType = ProxyType.Http,
            Host = "proxy.example.com",
            Port = 8080,
            NoProxyHosts = new System.Collections.Generic.List<string>
            {
                "localhost",
                "127.0.0.1",
                "*.local",
                "192.168.1.0/24"
            }
        };

        // Act & Assert
        settings.NoProxyHosts.Should().HaveCount(4);
        settings.NoProxyHosts.Should().Contain("localhost");
        settings.NoProxyHosts.Should().Contain("*.local");
    }

    [Fact]
    public void ProxySettings_Clone_ShouldCreateIndependentCopy()
    {
        // Arrange
        var original = new ProxySettings
        {
            IsEnabled = true,
            ProxyType = ProxyType.Http,
            Host = "proxy.example.com",
            Port = 8080,
            Username = "user",
            Password = "password"
        };

        // Act
        var clone = original.Clone();
        clone.Port = 9090;  // Modify clone

        // Assert
        original.Port.Should().Be(8080);  // Original unchanged
        clone.Port.Should().Be(9090);     // Clone modified
    }
}
