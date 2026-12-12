using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using MakeItOffline.Avalonia.Logging;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Singleton service for managing a fixed pool of terminal instances for parallel operations.
/// The pool size is based on MaxConcurrentDownloads setting.
/// </summary>
public partial class TerminalService : ObservableObject
{
    private static TerminalService? _instance;
    public static TerminalService Instance => _instance ??= new TerminalService();

    private readonly ILoggerService _logger;

    [ObservableProperty]
    private ObservableCollection<TerminalInstance> _terminals = new();

    [ObservableProperty]
    private TerminalInstance? _selectedTerminal;

    public ObservableCollection<TerminalInstance> Sessions { get; } = new();

    [ObservableProperty]
    private int _runningSessionCount;

    private void ShowSession(TerminalInstance terminal)
    {
        if (!Sessions.Contains(terminal))
        {
            terminal.PropertyChanged += OnSessionChanged;
            Sessions.Add(terminal);
        }
        SelectedTerminal = terminal;
        UpdateRunningCount();
    }

    private void OnSessionChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TerminalInstance.Status))
            UpdateRunningCount();
    }

    private void UpdateRunningCount() =>
        RunningSessionCount = Sessions.Count(terminal => terminal.Status == TerminalStatus.Running);

    [ObservableProperty]
    private int _maxTerminals = 3;

    [ObservableProperty]
    private bool _isPoolInitialized = false;

    private TerminalService()
    {
        _logger = LoggerService.ForContext<TerminalService>();
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.ServiceInitialized,
            new { Service = "TerminalService" });
    }

    /// <summary>
    /// Initialize terminal pool based on max concurrent downloads setting.
    /// Should be called on startup and when settings change (only when no downloads active).
    /// </summary>
    public void InitializePool(int maxConcurrent)
    {
        if (maxConcurrent < 1) maxConcurrent = 1;
        if (maxConcurrent > 10) maxConcurrent = 10; // Reasonable cap

        _logger.LogInformation("Event: {Event}, Data: {@Data}", "TerminalPoolInitializing",
            new { MaxConcurrent = maxConcurrent, PreviousSize = MaxTerminals });

        MaxTerminals = maxConcurrent;

        Dispatcher.UIThread.Post(() =>
        {
            foreach (var terminal in Terminals.Where(t => t.SlotIndex >= 0).ToList())
                Terminals.Remove(terminal);
            for (int i = 0; i < maxConcurrent; i++)
            {
                var terminal = new TerminalInstance
                {
                    Id = Guid.NewGuid().ToString(),
                    Title = $"Terminal {i + 1}",
                    Status = TerminalStatus.Idle,
                    SlotIndex = i
                };
                Terminals.Add(terminal);
            }

            IsPoolInitialized = true;
        });

        _logger.LogInformation("Event: {Event}, Data: {@Data}", "TerminalPoolInitialized",
            new { SlotCount = maxConcurrent });
    }

    /// <summary>
    /// Acquire an available terminal slot for an operation.
    /// Returns null if all terminals are busy (caller should wait or queue).
    /// </summary>
    public async Task<TerminalInstance?> AcquireTerminalAsync(string operationTitle)
    {
        if (global::Avalonia.Application.Current == null)
            return null;

        return Dispatcher.UIThread.CheckAccess()
            ? AcquireTerminal(operationTitle)
            : await Dispatcher.UIThread.InvokeAsync(() => AcquireTerminal(operationTitle));
    }

    private TerminalInstance? AcquireTerminal(string operationTitle)
    {
        // An unused slot first, then the free one that was used longest ago
        var available = Terminals.FirstOrDefault(t => t.SlotIndex >= 0 && !t.IsTaken && !Sessions.Contains(t))
                        ?? Terminals.Where(t => t.SlotIndex >= 0 && !t.IsTaken).OrderBy(t => t.LastUsed).FirstOrDefault();
        if (available == null)
            return null;

        Reuse(available, operationTitle);

        _logger.LogDebug("Event: {Event}, Data: {@Data}", "TerminalSlotAcquired",
            new { SlotIndex = available.SlotIndex, Title = operationTitle });
        return available;
    }

    private void Reuse(TerminalInstance terminal, string title)
    {
        terminal.IsTaken = true;
        terminal.LastUsed = DateTime.UtcNow;
        terminal.Clear();
        terminal.Title = title;
        terminal.Status = TerminalStatus.Running;
        ShowSession(terminal);
    }

    /// <summary>
    /// When every pool slot is busy, a finished terminal outside the pool is reused once there are as many of them
    /// as pool slots, the one used longest ago first, so one check after another does not open a tab each.
    /// </summary>
    private TerminalInstance? ReuseFinishedStandalone(string title)
    {
        if (global::Avalonia.Application.Current == null)
            return null;

        TerminalInstance? Pick()
        {
            var finished = Sessions.Where(t => t.SlotIndex < 0 && !t.IsTaken && t.Status != TerminalStatus.Running).ToList();
            if (finished.Count < MaxTerminals)
                return null;
            var oldest = finished.OrderBy(t => t.LastUsed).First();
            Reuse(oldest, title);
            return oldest;
        }

        return Dispatcher.UIThread.CheckAccess() ? Pick() : Dispatcher.UIThread.InvokeAsync(Pick).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Release a terminal back to the pool after operation completes.
    /// The terminal keeps its output for user review but becomes available for new operations.
    /// </summary>
    public void ReleaseTerminal(TerminalInstance terminal, bool success)
    {
        if (terminal == null) return;

        _logger.LogDebug("Event: {Event}, Data: {@Data}", "TerminalSlotReleased",
            new { SlotIndex = terminal.SlotIndex, Title = terminal.Title, Success = success });

        // Complete gives it back, marks it as Completed/Failed and updates UI
        terminal.Complete(success);
    }

    /// <summary>
    /// Get the count of currently active (running) terminals.
    /// </summary>
    public int GetActiveCount()
    {
        return Terminals.Count(t => t.IsTaken);
    }

    /// <summary>
    /// Get the count of available (idle) terminals.
    /// </summary>
    public int GetAvailableCount()
    {
        return Terminals.Count(t => !t.IsTaken);
    }

    /// <summary>
    /// Check if pool can be resized (only when no operations are running).
    /// </summary>
    public bool CanResizePool()
    {
        return GetActiveCount() == 0;
    }

    /// <summary>
    /// Legacy method - creates a terminal outside the pool.
    /// For backward compatibility, but prefer AcquireTerminalAsync for new code.
    /// </summary>
    [Obsolete("Use AcquireTerminalAsync for pool-managed terminals")]
    public TerminalInstance CreateTerminal(string title)
    {
        // If pool not initialized, initialize with default
        if (!IsPoolInitialized)
        {
            InitializePool(3);
        }

        // Try to acquire from pool
        var terminal = AcquireTerminalAsync(title).GetAwaiter().GetResult();
        if (terminal != null)
        {
            return terminal;
        }

        terminal = ReuseFinishedStandalone(title);
        if (terminal != null)
        {
            return terminal;
        }

        // Fallback: create a non-pooled terminal (reused once there are enough of them)
        _logger.LogWarning("Event: {Event}, Data: {@Data}", "TerminalCreatedOutsidePool",
            new { Title = title, PoolSize = Terminals.Count });

        return CreateStandaloneTerminal(title);
    }

    public TerminalInstance CreateStandaloneTerminal(string title)
    {
        var newTerminal = new TerminalInstance
        {
            Id = Guid.NewGuid().ToString(),
            Title = title,
            Status = TerminalStatus.Running,
            IsTaken = true,
            LastUsed = DateTime.UtcNow,
            SlotIndex = -1 // Not in pool
        };

        Dispatcher.UIThread.Post(() =>
        {
            Terminals.Add(newTerminal);
            ShowSession(newTerminal);
        });

        return newTerminal;
    }

    /// <summary>
    /// Closes a finished session and keeps the download slot available for future work.
    /// </summary>
    public void CloseTerminal(TerminalInstance terminal)
    {
        if (!terminal.CanClose)
            return;

        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.TerminalClosed,
            new { TerminalId = terminal.Id, Title = terminal.Title, Status = terminal.Status.ToString() });

        Dispatcher.UIThread.Post(() =>
        {
            if (terminal.CanClose && !terminal.IsTaken)
                RemoveSession(terminal);
        });
    }

    /// <summary>
    /// Selects an existing terminal session matching an operation, or opens a standalone snapshot terminal
    /// with the operation's captured output so the user can inspect it in the Terminal tab.
    /// </summary>
    public TerminalInstance OpenOrSelectOperationOutput(string title, string output, bool failed)
    {
        TerminalInstance Run()
        {
            var normalized = title.StartsWith("Check ", StringComparison.OrdinalIgnoreCase)
                ? "Check: " + title["Check ".Length..]
                : title;

            var existing = Sessions.LastOrDefault(t =>
                string.Equals(t.Title, title, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(t.Title, normalized, StringComparison.OrdinalIgnoreCase));

            if (existing != null)
            {
                if (string.IsNullOrWhiteSpace(existing.Output) && !string.IsNullOrWhiteSpace(output))
                    existing.Output = output;
                SelectedTerminal = existing;
                return existing;
            }

            var snapshot = new TerminalInstance
            {
                Id = Guid.NewGuid().ToString(),
                Title = title,
                Output = output,
                Status = failed ? TerminalStatus.Failed : TerminalStatus.Completed,
                IsTaken = false,
                LastUsed = DateTime.UtcNow,
                SlotIndex = -1
            };
            Terminals.Add(snapshot);
            ShowSession(snapshot);
            return snapshot;
        }

        if (global::Avalonia.Application.Current == null || Dispatcher.UIThread.CheckAccess())
            return Run();

        return Dispatcher.UIThread.InvokeAsync(Run).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Clears output from all idle terminals.
    /// Does not affect running terminals.
    /// </summary>
    public void ClearCompleted()
    {
        Dispatcher.UIThread.Post(() =>
        {
            foreach (var terminal in Sessions.Where(t => !t.IsTaken && t.Status != TerminalStatus.Running).ToList())
                RemoveSession(terminal);
        });
    }

    private void RemoveSession(TerminalInstance terminal)
    {
        var wasSelected = SelectedTerminal == terminal;
        terminal.PropertyChanged -= OnSessionChanged;
        Sessions.Remove(terminal);
        if (terminal.SlotIndex < 0)
            Terminals.Remove(terminal);
        else
            terminal.Clear();
        if (wasSelected)
            SelectedTerminal = Sessions.LastOrDefault();
        UpdateRunningCount();
    }
}

/// <summary>
/// Represents a single terminal instance in the pool
/// </summary>
public partial class TerminalInstance : ObservableObject
{
    private static readonly ILoggerService _logger = LoggerService.ForContext<TerminalInstance>();

    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Whether an operation is using this terminal.
    /// </summary>
    public bool IsTaken { get; set; }

    /// <summary>
    /// When an operation last took this terminal; the one used longest ago is reused first.
    /// </summary>
    public DateTime LastUsed { get; set; }

    /// <summary>
    /// Index in the terminal pool (0-based). -1 if not in pool.
    /// </summary>
    public int SlotIndex { get; set; } = -1;

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanClose))]
    private TerminalStatus _status = TerminalStatus.Idle;

    public bool CanClose => Status is TerminalStatus.Completed or TerminalStatus.Failed;

    /// <summary>
    /// Called when Status changes - notifies that StatusBrush also changed
    /// </summary>
    partial void OnStatusChanged(TerminalStatus value)
    {
        OnPropertyChanged(nameof(StatusBrush));
    }

    [ObservableProperty]
    private string _output = string.Empty;

    private readonly StringBuilder _outputBuilder = new();

    /// <summary>
    /// Also receives every line, synchronously (e.g. the download item, which keeps its output after the
    /// terminal is reused). Set while a download owns the terminal.
    /// </summary>
    public Action<string>? Mirror { get; set; }

    public SolidColorBrush StatusBrush => Status switch
    {
        TerminalStatus.Idle => new SolidColorBrush(Colors.Gray),
        TerminalStatus.Running => new SolidColorBrush(Colors.DodgerBlue),
        TerminalStatus.Completed => new SolidColorBrush(Colors.LimeGreen),
        TerminalStatus.Failed => new SolidColorBrush(Colors.Tomato),
        _ => new SolidColorBrush(Colors.Gray)
    };

    /// <summary>
    /// Updates the terminal tab title (thread-safe)
    /// </summary>
    public void SetTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            return;

        if (global::Avalonia.Application.Current == null || Dispatcher.UIThread.CheckAccess())
        {
            Title = title;
        }
        else
        {
            Dispatcher.UIThread.Post(() => Title = title);
        }
    }

    /// <summary>
    /// Appends a line to the terminal output (thread-safe)
    /// </summary>
    public void AppendLine(string line)
    {
        Mirror?.Invoke(line);
        Dispatcher.UIThread.Post(() =>
        {
            _outputBuilder.AppendLine(line);
            Output = _outputBuilder.ToString();
        });
    }

    /// <summary>
    /// Marks the terminal as completed or failed
    /// </summary>
    public void Complete(bool success)
    {
        var newStatus = success ? TerminalStatus.Completed : TerminalStatus.Failed;
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.TerminalCompleted,
            new { TerminalId = Id, Title = Title, Success = success, Status = newStatus.ToString() });

        void Finish()
        {
            Status = newStatus;
            IsTaken = false;
            // StatusBrush notification is handled automatically by OnStatusChanged
        }

        // At once on the UI thread, so the next operation started right after can take this terminal
        if (global::Avalonia.Application.Current == null || Dispatcher.UIThread.CheckAccess())
            Finish();
        else
            Dispatcher.UIThread.Post(Finish);
    }

    /// <summary>
    /// Clears the terminal output
    /// </summary>
    public void Clear()
    {
        Dispatcher.UIThread.VerifyAccess();
        _outputBuilder.Clear();
        Output = string.Empty;
    }
}

/// <summary>
/// Status of a terminal instance
/// </summary>
public enum TerminalStatus
{
    /// <summary>Available for new operation</summary>
    Idle,
    /// <summary>Currently executing an operation</summary>
    Running,
    /// <summary>Operation completed successfully</summary>
    Completed,
    /// <summary>Operation failed</summary>
    Failed
}
