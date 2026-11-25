using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Ends programs that this application started, when only their command line is known.
/// </summary>
public static class ChildProcesses
{
    private const int ProcessBasicInformation = 0;
    private const int ProcessCommandLineInformation = 60;
    private const int ParentIdIndex = 5;
    private const int BasicInformationFields = 6;

    /// <summary>
    /// End the children that run <paramref name="program"/> with <paramref name="argument"/>, and what they started.
    /// Only needed on Windows, where YoutubeDLSharp uses taskkill, which can take half a minute.
    /// </summary>
    /// <returns>How many were ended</returns>
    public static int Kill(string program, string argument)
    {
        if (!OperatingSystem.IsWindows())
        {
            return 0;
        }

        var killed = 0;
        foreach (var process in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(program)))
        {
            using (process)
            {
                try
                {
                    if (GetParentId(process) == Environment.ProcessId && HasArgument(GetCommandLine(process), argument))
                    {
                        process.Kill(entireProcessTree: true);
                        killed++;
                    }
                }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or AggregateException)
                {
                    // It ended by itself, or belongs to someone else
                }
            }
        }

        return killed;
    }

    /// <summary>
    /// Whether the argument is there as a whole. The address of one video can be the beginning of another.
    /// </summary>
    public static bool HasArgument(string commandLine, string argument)
    {
        for (var start = commandLine.IndexOf(argument, StringComparison.Ordinal);
             start >= 0;
             start = commandLine.IndexOf(argument, start + 1, StringComparison.Ordinal))
        {
            var end = start + argument.Length;
            if ((start == 0 || IsSeparator(commandLine[start - 1])) && (end == commandLine.Length || IsSeparator(commandLine[end])))
            {
                return true;
            }
        }

        return false;

        static bool IsSeparator(char c) => c is ' ' or '"';
    }

    private static int GetParentId(Process process)
    {
        var information = new IntPtr[BasicInformationFields];
        var handle = GCHandle.Alloc(information, GCHandleType.Pinned);
        try
        {
            var status = NtQueryInformationProcess(
                process.Handle, ProcessBasicInformation, handle.AddrOfPinnedObject(), IntPtr.Size * BasicInformationFields, out _);
            return status == 0 ? (int)information[ParentIdIndex] : 0;
        }
        finally
        {
            handle.Free();
        }
    }

    private static string GetCommandLine(Process process)
    {
        _ = NtQueryInformationProcess(process.Handle, ProcessCommandLineInformation, IntPtr.Zero, 0, out var size);
        if (size <= 0)
        {
            return string.Empty;
        }

        var buffer = Marshal.AllocHGlobal(size);
        try
        {
            if (NtQueryInformationProcess(process.Handle, ProcessCommandLineInformation, buffer, size, out _) != 0)
            {
                return string.Empty;
            }

            // A UNICODE_STRING: the length in bytes, the capacity, and a pointer to the text
            var length = (ushort)Marshal.ReadInt16(buffer);
            return Marshal.PtrToStringUni(Marshal.ReadIntPtr(buffer, IntPtr.Size), length / sizeof(char)) ?? string.Empty;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    [DllImport("ntdll.dll")]
    private static extern int NtQueryInformationProcess(
        IntPtr process, int informationClass, IntPtr information, int informationLength, out int returnLength);
}
