using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

namespace MakeItOffline.Avalonia.Services.Secrets;

/// <summary>
/// macOS: a generic-password item in the user's login Keychain (service "Make-It-Offline", account = a random
/// reference). The database keeps only the reference. Called through the Security framework, so the password is
/// never on a command line.
/// </summary>
[SupportedOSPlatform("macos")]
public sealed class MacKeychainProtector : ISecretProtector
{
    private const string Security = "/System/Library/Frameworks/Security.framework/Security";
    private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    private const int ErrSecSuccess = 0;
    private const int ErrSecItemNotFound = -25300;
    private static readonly byte[] Service = Encoding.UTF8.GetBytes("Make-It-Offline");

    public string Scheme => "keychain";

    public string Protect(string secret)
    {
        var reference = Guid.NewGuid().ToString("N");
        var account = Encoding.UTF8.GetBytes(reference);
        var password = Encoding.UTF8.GetBytes(secret);
        var status = SecKeychainAddGenericPassword(IntPtr.Zero, (uint)Service.Length, Service, (uint)account.Length, account,
            (uint)password.Length, password, out var item);
        Array.Clear(password);
        if (item != IntPtr.Zero)
            CFRelease(item);
        if (status != ErrSecSuccess)
            throw new InvalidOperationException($"The Keychain refused to save the password (status {status}).");
        return reference;
    }

    public string Unprotect(string stored)
    {
        var account = Encoding.UTF8.GetBytes(stored);
        var status = SecKeychainFindGenericPassword(IntPtr.Zero, (uint)Service.Length, Service, (uint)account.Length, account,
            out var length, out var data, out var item);
        try
        {
            if (status != ErrSecSuccess)
                throw new SecretUnavailableException(status == ErrSecItemNotFound
                    ? "The saved password is not in this Mac's Keychain."
                    : $"The Keychain did not give the saved password (status {status}).");
            var bytes = new byte[length];
            Marshal.Copy(data, bytes, 0, (int)length);
            var secret = Encoding.UTF8.GetString(bytes);
            Array.Clear(bytes);
            return secret;
        }
        finally
        {
            if (data != IntPtr.Zero)
                _ = SecKeychainItemFreeContent(IntPtr.Zero, data);
            if (item != IntPtr.Zero)
                CFRelease(item);
        }
    }

    public void Delete(string stored)
    {
        var account = Encoding.UTF8.GetBytes(stored);
        var status = SecKeychainFindGenericPassword(IntPtr.Zero, (uint)Service.Length, Service, (uint)account.Length, account,
            out _, out var data, out var item);
        if (data != IntPtr.Zero)
            _ = SecKeychainItemFreeContent(IntPtr.Zero, data);
        if (status != ErrSecSuccess || item == IntPtr.Zero)
            return;
        try
        {
            _ = SecKeychainItemDelete(item);
        }
        finally
        {
            CFRelease(item);
        }
    }

    [DllImport(Security)]
    private static extern int SecKeychainAddGenericPassword(IntPtr keychain, uint serviceNameLength, byte[] serviceName,
        uint accountNameLength, byte[] accountName, uint passwordLength, byte[] passwordData, out IntPtr itemRef);

    [DllImport(Security)]
    private static extern int SecKeychainFindGenericPassword(IntPtr keychainOrArray, uint serviceNameLength, byte[] serviceName,
        uint accountNameLength, byte[] accountName, out uint passwordLength, out IntPtr passwordData, out IntPtr itemRef);

    [DllImport(Security)]
    private static extern int SecKeychainItemFreeContent(IntPtr attrList, IntPtr data);

    [DllImport(Security)]
    private static extern int SecKeychainItemDelete(IntPtr itemRef);

    [DllImport(CoreFoundation)]
    private static extern void CFRelease(IntPtr cf);
}
