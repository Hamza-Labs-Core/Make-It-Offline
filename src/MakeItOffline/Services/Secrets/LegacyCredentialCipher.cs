using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace MakeItOffline.Avalonia.Services.Secrets;

/// <summary>
/// Reads passwords saved before v0.3.18, which were encrypted with a key and IV made from the machine and user
/// names (anyone could rebuild them). Only used once, to move such passwords to the secret store.
/// </summary>
internal static class LegacyCredentialCipher
{
    /// <summary>Encrypts the old way, for tests that need an old value.</summary>
    internal static string Encrypt(string secret, string machineName, string userName)
    {
        using var aes = Create(machineName, userName);
        var plain = Encoding.UTF8.GetBytes(secret);
        return Convert.ToBase64String(aes.CreateEncryptor().TransformFinalBlock(plain, 0, plain.Length));
    }

    public static string Decrypt(string stored) => Decrypt(stored, Environment.MachineName, Environment.UserName);

    internal static string Decrypt(string stored, string machineName, string userName)
    {
        try
        {
            using var aes = Create(machineName, userName);
            using var decryptor = aes.CreateDecryptor();
            using var input = new MemoryStream(Convert.FromBase64String(stored));
            using var crypto = new CryptoStream(input, decryptor, CryptoStreamMode.Read);
            using var reader = new StreamReader(crypto, Encoding.UTF8);
            return reader.ReadToEnd();
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            throw new SecretUnavailableException("The saved password was made on another computer or by another user.", ex);
        }
    }

    private static Aes Create(string machineName, string userName)
    {
        var machineId = machineName + userName;
        var key = SHA256.HashData(Encoding.UTF8.GetBytes(machineId + "MakeItOffline-Key"));
        var iv = SHA256.HashData(Encoding.UTF8.GetBytes(machineId + "MakeItOffline-IV"))[..16];
        var aes = Aes.Create();
        aes.Key = key;
        aes.IV = iv;
        return aes;
    }
}
