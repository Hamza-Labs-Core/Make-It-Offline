using System;
using System.IO;
using System.Runtime.CompilerServices;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Tests;

/// <summary>
/// Redirects all application data to a throwaway folder before any test runs,
/// so tests can never touch the developer's real settings or database.
/// </summary>
public static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Init()
    {
        var root = Path.Combine(Path.GetTempPath(), "MakeItOfflineTests", $"data-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        Environment.SetEnvironmentVariable(AppPaths.DataRootVariable, root);
        // Downloads in tests never depend on how full the test machine's disk is
        Environment.SetEnvironmentVariable(SystemDriveInfoProvider.FakeFreeSpaceVariable, "100000");

        AppDomain.CurrentDomain.ProcessExit += (_, _) =>
        {
            try
            {
                Directory.Delete(root, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // A still-open SQLite handle only leaves a temp folder behind
            }
        };
    }
}
