using System.Runtime.CompilerServices;
using DiffEngine;
using VerifyTests;
using VerifyXunit;

namespace MakeItOffline.UI.Tests;

public static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Init()
    {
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
}
