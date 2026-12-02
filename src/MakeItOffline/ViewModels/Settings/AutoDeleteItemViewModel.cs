using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls.ApplicationLifetimes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Logging;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.ViewModels.Settings;

/// <summary>
/// "Auto-delete…" of a channel, playlist or library folder: its switch and its own "older than" days (empty: the
/// default in Settings). Turning it on asks first, for that item; Cancel leaves it off and saves nothing. While the
/// switch in Settings is off the dialog says so and offers to open Settings.
/// </summary>
public partial class AutoDeleteItemViewModel : ViewModelBase
{
    private readonly IAutoDeleteService _autoDelete;
    private readonly Func<AppSettings> _settings;
    private readonly ILoggerService _logger = LoggerService.ForContext<AutoDeleteItemViewModel>();
    private bool _wasOn;

    public AutoDeleteItemViewModel(IAutoDeleteService autoDelete, Func<AppSettings> settings, AutoDeleteItemKind kind, int id, string name)
    {
        _autoDelete = autoDelete;
        _settings = settings;
        Kind = kind;
        Id = id;
        Name = name;
    }

    /// <summary>Shows the dialog. Tests and the CLI replace it; by default it is a dialog over the main window.</summary>
    public static Func<AutoDeleteItemViewModel, Task> Show { get; set; } = ShowDialogAsync;

    /// <summary>Asks the main window to show Settings → Library &amp; storage.</summary>
    public static event Action? OpenSettingsRequested;

    /// <summary>An item's auto-delete was saved: the lists showing its indicator read it again.</summary>
    public static event Action<AutoDeleteItemKind, int, bool>? Changed;

    public AutoDeleteItemKind Kind { get; }

    public int Id { get; }

    public string Name { get; }

    public string Title => $"Auto-delete: {Name}";

    public string KindText => new AutoDeleteItem(Kind, Id, Name, null).KindText;

    public string SwitchLabel => $"Auto-delete old videos of this {KindText}";

    [ObservableProperty]
    private bool _isOn;

    /// <summary>Its own "older than", in days; empty uses the default in Settings.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DaysError), nameof(HasDaysError))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string _daysText = string.Empty;

    [ObservableProperty]
    private string? _statusText;

    public bool IsMasterOff => !_settings().AutoDeleteEnabled;

    public string MasterOffText => "Auto-delete is off in Settings → Library & storage, so nothing is deleted anywhere until you turn it on there.";

    public string DaysHint => $"Empty: {_settings().AutoDeleteOlderThanDays} days, the default in Settings.";

    public string? DaysError => ParseDays(DaysText, out _) ? null : "Enter a number of days from 1 to 36500, or leave it empty.";

    public bool HasDaysError => DaysError != null;

    /// <summary>Raised when the dialog should close.</summary>
    public event Action? CloseRequested;

    /// <summary>Opens the dialog of an item with the app's services. Does nothing without them (design time).</summary>
    public static async Task OpenAsync(AutoDeleteItemKind kind, int id, string name)
    {
        var services = App.ServiceProvider;
        var autoDelete = services?.GetService(typeof(IAutoDeleteService)) as IAutoDeleteService;
        var settings = services?.GetService(typeof(AppSettings)) as AppSettings;
        if (autoDelete == null || settings == null)
        {
            LoggerService.ForContext<AutoDeleteItemViewModel>().LogWarning("Auto-delete dialog not shown: no auto-delete service");
            return;
        }

        var dialog = new AutoDeleteItemViewModel(autoDelete, () => settings, kind, id, name);
        await dialog.LoadAsync();
        await Show(dialog);
    }

    /// <summary>Reads the item's switch and days.</summary>
    public async Task LoadAsync()
    {
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick, new { Action = "OpenAutoDelete", Kind, Id, Name });
        var state = await _autoDelete.GetItemAsync(Kind, Id);
        _wasOn = state?.IsOn ?? false;
        IsOn = _wasOn;
        DaysText = state?.Item.OlderThanDays?.ToString() ?? string.Empty;
        if (state == null)
            StatusText = $"This {KindText} is no longer in the library.";
    }

    private bool CanSave() => ParseDays(DaysText, out _);

    /// <summary>Saves; turning it on asks first and Cancel there leaves it off with nothing saved. Returns whether it saved.</summary>
    [RelayCommand(CanExecute = nameof(CanSave))]
    public async Task<bool> SaveAsync()
    {
        ParseDays(DaysText, out var days);
        var item = new AutoDeleteItem(Kind, Id, Name, days);
        if (IsOn && !_wasOn)
        {
            var settings = _settings();
            var effective = days ?? settings.AutoDeleteOlderThanDays;
            var question = new AutoDeleteConfirmViewModel($"Turn on auto-delete for {Name}?", AutoDeleteText.ForItem(settings, item, effective));
            var counting = question.CountAsync(() => _autoDelete.PreviewAsync(item));
            var yes = await AutoDeleteConfirmViewModel.Ask(question);
            await counting;
            if (!yes)
            {
                IsOn = false;
                StatusText = "Auto-delete was not turned on.";
                _logger.LogInformation("Auto-delete for {Kind} {Name} left off: the question was cancelled", Kind, Name);
                return false;
            }
        }

        try
        {
            await _autoDelete.SetItemAsync(Kind, Id, IsOn, days);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Saving auto-delete of {Kind} {Name} failed", Kind, Name);
            StatusText = $"Could not save: {ex.Message}";
            return false;
        }

        _wasOn = IsOn;
        Changed?.Invoke(Kind, Id, IsOn);
        CloseRequested?.Invoke();
        return true;
    }

    [RelayCommand]
    private void Cancel()
    {
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick, new { Action = "CloseAutoDelete", Kind, Name });
        CloseRequested?.Invoke();
    }

    [RelayCommand]
    private void OpenSettings()
    {
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.UserClick, new { Action = "OpenAutoDeleteSettings", Kind, Name });
        CloseRequested?.Invoke();
        OpenSettingsRequested?.Invoke();
    }

    /// <summary>Empty is the default (null); otherwise 1 to 36500 days.</summary>
    public static bool ParseDays(string? text, out int? days)
    {
        days = null;
        if (string.IsNullOrWhiteSpace(text))
            return true;
        if (int.TryParse(text.Trim(), out var value) && value is >= 1 and <= 36500)
        {
            days = value;
            return true;
        }

        return false;
    }

    private static async Task ShowDialogAsync(AutoDeleteItemViewModel dialog)
    {
        if (global::Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop
            && (desktop.Windows.LastOrDefault(w => w.IsActive) ?? desktop.MainWindow) is { } owner)
            await new Views.AutoDeleteItemDialog(dialog).ShowDialog(owner);
    }
}
