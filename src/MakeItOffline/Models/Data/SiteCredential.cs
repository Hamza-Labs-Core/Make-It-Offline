using System;

namespace MakeItOffline.Avalonia.Models.Data;

/// <summary>
/// Entity representing authentication credentials for a specific site domain
/// Stores encrypted credentials for downloading private/age-restricted content
/// </summary>
public class SiteCredential
{
    public int Id { get; set; }

    /// <summary>
    /// Site domain (e.g., "youtube.com", "vimeo.com")
    /// Used to match credentials against video URLs
    /// </summary>
    public required string SiteDomain { get; set; }

    /// <summary>
    /// Username or email for authentication
    /// </summary>
    public required string Username { get; set; }

    /// <summary>
    /// The password as the secret store keeps it: "dpapi:…" (Windows), "keychain:&lt;reference&gt;" (macOS),
    /// "secretservice:&lt;reference&gt;" (Linux) or "aesgcm:…" (key file). A value without a prefix is from before
    /// v0.3.18 and is moved to the secret store at the next start. Empty for a cookies-file login.
    /// NEVER store passwords in plain text
    /// </summary>
    public required string EncryptedPassword { get; set; }

    /// <summary>
    /// Whether to use cookies.txt file for authentication instead of username/password
    /// Some sites require cookie-based authentication for private content
    /// </summary>
    public bool UseCookies { get; set; }

    /// <summary>
    /// Path to cookies.txt file (Netscape format)
    /// Used when UseCookies is true
    /// </summary>
    public string? CookiesFilePath { get; set; }

    /// <summary>
    /// Whether this credential is active and should be used
    /// Allows temporarily disabling credentials without deletion
    /// </summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// When this credential was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When this credential was last updated
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
