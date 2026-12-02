using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Services;

/// <summary>Where saving Settings stands, as the Settings header shows it.</summary>
public enum SettingsSaveState
{
    /// <summary>Nothing changed since Settings was opened.</summary>
    Idle,

    /// <summary>The last change is saved.</summary>
    Saved,

    /// <summary>A field has an error, so the changes wait until it is fixed.</summary>
    Invalid,

    /// <summary>Writing the settings file failed.</summary>
    Failed
}

/// <summary>What one check for changes found and did.</summary>
public sealed record SettingsSaveResult(
    SettingsSaveState State,
    bool Saved,
    IReadOnlyList<string> ChangedParts,
    IReadOnlyList<SettingsProblem> Problems,
    string? Error = null);

/// <summary>
/// Saves Settings by itself: every change is written soon after it is made, as long as no field has an error.
/// Changes are found by comparing the settings with what was last saved, so every field counts, including the
/// ones whose objects do not report changes.
/// </summary>
public sealed class SettingsAutoSaver
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    private readonly Func<AppSettings> _getSettings;
    private readonly Func<AppSettings, Task> _save;
    private readonly SettingsValidator _validator;
    private readonly ILoggerService _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);

    private string _savedJson = string.Empty;
    private string? _checkedJson;
    private string? _failedJson;
    private IReadOnlyList<SettingsProblem> _problems = [];

    public SettingsAutoSaver(
        Func<AppSettings> getSettings,
        Func<AppSettings, Task> save,
        SettingsValidator? validator = null,
        ILoggerService? logger = null)
    {
        _getSettings = getSettings;
        _save = save;
        _validator = validator ?? new SettingsValidator();
        _logger = logger ?? LoggerService.ForContext<SettingsAutoSaver>();
    }

    public SettingsSaveState State { get; private set; } = SettingsSaveState.Idle;

    public IReadOnlyList<SettingsProblem> Problems => _problems;

    /// <summary>
    /// Take the settings as they are now as saved: what was there before Settings opened is not a change.
    /// </summary>
    public IReadOnlyList<SettingsProblem> Accept()
    {
        var settings = _getSettings();
        _savedJson = Serialize(settings);
        _checkedJson = _savedJson;
        _failedJson = null;
        _problems = _validator.Validate(settings);
        State = _problems.Any(p => p.IsError) ? SettingsSaveState.Invalid : SettingsSaveState.Idle;
        return _problems;
    }

    /// <summary>
    /// Save the settings when they changed since the last save and no field has an error.
    /// </summary>
    /// <param name="retryFailed">Also try again when the same changes failed to save before.</param>
    public async Task<SettingsSaveResult> SaveIfChangedAsync(bool retryFailed = false)
    {
        await _gate.WaitAsync();
        try
        {
            var settings = _getSettings();
            var json = Serialize(settings);
            if (json != _checkedJson)
            {
                _checkedJson = json;
                _problems = _validator.Validate(settings);
            }

            if (json == _savedJson)
            {
                if (State is SettingsSaveState.Invalid or SettingsSaveState.Failed)
                {
                    State = SettingsSaveState.Idle;
                }

                return Result(saved: false, []);
            }

            if (_problems.Any(p => p.IsError))
            {
                State = SettingsSaveState.Invalid;
                return Result(saved: false, []);
            }

            if (json == _failedJson && !retryFailed)
            {
                return Result(saved: false, []);
            }

            var changed = ChangedParts(_savedJson, json);
            try
            {
                await _save(settings);
                _savedJson = json;
                _failedJson = null;
                State = SettingsSaveState.Saved;
                _logger.LogInformation("Settings saved automatically. Changed: {ChangedParts}", string.Join(", ", changed));
                return Result(saved: true, changed);
            }
            catch (Exception ex)
            {
                _failedJson = json;
                State = SettingsSaveState.Failed;
                _logger.LogError(ex, "Settings could not be saved. Changed: {ChangedParts}", string.Join(", ", changed));
                return Result(saved: false, changed, ex.Message);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    private SettingsSaveResult Result(bool saved, IReadOnlyList<string> changed, string? error = null) =>
        new(State, saved, changed, _problems, error);

    private static string Serialize(AppSettings settings) => JsonSerializer.Serialize(settings, JsonOptions);

    /// <summary>The names of the top-level settings that differ, never their values (they can be passwords).</summary>
    internal static IReadOnlyList<string> ChangedParts(string before, string after)
    {
        var old = string.IsNullOrEmpty(before) ? null : JsonNode.Parse(before) as JsonObject;
        var current = JsonNode.Parse(after) as JsonObject;
        if (old == null || current == null)
        {
            return ["all"];
        }

        return current
            .Where(pair => !JsonNode.DeepEquals(pair.Value, old[pair.Key]))
            .Select(pair => pair.Key)
            .Concat(old.Where(pair => !current.ContainsKey(pair.Key)).Select(pair => pair.Key))
            .ToList();
    }
}
