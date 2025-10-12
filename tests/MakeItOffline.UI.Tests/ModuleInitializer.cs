using System.Runtime.CompilerServices;
using VerifyTests;

namespace MakeItOffline.UI.Tests;

public static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Init()
    {
        // Initialize Verify.Xunit with ImageSharp support
        VerifyImageSharp.Initialize();
        
        // Configure snapshot paths
        DerivePathInfo(
            (sourceFile, projectDirectory, type, method) => new(
                directory: Path.Combine(projectDirectory, "__snapshots__"),
                typeName: type.Name,
                methodName: method.Name));
    }
}
