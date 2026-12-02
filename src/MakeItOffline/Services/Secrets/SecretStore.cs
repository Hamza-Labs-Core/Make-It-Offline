using System;
using System.Collections.Generic;
using System.Linq;
using Serilog;

namespace MakeItOffline.Avalonia.Services.Secrets;

/// <summary>
/// Protects site passwords with the best store this computer has, and reads back values written by any of them.
/// A stored value starts with its scheme ("dpapi:", "keychain:", "secretservice:", "aesgcm:"); a value without one is
/// from before v0.3.18 and is read with the old key until it is moved (<see cref="IsLegacy"/>).
/// When the preferred store fails, the key file is used and <see cref="FallbackWarning"/> says so.
/// </summary>
public sealed class SecretStore
{
    /// <summary>Shown wherever logins are, when passwords are not in the operating system's store.</summary>
    public const string KeyFileWarning =
        "Passwords are protected by a key file on this computer, not by the system's secret store. Anyone who can read your files could read them.";

    private readonly ISecretProtector _preferred;
    private readonly ISecretProtector _fallback;
    private readonly Dictionary<string, ISecretProtector> _byScheme;
    private string? _fallbackWarning;

    public SecretStore(ISecretProtector preferred, ISecretProtector fallback, IEnumerable<ISecretProtector>? readers = null, string? fallbackWarning = null)
    {
        _preferred = preferred;
        _fallback = fallback;
        _byScheme = new[] { preferred, fallback }.Concat(readers ?? [])
            .GroupBy(p => p.Scheme, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        _fallbackWarning = fallbackWarning ?? (ReferenceEquals(preferred, fallback) || preferred.Scheme == fallback.Scheme ? KeyFileWarning : null);
    }

    /// <summary>The scheme new passwords are saved with.</summary>
    public string PreferredScheme => _fallbackWarning != null ? _fallback.Scheme : _preferred.Scheme;

    /// <summary>Set when passwords are protected less well than by the operating system's store.</summary>
    public string? FallbackWarning => _fallbackWarning;

    /// <summary>
    /// The store for this computer. Tests (a data root override, or external programs suppressed) always get the key
    /// file under their own data root, so they never touch the real Keychain, keyring or the user's DPAPI secrets.
    /// </summary>
    public static SecretStore CreateDefault()
    {
        var file = new FileKeyProtector(FileKeyProtector.DefaultKeyFile);
        var isolated = SystemShell.IsSuppressed || !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(AppPaths.DataRootVariable));
        if (isolated)
        {
            Log.Information("Site passwords use the key file (test or isolated data)");
            return new SecretStore(file, file);
        }

        if (OperatingSystem.IsWindows())
            return new SecretStore(new WindowsDpapiProtector(), file);
        if (OperatingSystem.IsMacOS())
            return new SecretStore(new MacKeychainProtector(), file);
        if (OperatingSystem.IsLinux())
        {
            if (LinuxSecretServiceProtector.IsAvailable())
                return new SecretStore(new LinuxSecretServiceProtector(), file);
            Log.Warning("secret-tool (libsecret) is not installed: site passwords use the key file");
            return new SecretStore(file, file, [new LinuxSecretServiceProtector()]);
        }

        return new SecretStore(file, file);
    }

    /// <summary>Whether a stored value is from before the secret store (no known scheme prefix).</summary>
    public static bool IsLegacy(string stored) => !string.IsNullOrEmpty(stored) && SchemeOf(stored) == null;

    /// <summary>The schemes any version of the app writes.</summary>
    public static readonly IReadOnlySet<string> KnownSchemes = new HashSet<string>(["dpapi", "keychain", "secretservice", "aesgcm"], StringComparer.Ordinal);

    /// <summary>The scheme of a stored value, or null for an old value.</summary>
    public static string? SchemeOf(string stored)
    {
        var colon = stored.IndexOf(':');
        return colon > 0 && KnownSchemes.Contains(stored[..colon]) ? stored[..colon] : null;
    }

    public string Protect(string secret)
    {
        if (_fallbackWarning == null)
        {
            try
            {
                return $"{_preferred.Scheme}:{_preferred.Protect(secret)}";
            }
            catch (Exception ex)
            {
                // The type only: the message of a store's error never holds the secret, but stay safe
                _fallbackWarning = KeyFileWarning;
                Log.Warning("The {Scheme} secret store failed ({ErrorType}: {Message}); site passwords now use the key file",
                    _preferred.Scheme, ex.GetType().Name, ex.Message);
            }
        }

        return $"{_fallback.Scheme}:{_fallback.Protect(secret)}";
    }

    /// <exception cref="SecretUnavailableException">It cannot be read on this computer or by this user.</exception>
    public string Unprotect(string stored)
    {
        if (string.IsNullOrEmpty(stored))
            return string.Empty;
        if (SchemeOf(stored) is not { } scheme)
            return LegacyCredentialCipher.Decrypt(stored);
        var (protector, payload) = Split(stored);
        if (protector == null)
            throw new SecretUnavailableException($"The saved password is kept in a store this computer does not have ({scheme}).");
        try
        {
            return protector.Unprotect(payload);
        }
        catch (SecretUnavailableException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new SecretUnavailableException($"The {protector.Scheme} secret store could not give the saved password.", ex);
        }
    }

    /// <summary>Removes the secret from the operating system's store; never fails.</summary>
    public void Delete(string stored)
    {
        var (protector, payload) = Split(stored ?? string.Empty);
        if (protector == null)
            return;
        try
        {
            protector.Delete(payload);
        }
        catch (Exception ex)
        {
            Log.Warning("Could not remove a saved password from the {Scheme} store: {ErrorType}", protector.Scheme, ex.GetType().Name);
        }
    }

    private (ISecretProtector? Protector, string Payload) Split(string stored)
    {
        var colon = stored.IndexOf(':');
        if (colon <= 0 || !_byScheme.TryGetValue(stored[..colon], out var protector))
            return (null, stored);
        return (protector, stored[(colon + 1)..]);
    }
}
