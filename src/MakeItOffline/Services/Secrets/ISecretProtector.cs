using System;

namespace MakeItOffline.Avalonia.Services.Secrets;

/// <summary>
/// Keeps a secret (a site password) safe. What it returns is stored in the database after the protector's
/// <see cref="Scheme"/> and a colon, e.g. "dpapi:…". For the Keychain and the Secret Service that is only a random
/// reference; the secret itself lives in the operating system's store.
/// </summary>
public interface ISecretProtector
{
    /// <summary>The prefix of stored values: "dpapi", "keychain", "secretservice" or "aesgcm".</summary>
    string Scheme { get; }

    /// <summary>Protects a secret and returns what is stored (without the scheme prefix).</summary>
    string Protect(string secret);

    /// <summary>Reads back a secret from what <see cref="Protect"/> returned.</summary>
    /// <exception cref="SecretUnavailableException">It cannot be read here (another computer or user, tampered, missing).</exception>
    string Unprotect(string stored);

    /// <summary>Removes the secret from the operating system's store, when it is kept there.</summary>
    void Delete(string stored);
}

/// <summary>
/// A stored secret cannot be read on this computer or by this user. Never carries the secret itself.
/// </summary>
public sealed class SecretUnavailableException(string message, Exception? inner = null) : Exception(message, inner);
