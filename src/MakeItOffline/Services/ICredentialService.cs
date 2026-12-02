using System.Collections.Generic;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service interface for managing site authentication credentials
/// Handles encryption, validation, and CRUD operations for credentials
/// </summary>
public interface ICredentialService
{
    /// <summary>
    /// Add a new credential with encrypted password
    /// </summary>
    /// <param name="siteDomain">Site domain (e.g., "youtube.com")</param>
    /// <param name="username">Username or email</param>
    /// <param name="plainPassword">Plain text password (will be encrypted)</param>
    /// <param name="useCookies">Whether to use cookies instead of username/password</param>
    /// <param name="cookiesFilePath">Path to cookies.txt file (if using cookies)</param>
    /// <returns>The created credential entity</returns>
    Task<SiteCredential> AddCredentialAsync(
        string siteDomain,
        string username,
        string plainPassword,
        bool useCookies = false,
        string? cookiesFilePath = null);

    /// <summary>
    /// Update an existing credential
    /// </summary>
    /// <param name="id">Credential ID</param>
    /// <param name="username">New username</param>
    /// <param name="plainPassword">New plain text password (will be encrypted, null to keep existing)</param>
    /// <param name="useCookies">Whether to use cookies</param>
    /// <param name="cookiesFilePath">Path to cookies file</param>
    /// <param name="isEnabled">Whether credential is enabled</param>
    /// <returns>The updated credential entity</returns>
    Task<SiteCredential> UpdateCredentialAsync(
        int id,
        string? username = null,
        string? plainPassword = null,
        bool? useCookies = null,
        string? cookiesFilePath = null,
        bool? isEnabled = null);

    /// <summary>
    /// Delete a credential by ID
    /// </summary>
    Task DeleteCredentialAsync(int id);

    /// <summary>
    /// Get credential for a specific domain
    /// </summary>
    /// <param name="domain">Domain to search for</param>
    /// <returns>First enabled credential for the domain, or null</returns>
    Task<SiteCredential?> GetCredentialForDomainAsync(string domain);

    /// <summary>
    /// Get all credentials (enabled and disabled)
    /// </summary>
    Task<IEnumerable<SiteCredential>> GetAllCredentialsAsync();

    /// <summary>
    /// Get only enabled credentials
    /// </summary>
    Task<IEnumerable<SiteCredential>> GetEnabledCredentialsAsync();

    /// <summary>
    /// Protect a password with the secret store
    /// </summary>
    /// <param name="plainPassword">Plain text password</param>
    /// <returns>What is stored: the scheme, a colon, and the protected value or a reference</returns>
    string EncryptPassword(string plainPassword);

    /// <summary>
    /// Read back a password protected by the secret store (or saved the old way)
    /// </summary>
    /// <param name="encryptedPassword">The stored value</param>
    /// <returns>Decrypted plain text password</returns>
    string DecryptPassword(string encryptedPassword);

    /// <summary>
    /// Validate credentials by attempting to authenticate with the site
    /// </summary>
    /// <param name="domain">Domain to validate credentials for</param>
    /// <returns>True if credentials are valid and authentication succeeds</returns>
    Task<bool> ValidateCredentialsAsync(string domain);

    /// <summary>
    /// Set when passwords are protected by the key file instead of the operating system's secret store.
    /// </summary>
    string? ProtectionWarning { get; }

    /// <summary>
    /// Whether the saved password can be read on this computer (it cannot after a restore on another computer or
    /// user); such a login must have its password entered again.
    /// </summary>
    bool CanReadPassword(SiteCredential credential);

    /// <summary>
    /// Moves passwords saved before the secret store (no scheme prefix) into it. Returns how many were moved.
    /// </summary>
    Task<int> MigrateLegacyPasswordsAsync();

    /// <summary>
    /// Extract domain from a URL
    /// </summary>
    /// <param name="url">Full URL</param>
    /// <returns>Domain portion (e.g., "youtube.com")</returns>
    string ExtractDomain(string url);
}
