using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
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
    private readonly SemaphoreSlim _poolLock = new(1, 1);

    [ObservableProperty]
    private ObservableCollection<TerminalInstance> _terminals = new();

    [ObservableProperty]
    private TerminalInstance? _selectedTerminal;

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
            Terminals.Clear();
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

            if (Terminals.Count > 0)
            {
                SelectedTerminal = Terminals[0];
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
        await _poolLock.WaitAsync();
        try
        {
            // The status changes later, on the UI thread, so it cannot tell whether a terminal is taken
            var available = Terminals.FirstOrDefault(t => !t.IsTaken);

            if (available != null)
            {
                available.IsTaken = true;
                _logger.LogDebug("Event: {Event}, Data: {@Data}", "TerminalSlotAcquired",
                    new { SlotIndex = available.SlotIndex, Title = operationTitle });

                Dispatcher.UIThread.Post(() =>
                {
                    available.Clear();
                    available.Title = operationTitle;
                    available.Status = TerminalStatus.Running;
                    SelectedTerminal = available;
                });

                return available;
            }

            _logger.LogDebug("Event: {Event}, Data: {@Data}", "TerminalSlotUnavailable",
                new { RequestedTitle = operationTitle, BusySlots = Terminals.Count });

            return null;
        }
        finally
        {
            _poolLock.Release();
        }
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

        // After a brief delay, mark as Idle so it can be reused
        // The output stays visible until next operation acquires it
        _ = Task.Run(async () =>
        {
            await Task.Delay(500); // Brief pause to show completion status
            Dispatcher.UIThread.Post(() =>
            {
                // Only set to Idle if still in completed/failed state (not already acquired)
                if (terminal.Status == TerminalStatus.Completed || terminal.Status == TerminalStatus.Failed)
                {
                    terminal.Status = TerminalStatus.Idle;
                    // StatusBrush notification is handled automatically by OnStatusChanged
                }
            });
        });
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

        // Fallback: create a non-pooled terminal (will accumulate)
        _logger.LogWarning("Event: {Event}, Data: {@Data}", "TerminalCreatedOutsidePool",
            new { Title = title, PoolSize = Terminals.Count });

        var newTerminal = new TerminalInstance
        {
            Id = Guid.NewGuid().ToString(),
            Title = title,
            Status = TerminalStatus.Running,
            IsTaken = true,
            SlotIndex = -1 // Not in pool
        };

        Dispatcher.UIThread.Post(() =>
        {
            Terminals.Add(newTerminal);
            SelectedTerminal = newTerminal;
        });

        return newTerminal;
    }

    /// <summary>
    /// Closes a terminal (removes from collection).
    /// Only works for non-pooled terminals (SlotIndex == -1).
    /// Pooled terminals are never removed, only released.
    /// </summary>
    public void CloseTerminal(TerminalInstance terminal)
    {
        if (terminal.SlotIndex >= 0)
        {
            // Pooled terminal - just release it, unless something still writes to it
            if (!terminal.IsTaken)
            {
                ReleaseTerminal(terminal, terminal.Status == TerminalStatus.Completed);
            }

            return;
        }

        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.TerminalClosed,
            new { TerminalId = terminal.Id, Title = terminal.Title, Status = terminal.Status.ToString() });

        Dispatcher.UIThread.Post(() =>
        {
            Terminals.Remove(terminal);
            if (SelectedTerminal == terminal && Terminals.Count > 0)
            {
                SelectedTerminal = Terminals[^1];
            }
            else if (Terminals.Count == 0)
            {
                SelectedTerminal = null;
            }
        });
    }

    /// <summary>
    /// Clears output from all idle terminals.
    /// Does not affect running terminals.
    /// </summary>
    public void ClearCompleted()
    {
        var clearedCount = 0;

        Dispatcher.UIThread.Post(() =>
        {
            foreach (var terminal in Terminals.Where(t => t.Status != TerminalStatus.Running))
            {
                terminal.Clear();
                terminal.Title = $"Terminal {terminal.SlotIndex + 1}";
                clearedCount++;
            }
        });

        _logger.LogInformation("Event: {Event}, Data: {@Data}", "TerminalsClearCompleted",
            new { ClearedCount = clearedCount });
    }

    /// <summary>
    /// Clears output from all terminals (including running ones).
    /// </summary>
    public void ClearAll()
    {
        _logger.LogInformation("Event: {Event}, Data: {@Data}", "TerminalsClearAll",
            new { TerminalCount = Terminals.Count });

        Dispatcher.UIThread.Post(() =>
        {
            foreach (var terminal in Terminals)
            {
                terminal.Clear();
                terminal.Title = $"Terminal {terminal.SlotIndex + 1}";
            }
        });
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
    /// Index in the terminal pool (0-based). -1 if not in pool.
    /// </summary>
    public int SlotIndex { get; set; } = -1;

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private TerminalStatus _status = TerminalStatus.Idle;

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

    public SolidColorBrush StatusBrush => Status switch
    {
        TerminalStatus.Idle => new SolidColorBrush(Colors.Gray),
        TerminalStatus.Running => new SolidColorBrush(Colors.DodgerBlue),
        TerminalStatus.Completed => new SolidColorBrush(Colors.LimeGreen),
        TerminalStatus.Failed => new SolidColorBrush(Colors.Tomato),
        _ => new SolidColorBrush(Colors.Gray)
    };

    /// <summary>
    /// Appends a line to the terminal output (thread-safe)
    /// </summary>
    public void AppendLine(string line)
    {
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
        IsTaken = false;
        var newStatus = success ? TerminalStatus.Completed : TerminalStatus.Failed;
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.TerminalCompleted,
            new { TerminalId = Id, Title = Title, Success = success, Status = newStatus.ToString() });

        Dispatcher.UIThread.Post(() =>
        {
            Status = newStatus;
            // StatusBrush notification is handled automatically by OnStatusChanged
        });
    }

    /// <summary>
    /// Clears the terminal output
    /// </summary>
    public void Clear()
    {
        Dispatcher.UIThread.Post(() =>
        {
            _outputBuilder.Clear();
            Output = string.Empty;
        });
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
