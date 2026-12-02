using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services.Secrets;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Site logins. Passwords are kept by the operating system's secret store (<see cref="SecretStore"/>): DPAPI on
/// Windows, the Keychain on macOS, the Secret Service on Linux, or a key file when none of those can be used.
/// Passwords are never logged and never put into exception messages.
/// </summary>
public class CredentialService : ICredentialService
{
    private readonly ISiteCredentialRepository _repository;
    private readonly ILoggerService _logger;
    private readonly SecretStore _store;

    public CredentialService(ISiteCredentialRepository repository, ILoggerService logger)
        : this(repository, logger, SecretStore.CreateDefault())
    {
    }

    public CredentialService(ISiteCredentialRepository repository, ILoggerService logger, SecretStore store)
    {
        _repository = repository;
        _logger = logger;
        _store = store;

        _logger.LogDebug("CredentialService initialized: Scheme={Scheme}, Fallback={Fallback}",
            store.PreferredScheme, store.FallbackWarning != null);
    }

    /// <inheritdoc />
    public string? ProtectionWarning => _store.FallbackWarning;

    public string EncryptPassword(string plainPassword)
    {
        var protectedValue = _store.Protect(plainPassword ?? string.Empty);
        _logger.LogDebug("Password protected with {Scheme}", SecretStore.SchemeOf(protectedValue) ?? "?");
        return protectedValue;
    }

    public string DecryptPassword(string encryptedPassword)
    {
        if (string.IsNullOrEmpty(encryptedPassword))
        {
            _logger.LogWarning("DecryptPassword called with empty encrypted password");
            return string.Empty;
        }

        try
        {
            return _store.Unprotect(encryptedPassword);
        }
        catch (SecretUnavailableException ex)
        {
            _logger.LogWarning("A saved password cannot be read here: {Reason}", ex.Message);
            throw;
        }
    }

    /// <inheritdoc />
    public bool CanReadPassword(SiteCredential credential)
    {
        if (credential.UseCookies || string.IsNullOrEmpty(credential.EncryptedPassword))
            return true;
        try
        {
            _store.Unprotect(credential.EncryptedPassword);
            return true;
        }
        catch (SecretUnavailableException)
        {
            return false;
        }
    }

    /// <inheritdoc />
    public async Task<int> MigrateLegacyPasswordsAsync()
    {
        var all = (await _repository.GetAllAsync()).ToList();
        var moved = 0;
        foreach (var credential in all.Where(c => SecretStore.IsLegacy(c.EncryptedPassword)))
        {
            try
            {
                var plain = LegacyCredentialCipher.Decrypt(credential.EncryptedPassword);
                credential.EncryptedPassword = _store.Protect(plain);
                credential.UpdatedAt = DateTime.UtcNow;
                await _repository.UpdateAsync(credential);
                moved++;
                _logger.LogInformation("Moved the saved password for {Domain} to the {Scheme} store",
                    credential.SiteDomain, SecretStore.SchemeOf(credential.EncryptedPassword) ?? "?");
            }
            catch (SecretUnavailableException)
            {
                // Made on another computer or by another user: it must be entered again, and stays as it is until then
                _logger.LogWarning("The saved password for {Domain} cannot be read here and must be entered again", credential.SiteDomain);
            }
        }

        if (moved > 0)
            _logger.LogInformation("Saved passwords moved to the secret store: {Count}", moved);
        return moved;
    }

