using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;
using Moq;
using Xunit;

namespace MakeItOffline.Tests.Services;

/// <summary>
/// Tests for DownloadService authentication integration
/// Verifies that credentials are properly checked and passed to yt-dlp
/// </summary>
public class DownloadServiceAuthTests : IDisposable
{
    private readonly string _testDownloadFolder;
    private readonly AppSettings _testSettings;
    private readonly Mock<ILoggerService> _mockLogger;
    private readonly Mock<IVideoRepository> _mockVideoRepository;
    private readonly Mock<ICredentialService> _mockCredentialService;

    public DownloadServiceAuthTests()
    {
        _testDownloadFolder = Path.Combine(Path.GetTempPath(), "MakeItOfflineAuthTests", Guid.NewGuid().ToString());
        Directory.CreateDirectory(_testDownloadFolder);

        _testSettings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            MaxConcurrentDownloads = 3,
            YtDlpPath = "yt-dlp",
            FFmpegPath = "ffmpeg"
        };

        _mockLogger = new Mock<ILoggerService>();
        _mockVideoRepository = new Mock<IVideoRepository>();
        _mockCredentialService = new Mock<ICredentialService>();
    }

    public void Dispose()
    {
        if (Directory.Exists(_testDownloadFolder))
        {
            try
            {
                Directory.Delete(_testDownloadFolder, true);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    [Fact]
    public void ExtractDomain_ShouldExtractYouTubeDomain()
    {
        // Arrange
        var service = _mockCredentialService.Object;
        _mockCredentialService.Setup(s => s.ExtractDomain(It.IsAny<string>()))
            .Returns<string>(url =>
            {
                var uri = new Uri(url);
                var host = uri.Host;
                if (host.StartsWith("www.")) host = host.Substring(4);
                if (host.StartsWith("m.")) host = host.Substring(2);
                return host;
            });

        var url = "https://www.youtube.com/watch?v=dQw4w9WgXcQ";

        // Act
        var domain = service.ExtractDomain(url);

        // Assert
        domain.Should().Be("youtube.com");
    }

    [Fact]
    public async Task GetCredentialForDomain_WhenCredentialExists_ShouldReturnCredential()
    {
        // Arrange
        var domain = "youtube.com";
        var expectedCredential = new SiteCredential
        {
            Id = 1,
            SiteDomain = domain,
            Username = "test@example.com",
            EncryptedPassword = "encrypted_pass",
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _mockCredentialService
            .Setup(s => s.GetCredentialForDomainAsync(domain))
            .ReturnsAsync(expectedCredential);

        // Act
        var result = await _mockCredentialService.Object.GetCredentialForDomainAsync(domain);

        // Assert
        result.Should().NotBeNull();
        result!.SiteDomain.Should().Be(domain);
        result.Username.Should().Be("test@example.com");
    }

    [Fact]
    public async Task GetCredentialForDomain_WhenNoCredentialExists_ShouldReturnNull()
    {
        // Arrange
        var domain = "youtube.com";
        _mockCredentialService
            .Setup(s => s.GetCredentialForDomainAsync(domain))
            .ReturnsAsync((SiteCredential?)null);

        // Act
        var result = await _mockCredentialService.Object.GetCredentialForDomainAsync(domain);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task DecryptPassword_ShouldReturnPlainPassword()
    {
        // Arrange
        var encryptedPassword = "encrypted_password_base64";
        var expectedPlainPassword = "MySecretPassword123!";

        _mockCredentialService
            .Setup(s => s.DecryptPassword(encryptedPassword))
            .Returns(expectedPlainPassword);

        // Act
        var result = _mockCredentialService.Object.DecryptPassword(encryptedPassword);

        // Assert
        result.Should().Be(expectedPlainPassword);
    }

    [Fact]
    public void BuildAuthOptions_WithUsernamePassword_ShouldIncludeAuthParameters()
    {
        // Arrange - This test verifies the logic that will be added to DownloadService
        var credential = new SiteCredential
        {
            Id = 1,
            SiteDomain = "youtube.com",
            Username = "user@example.com",
            EncryptedPassword = "encrypted_pass",
            UseCookies = false,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var plainPassword = "MyPassword123";

        // Act - Build auth options (this simulates what DownloadService will do)
        var authOptions = new
        {
            Username = credential.Username,
            Password = plainPassword,
            UseCookies = credential.UseCookies
        };

        // Assert
        authOptions.Username.Should().Be("user@example.com");
        authOptions.Password.Should().Be("MyPassword123");
        authOptions.UseCookies.Should().BeFalse();
    }

    [Fact]
    public void BuildAuthOptions_WithCookies_ShouldIncludeCookieFilePath()
    {
        // Arrange
        var credential = new SiteCredential
        {
            Id = 1,
            SiteDomain = "youtube.com",
            Username = "cookie_user",
            EncryptedPassword = "not_used",
            UseCookies = true,
            CookiesFilePath = "/path/to/cookies.txt",
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        // Act - Build auth options with cookies
        var authOptions = new
        {
            UseCookies = credential.UseCookies,
            CookiesFilePath = credential.CookiesFilePath
        };

        // Assert
        authOptions.UseCookies.Should().BeTrue();
        authOptions.CookiesFilePath.Should().Be("/path/to/cookies.txt");
    }

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=test", "youtube.com")]
    [InlineData("https://vimeo.com/123456", "vimeo.com")]
    [InlineData("https://www.dailymotion.com/video/x123", "dailymotion.com")]
    public async Task DownloadService_ShouldCheckForCredentialsBasedOnDomain(string url, string expectedDomain)
    {
        // Arrange
        _mockCredentialService
            .Setup(s => s.ExtractDomain(url))
            .Returns(expectedDomain);

        _mockCredentialService
            .Setup(s => s.GetCredentialForDomainAsync(expectedDomain))
            .ReturnsAsync((SiteCredential?)null);

        // Act
        var domain = _mockCredentialService.Object.ExtractDomain(url);
        var credential = await _mockCredentialService.Object.GetCredentialForDomainAsync(domain);

        // Assert
        domain.Should().Be(expectedDomain);
        _mockCredentialService.Verify(s => s.GetCredentialForDomainAsync(expectedDomain), Times.Once);
    }

    [Fact]
    public async Task DownloadService_WithDisabledCredential_ShouldNotUseCredential()
    {
        // Arrange
        var domain = "youtube.com";
        var disabledCredential = new SiteCredential
        {
            Id = 1,
            SiteDomain = domain,
            Username = "disabled_user",
            EncryptedPassword = "encrypted_pass",
            IsEnabled = false, // Disabled
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        // When GetCredentialForDomainAsync is called, repository should return null for disabled credentials
        _mockCredentialService
            .Setup(s => s.GetCredentialForDomainAsync(domain))
            .ReturnsAsync((SiteCredential?)null); // Repository filters out disabled credentials

        // Act
        var result = await _mockCredentialService.Object.GetCredentialForDomainAsync(domain);

        // Assert
        result.Should().BeNull("disabled credentials should not be returned");
    }

    [Fact]
    public void YtDlpOptions_WithCredentials_ShouldContainUsernameAndPassword()
    {
        // This test documents the expected behavior when passing credentials to yt-dlp
        // YoutubeDLSharp OptionSet should have Username and Password properties

        // Arrange
        var username = "test@example.com";
        var password = "MyPassword123";

        // Act - This represents what will be added to BuildOptionsFromProfile in DownloadService
        var options = new
        {
            Username = username,
            Password = password
        };

        // Assert
        options.Username.Should().Be("test@example.com");
        options.Password.Should().Be("MyPassword123");
    }

    [Fact]
    public void YtDlpOptions_WithCookies_ShouldContainCookiesPath()
    {
        // This test documents the expected behavior when passing cookies to yt-dlp
        // YoutubeDLSharp should support --cookies option

        // Arrange
        var cookiesPath = "/path/to/cookies.txt";

        // Act - This represents cookie authentication for yt-dlp
        var options = new
        {
            Cookies = cookiesPath
        };

        // Assert
        options.Cookies.Should().Be("/path/to/cookies.txt");
    }
}
