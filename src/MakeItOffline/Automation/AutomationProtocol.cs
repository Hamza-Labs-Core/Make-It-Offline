using System;
using System.IO;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace MakeItOffline.Avalonia.Automation;

/// <summary>
/// One command sent by the command line to the running application.
/// </summary>
public sealed record AutomationRequest(string[] Args, string WorkingDirectory);

/// <summary>
/// The answer of the application. The message is an error message when <see cref="Ok"/> is false.
/// </summary>
public sealed record AutomationResponse(bool Ok, string Message);

/// <summary>
/// Name of the local channel between the command line and the application.
/// </summary>
public static class AutomationChannel
{
    /// <summary>
    /// Each user and data folder has its own channel, so commands never reach an application with other data.
    /// </summary>
    public static string GetName(string dataRoot)
    {
        var id = $"{Environment.UserName}|{Path.GetFullPath(dataRoot).ToUpperInvariant()}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(id));
        return $"make-it-offline-{Convert.ToHexString(hash)[..16]}";
    }

    /// <summary>
    /// Whether an application listens on the channel, without waiting for one.
    /// </summary>
    public static bool Exists(string name)
    {
        return OperatingSystem.IsWindows()
            ? Directory.GetFiles(@"//./pipe/", name).Length > 0
            : File.Exists(GetSocketPath(name));
    }

    /// <summary>
    /// Whether the channel is only what an application left behind. Unlike on Windows, it is a file that stays after a crash.
    /// </summary>
    public static bool IsAbandoned(string name)
    {
        if (OperatingSystem.IsWindows())
        {
            return false;
        }

        try
        {
            using var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
            socket.Connect(new UnixDomainSocketEndPoint(GetSocketPath(name)));
            return false;
        }
        catch (SocketException ex)
        {
            return ex.SocketErrorCode is SocketError.ConnectionRefused or SocketError.AddressNotAvailable;
        }
    }

    /// <summary>
    /// Where .NET keeps the channel on Linux and macOS.
    /// </summary>
    public static string GetSocketPath(string name) => Path.Combine(Path.GetTempPath(), $"CoreFxPipe_{name}");
}

/// <summary>
/// A command that cannot be carried out, with a message for the person who typed it.
/// </summary>
public sealed class AutomationException(string message) : Exception(message);
