using System.Runtime.CompilerServices;
using DiffEngine;
using MakeItOffline.Avalonia.Services;
using VerifyTests;
using VerifyXunit;

namespace MakeItOffline.UI.Tests;

public static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Init()
    {
        RedirectAppData();

        // Disable DiffEngine from launching external diff tools (e.g., Beyond Compare)
        // This prevents unexpected application launches during test runs
        DiffRunner.Disabled = true;

        // Initialize Verify.Xunit with ImageSharp support
        VerifyImageSharp.Initialize();

        // Configure snapshot paths
        Verifier.DerivePathInfo(
            (sourceFile, projectDirectory, type, method) => new(
                directory: Path.Combine(projectDirectory, "__snapshots__"),
                typeName: type.Name,
                methodName: method.Name));
    }

    /// <summary>
    /// Redirects all application data to a throwaway folder before any test runs,
    /// so tests can never touch the developer's real settings or database.
    /// </summary>
    private static void RedirectAppData()
    {
        var root = Path.Combine(Path.GetTempPath(), "MakeItOfflineTests", $"data-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        Environment.SetEnvironmentVariable(AppPaths.DataRootVariable, root);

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
