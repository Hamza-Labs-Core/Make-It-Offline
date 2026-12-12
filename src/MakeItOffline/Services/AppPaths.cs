using System;
using System.IO;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Single source of truth for the per-user folders the application stores data in.
/// </summary>
public static class AppPaths
{
    /// <summary>
    /// When set, all application data is stored beneath this folder instead of the user's profile.
    /// The test projects set it so that tests can never read, overwrite or delete real user data.
    /// </summary>
    public const string DataRootVariable = "MAKEITOFFLINE_DATA_ROOT";

    /// <summary>
    /// Root for roaming data (settings)
    /// </summary>
    public static string RoamingRoot => Resolve("Roaming", Environment.SpecialFolder.ApplicationData);

    /// <summary>
    /// Root for machine-local data (database, logs, imports)
    /// </summary>
    public static string LocalRoot => Resolve("Local", Environment.SpecialFolder.LocalApplicationData);

    /// <summary>
    /// The user's home folder (where Tartube may keep "tartube-data"). Under a test data root, a "Home"
    /// folder inside it, so tests never look for or write into the real one.
    /// </summary>
    public static string HomeRoot => Resolve("Home", Environment.SpecialFolder.UserProfile);

    /// <summary>The user's Documents folder, or a "Documents" folder inside a test data root.</summary>
    public static string DocumentsRoot => Resolve("Documents", Environment.SpecialFolder.MyDocuments);

    /// <summary>The user's Videos folder, or a "Videos" folder inside a test data root.</summary>
    public static string VideosRoot => Resolve("Videos", Environment.SpecialFolder.MyVideos);

    /// <summary>Where downloads go until the user chooses another folder.</summary>
    public static string DefaultDownloadFolder => Path.Combine(VideosRoot, "Make-It-Offline");

    public static string DatabaseRegistryPath => Path.Combine(RoamingRoot, "Make-It-Offline", "databases.json");
    public static string DefaultDatabasePath => Path.Combine(LocalRoot, "Make-It-Offline", "makeitoffline.db");
    public static string DatabasePath => (App.ServiceProvider?.GetService(typeof(IDatabaseProfileService))
        as IDatabaseProfileService)?.GetActiveProfile().DatabasePath ?? DefaultDatabasePath;

    private static string Resolve(string overrideFolder, Environment.SpecialFolder defaultFolder)
    {
        var dataRoot = Environment.GetEnvironmentVariable(DataRootVariable);
        return string.IsNullOrWhiteSpace(dataRoot)
            ? Environment.GetFolderPath(defaultFolder)
            : Path.Combine(dataRoot, overrideFolder);
    }
}
