using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MakeItOffline.Avalonia.Services;

public interface IDatabaseProfileService
{
    IReadOnlyList<DatabaseProfile> GetProfiles();
    DatabaseProfile GetActiveProfile();
    Task<DatabaseProfile> CreateProfileAsync(string name, string? customFilePath = null);
    Task<DatabaseProfile> AddExistingDatabaseAsync(string name, string existingDbPath);
    void RenameProfile(string id, string newName);
    void RemoveProfile(string id, bool deleteFileOnDisk = false);
    Task SwitchProfileAsync(string id);
    event EventHandler? DatabaseSwitched;
}

// Manual downloads, polling and scheduled checks run on different service instances.
// Synchronize the short path change with the start of work, never hold a lock over an await.
internal sealed class LibraryActivity : IDisposable
{
    private static readonly object Sync = new();
    private static int _running;

    public LibraryActivity() { lock (Sync) _running++; }
    public void Dispose() { lock (Sync) _running--; }
    public static bool IsBusy { get { lock (Sync) return _running != 0; } }

    public static void WhileIdle(Action action)
    {
        lock (Sync)
        {
            if (_running != 0) throw new InvalidOperationException(DatabaseProfileService.BusyMessage);
            action();
        }
    }
}

public sealed class DatabaseProfileService : IDatabaseProfileService, IDbContextFactory<MakeItOfflineDbContext>
{
    private sealed record Registry(string ActiveId, DatabaseProfile[] Profiles);
    private readonly string _registryPath;
    private readonly string _defaultPath;
    private readonly ILoggerService _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private volatile Registry _registry;
    internal Func<bool>? IsBusy { get; set; }
    internal DownloadQueueManager? Queue { get; set; }
    public event EventHandler? DatabaseSwitched;

    public DatabaseProfileService(string registryPath, string defaultPath, ILoggerService logger, Func<bool>? isBusy = null)
    {
        _registryPath = Path.GetFullPath(registryPath);
        _defaultPath = Path.GetFullPath(defaultPath);
        _logger = logger;
        IsBusy = isBusy;
        Directory.CreateDirectory(Path.GetDirectoryName(_defaultPath)!);
        if (File.Exists(_registryPath))
        {
            _registry = JsonSerializer.Deserialize<Registry>(File.ReadAllText(_registryPath))
                ?? throw new InvalidDataException("Cannot read the database registry.");
            var active = GetActiveProfile();
            if (active.DatabasePath != _defaultPath && !File.Exists(active.DatabasePath))
            {
                var fallback = _registry.Profiles.FirstOrDefault(p => p.DatabasePath == _defaultPath && File.Exists(_defaultPath))
                    ?? _registry.Profiles.FirstOrDefault(p => File.Exists(p.DatabasePath))
                    ?? throw new FileNotFoundException("Reconnect the drive containing your library.", active.DatabasePath);
                _logger.LogWarning("Library {Path} unavailable, opening {Fallback}", active.DatabasePath, fallback.DatabasePath);
                Save(_registry with { ActiveId = fallback.Id });
            }
        }
        else
        {
            var now = DateTime.UtcNow;
            _registry = new("default", [new("default", "Default Library", _defaultPath, now, now)]);
            Save(_registry);
        }
    }

    public IReadOnlyList<DatabaseProfile> GetProfiles() => Array.AsReadOnly(_registry.Profiles);
    public DatabaseProfile GetActiveProfile()
    {
        var snapshot = _registry;
        return snapshot.Profiles.Single(p => p.Id == snapshot.ActiveId);
    }

    public MakeItOfflineDbContext CreateDbContext()
    {
        var connection = new SqliteConnectionStringBuilder { DataSource = GetActiveProfile().DatabasePath,
            Mode = SqliteOpenMode.ReadWrite };
        return new MakeItOfflineDbContext(new DbContextOptionsBuilder<MakeItOfflineDbContext>()
            .UseSqlite(connection.ToString()).Options);
    }

    public Task<DatabaseProfile> CreateProfileAsync(string name, string? customFilePath = null) =>
        RegisterAsync(name, customFilePath, false);

    public Task<DatabaseProfile> AddExistingDatabaseAsync(string name, string existingDbPath) =>
        RegisterAsync(name, existingDbPath, true);

