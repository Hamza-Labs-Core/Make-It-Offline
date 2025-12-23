using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for managing site authentication credentials with encryption
/// Uses AES encryption for cross-platform secure password storage
/// </summary>
public class CredentialService : ICredentialService
{
    private readonly ISiteCredentialRepository _repository;
    private readonly ILoggerService _logger;

    // Key and IV for AES encryption (derived from machine-specific data)
    // In production, this should be stored more securely or derived from user-specific data
    private static readonly byte[] _key;
    private static readonly byte[] _iv;

    static CredentialService()
    {
        // Generate a consistent key/IV based on machine GUID
        var machineId = Environment.MachineName + Environment.UserName;
        using var sha256 = SHA256.Create();
        var hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(machineId + "MakeItOffline-Key"));
        _key = hash; // 32 bytes for AES-256

        var ivHash = sha256.ComputeHash(Encoding.UTF8.GetBytes(machineId + "MakeItOffline-IV"));
        _iv = new byte[16]; // 16 bytes for AES IV
        Array.Copy(ivHash, _iv, 16);
    }

    public CredentialService(ISiteCredentialRepository repository, ILoggerService logger)
    {
        _repository = repository;
        _logger = logger;

        _logger.LogDebug("CredentialService initialized");
    }

    public string EncryptPassword(string plainPassword)
    {
        if (string.IsNullOrEmpty(plainPassword))
        {
            _logger.LogDebug("EncryptPassword called with empty password");
            plainPassword = "";
        }

        try
        {
            using var aes = Aes.Create();
            aes.Key = _key;
            aes.IV = _iv;

            var encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
            using var msEncrypt = new System.IO.MemoryStream();
            using var csEncrypt = new CryptoStream(msEncrypt, encryptor, CryptoStreamMode.Write);
            using var swEncrypt = new System.IO.StreamWriter(csEncrypt);

            swEncrypt.Write(plainPassword);
            swEncrypt.Close();

            var encryptedBytes = msEncrypt.ToArray();
            var encryptedBase64 = Convert.ToBase64String(encryptedBytes);

            _logger.LogDebug("Password encrypted successfully");
            return encryptedBase64;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to encrypt password: {ErrorType}", ex.GetType().Name);
            throw;
        }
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
            var encryptedBytes = Convert.FromBase64String(encryptedPassword);

            using var aes = Aes.Create();
            aes.Key = _key;
            aes.IV = _iv;

            var decryptor = aes.CreateDecryptor(aes.Key, aes.IV);
            using var msDecrypt = new System.IO.MemoryStream(encryptedBytes);
            using var csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read);
            using var srDecrypt = new System.IO.StreamReader(csDecrypt);

            var plainPassword = srDecrypt.ReadToEnd();

            _logger.LogDebug("Password decrypted successfully");
            return plainPassword;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to decrypt password: {ErrorType}, Message={Message}",
                ex.GetType().Name, ex.Message);
            throw;
        }
    }

    public async Task<SiteCredential> AddCredentialAsync(
        string siteDomain,
        string username,
        string plainPassword,
        bool useCookies = false,
        string? cookiesFilePath = null)
    {
        _logger.LogInformation("Adding credential for domain: {Domain}, Username={Username}, UseCookies={UseCookies}",
            siteDomain, username, useCookies);

        var encryptedPassword = EncryptPassword(plainPassword);

        var credential = new SiteCredential
        {
            SiteDomain = siteDomain,
            Username = username,
            EncryptedPassword = encryptedPassword,
            UseCookies = useCookies,
            CookiesFilePath = cookiesFilePath,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var result = await _repository.AddAsync(credential);

        _logger.LogInformation("Credential added successfully: Id={Id}, Domain={Domain}",
            result.Id, result.SiteDomain);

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
        _logger.LogInformation("Updating credential: Id={Id}", id);

        var credential = await _repository.GetByIdAsync(id);
        if (credential == null)
        {
            _logger.LogError("Credential not found for update: Id={Id}", id);
            throw new InvalidOperationException($"Credential with ID {id} not found");
        }

        // Update fields if provided
        if (username != null)
        {
            credential.Username = username;
        }

        if (plainPassword != null)
        {
            credential.EncryptedPassword = EncryptPassword(plainPassword);
        }

        if (useCookies.HasValue)
        {
            credential.UseCookies = useCookies.Value;
        }

        if (cookiesFilePath != null)
        {
            credential.CookiesFilePath = cookiesFilePath;
        }

        if (isEnabled.HasValue)
        {
            credential.IsEnabled = isEnabled.Value;
        }

        credential.UpdatedAt = DateTime.UtcNow;

        var result = await _repository.UpdateAsync(credential);

        _logger.LogInformation("Credential updated successfully: Id={Id}, Domain={Domain}",
            result.Id, result.SiteDomain);

        return result;
    }

    public async Task DeleteCredentialAsync(int id)
    {
        _logger.LogInformation("Deleting credential: Id={Id}", id);

        await _repository.DeleteAsync(id);

        _logger.LogInformation("Credential deleted successfully: Id={Id}", id);
    }

    public async Task<SiteCredential?> GetCredentialForDomainAsync(string domain)
    {
        _logger.LogDebug("Getting credential for domain: {Domain}", domain);

        var credential = await _repository.GetByDomainAsync(domain);

        if (credential != null)
        {
            _logger.LogInformation("Credential found for domain: {Domain}, Id={Id}",
                domain, credential.Id);
        }
        else
        {
            _logger.LogDebug("No credential found for domain: {Domain}", domain);
        }

        return credential;
    }

    public async Task<IEnumerable<SiteCredential>> GetAllCredentialsAsync()
    {
        _logger.LogDebug("Getting all credentials");

        var credentials = await _repository.GetAllAsync();
        var count = credentials.Count();

        _logger.LogInformation("Retrieved all credentials: Count={Count}", count);

        return credentials;
    }

    public async Task<IEnumerable<SiteCredential>> GetEnabledCredentialsAsync()
    {
        _logger.LogDebug("Getting enabled credentials");

        var credentials = await _repository.GetEnabledAsync();
        var count = credentials.Count();

        _logger.LogInformation("Retrieved enabled credentials: Count={Count}", count);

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

        try
        {
            // Attempt to decrypt password as a basic validation
            var plainPassword = DecryptPassword(credential.EncryptedPassword);

            // Additional validation would require yt-dlp integration
            // For now, we validate that credentials exist and can be decrypted
            var isValid = !string.IsNullOrEmpty(credential.Username) &&
                         !string.IsNullOrEmpty(plainPassword);

            _logger.LogInformation("Credential validation result: Domain={Domain}, IsValid={IsValid}",
                domain, isValid);

            return isValid;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Credential validation failed: Domain={Domain}, Error={ErrorType}",
                domain, ex.GetType().Name);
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

        try
        {
            var uri = new Uri(url);
            var host = uri.Host;

            // Remove "www." prefix if present
            if (host.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
            {
                host = host.Substring(4);
            }

            // Remove mobile prefix if present (e.g., "m.youtube.com" -> "youtube.com")
            if (host.StartsWith("m.", StringComparison.OrdinalIgnoreCase))
            {
                host = host.Substring(2);
            }

            _logger.LogDebug("Extracted domain from URL: {URL} -> {Domain}", url, host);
            return host;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to extract domain from URL: {URL}, Error={ErrorType}",
                url, ex.GetType().Name);
            return string.Empty;
        }
    }
}
