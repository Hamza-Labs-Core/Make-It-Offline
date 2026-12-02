using System;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;

namespace MakeItOffline.Avalonia.Services.Secrets;

/// <summary>
/// Windows: the Data Protection API for the current user, with entropy of the app's own. Only the same Windows
/// user on the same computer can read the value back.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsDpapiProtector : ISecretProtector
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("Make-It-Offline site login v1");

    public string Scheme => "dpapi";

    public string Protect(string secret)
    {
        var plain = Encoding.UTF8.GetBytes(secret);
        try
        {
            return Convert.ToBase64String(ProtectedData.Protect(plain, Entropy, DataProtectionScope.CurrentUser));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plain);
        }
    }

    public string Unprotect(string stored)
    {
        try
        {
            var plain = ProtectedData.Unprotect(Convert.FromBase64String(stored), Entropy, DataProtectionScope.CurrentUser);
            var secret = Encoding.UTF8.GetString(plain);
            CryptographicOperations.ZeroMemory(plain);
            return secret;
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            throw new SecretUnavailableException("The saved password was protected by another Windows user or computer.", ex);
        }
    }

    /// <summary>Nothing is kept outside the database.</summary>
    public void Delete(string stored)
    {
    }
}