    private async Task<DatabaseProfile> RegisterAsync(string name, string? path, bool existing)
    {
        Enter();
        try
        {
            name = ValidateName(name);
            var id = Guid.NewGuid().ToString("N");
            path = Path.GetFullPath(path ?? Path.Combine(Path.GetDirectoryName(_defaultPath)!, id + ".db"));
            if (_registry.Profiles.Any(p => string.Equals(p.DatabasePath, path, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("This database is already in the list.");
            await Task.Run(() => InitializeAsync(path, existing));
            var now = DateTime.UtcNow;
            var profile = new DatabaseProfile(id, name, path, now, now);
            Save(_registry with { Profiles = [.. _registry.Profiles, profile] });
            _logger.LogInformation("Registered database {ProfileId} at {Path}", id, path);
            return profile;
        }
        finally { _gate.Release(); }
    }

    private async Task InitializeAsync(string path, bool existing)
    {
        if (existing)
        {
            if (!File.Exists(path)) throw new FileNotFoundException("Database file not found.", path);
            var folder = BackupService.FolderFor(path, _defaultPath);
            var backups = new BackupService(new AppSettings(), _logger, path, folder, null);
            var check = await backups.CheckAsync(path);
            if (!check.IsValid) throw new InvalidDataException(check.Message);
            await backups.BackUpBeforeMigrationAsync();
        }
        else
        {
            // Reserve the filename exclusively. Never truncate a file selected in the save picker.
            using var reservation = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
        }

        using var database = new DatabaseService(path);
        await database.InitializeAsync();
        if (database.SearchIndexPending)
        {
            await using var context = new MakeItOfflineDbContext(new DbContextOptionsBuilder<MakeItOfflineDbContext>()
                .UseSqlite(new SqliteConnectionStringBuilder { DataSource = path }.ToString()).Options);
            await new LibraryIndexSetup(context).BuildSearchIndexAsync();
        }
    }

    public void RenameProfile(string id, string newName)
    {
        Enter();
        try
        {
            var profile = Find(id) with { Name = ValidateName(newName, id) };
            Save(_registry with { Profiles = Replace(profile) });
            _logger.LogInformation("Renamed library {ProfileId} to {Name}", id, profile.Name);
        }
        finally { _gate.Release(); }
    }

    public void RemoveProfile(string id, bool deleteFileOnDisk = false)
    {
        Enter();
        try
        {
            var profile = Find(id);
            if (_registry.ActiveId == id) throw new InvalidOperationException("Switch libraries before removing the active database.");
            Save(_registry with { Profiles = _registry.Profiles.Where(p => p.Id != id).ToArray() });
            if (deleteFileOnDisk)
            {
                SqliteConnection.ClearAllPools();
                File.Delete(profile.DatabasePath);
            }
            _logger.LogInformation("Removed library {ProfileId}, delete file: {Delete}", id, deleteFileOnDisk);
        }
        finally { _gate.Release(); }
    }

    public async Task SwitchProfileAsync(string id)
    {
        Enter();
        try
        {
            if (id == _registry.ActiveId) return;
            var profile = Find(id);
            EnsureIdle();
            await Task.Run(() => InitializeAsync(profile.DatabasePath, true));
            EnsureIdle();
            profile = profile with { LastUsedAtUtc = DateTime.UtcNow };
            void Activate()
            {
                Save(new(id, Replace(profile)));
                SqliteConnection.ClearAllPools();
            }
            LibraryActivity.WhileIdle(() =>
            {
                if (Queue == null) Activate();
                else Queue.SwitchDatabase(Activate);
            });
            _logger.LogInformation("Switched to library {ProfileId} at {Path}", id, profile.DatabasePath);
            DatabaseSwitched?.Invoke(this, EventArgs.Empty);
        }
        finally { _gate.Release(); }
    }

    internal const string BusyMessage = "Pause downloads and wait for running checks to finish before switching databases.";

    private void EnsureIdle()
    {
        if (LibraryActivity.IsBusy || IsBusy?.Invoke() == true)
            throw new InvalidOperationException(BusyMessage);
    }

    private void Enter()
    {
        if (!_gate.Wait(0)) throw new InvalidOperationException("Wait for the current database operation to finish.");
    }

    private DatabaseProfile Find(string id) => _registry.Profiles.FirstOrDefault(p => p.Id == id)
        ?? throw new KeyNotFoundException("Library not found.");

    private DatabaseProfile[] Replace(DatabaseProfile profile) =>
        _registry.Profiles.Select(p => p.Id == profile.Id ? profile : p).ToArray();

    private string ValidateName(string name, string? except = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        name = name.Trim();
        if (_registry.Profiles.Any(p => p.Id != except && p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Choose a different library name.");
        return name;
    }

    private void Save(Registry registry)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_registryPath)!);
        var temp = _registryPath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(registry));
        File.Move(temp, _registryPath, overwrite: true);
        _registry = registry;
    }
}