    public async Task<SiteCredential> AddCredentialAsync(
        string siteDomain,
        string username,
        string plainPassword,
        bool useCookies = false,
        string? cookiesFilePath = null)
    {
        _logger.LogInformation("Adding credential for domain: {Domain}, UseCookies={UseCookies}", siteDomain, useCookies);

        var credential = new SiteCredential
        {
            SiteDomain = siteDomain,
            Username = username,
            EncryptedPassword = string.IsNullOrEmpty(plainPassword) ? string.Empty : EncryptPassword(plainPassword),
            UseCookies = useCookies,
            CookiesFilePath = cookiesFilePath,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var result = await _repository.AddAsync(credential);

        _logger.LogInformation("Credential added successfully: Id={Id}, Domain={Domain}", result.Id, result.SiteDomain);
        return result;
    }

    public async Task<SiteCredential> UpdateCredentialAsync(
        int id,
        string? username = null,
        string? plainPassword = null,
        bool? useCookies = null,
        string? cookiesFilePath = null,
        bool? isEnabled = null)
    {
        _logger.LogInformation("Updating credential: Id={Id}, NewPassword={NewPassword}", id, plainPassword != null);

        var credential = await _repository.GetByIdAsync(id);
        if (credential == null)
        {
            _logger.LogError("Credential not found for update: Id={Id}", id);
            throw new InvalidOperationException($"Credential with ID {id} not found");
        }

        string? replaced = null;
        if (username != null)
            credential.Username = username;
        if (plainPassword != null)
        {
            replaced = credential.EncryptedPassword;
            credential.EncryptedPassword = plainPassword.Length == 0 ? string.Empty : EncryptPassword(plainPassword);
        }
        if (useCookies.HasValue)
            credential.UseCookies = useCookies.Value;
        if (cookiesFilePath != null)
            credential.CookiesFilePath = cookiesFilePath.Length == 0 ? null : cookiesFilePath;
        if (isEnabled.HasValue)
            credential.IsEnabled = isEnabled.Value;

        credential.UpdatedAt = DateTime.UtcNow;
        var result = await _repository.UpdateAsync(credential);

        // The old secret is removed from the Keychain or keyring only once the new one is saved
        if (!string.IsNullOrEmpty(replaced))
            _store.Delete(replaced);

        _logger.LogInformation("Credential updated successfully: Id={Id}, Domain={Domain}", result.Id, result.SiteDomain);
        return result;
    }

    public async Task DeleteCredentialAsync(int id)
    {
        _logger.LogInformation("Deleting credential: Id={Id}", id);

        var credential = await _repository.GetByIdAsync(id);
        await _repository.DeleteAsync(id);
        if (!string.IsNullOrEmpty(credential?.EncryptedPassword))
            _store.Delete(credential.EncryptedPassword);

        _logger.LogInformation("Credential deleted successfully: Id={Id}", id);
    }

    public async Task<SiteCredential?> GetCredentialForDomainAsync(string domain)
    {
        _logger.LogDebug("Getting credential for domain: {Domain}", domain);

        // A login for "example.com" also serves "videos.example.com"
        var credential = await _repository.GetByDomainAsync(domain);
        var parent = domain;
        while (credential == null && parent.IndexOf('.') is var dot and > 0 && parent.IndexOf('.', dot + 1) > 0)
        {
            parent = parent[(dot + 1)..];
            credential = await _repository.GetByDomainAsync(parent);
        }

        if (credential != null)
            _logger.LogInformation("Credential found for domain: {Domain}, Id={Id}", domain, credential.Id);
        else
            _logger.LogDebug("No credential found for domain: {Domain}", domain);

        return credential;
    }

    public async Task<IEnumerable<SiteCredential>> GetAllCredentialsAsync()
    {
        var credentials = (await _repository.GetAllAsync()).ToList();
        _logger.LogInformation("Retrieved all credentials: Count={Count}", credentials.Count);
        return credentials;
    }

    public async Task<IEnumerable<SiteCredential>> GetEnabledCredentialsAsync()
    {
        var credentials = (await _repository.GetEnabledAsync()).ToList();
        _logger.LogInformation("Retrieved enabled credentials: Count={Count}", credentials.Count);
        return credentials;
    }

    public async Task<bool> ValidateCredentialsAsync(string domain)
    {
        _logger.LogInformation("Validating credentials for domain: {Domain}", domain);

        var credential = await GetCredentialForDomainAsync(domain);
        if (credential == null)
        {
            _logger.LogWarning("No credentials found for validation: {Domain}", domain);
            return false;
        }

        if (credential.UseCookies)
            return !string.IsNullOrEmpty(credential.CookiesFilePath);

        try
        {
            var isValid = !string.IsNullOrEmpty(credential.Username) && !string.IsNullOrEmpty(DecryptPassword(credential.EncryptedPassword));
            _logger.LogInformation("Credential validation result: Domain={Domain}, IsValid={IsValid}", domain, isValid);
            return isValid;
        }
        catch (SecretUnavailableException)
        {
            return false;
        }
    }

    public string ExtractDomain(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            _logger.LogWarning("ExtractDomain called with empty URL");
            return string.Empty;
        }

        var text = url.Trim();
        if (!text.Contains("://", StringComparison.Ordinal))
            text = "https://" + text;
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || string.IsNullOrEmpty(uri.Host) || !uri.Host.Contains('.'))
        {
            _logger.LogDebug("Not a site address: {URL}", url);
            return string.Empty;
        }

        var host = uri.Host.ToLowerInvariant();
        if (host.StartsWith("www.", StringComparison.Ordinal))
            host = host[4..];
        if (host.StartsWith("m.", StringComparison.Ordinal))
            host = host[2..];

        _logger.LogDebug("Extracted domain from URL: {URL} -> {Domain}", url, host);
        return host;
    }
}
