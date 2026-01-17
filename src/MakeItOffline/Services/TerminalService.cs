using System;
using System.Collections.ObjectModel;
using System.Text;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Singleton service for managing multiple terminal instances for parallel operations
/// </summary>
public partial class TerminalService : ObservableObject
{
    private static TerminalService? _instance;
    public static TerminalService Instance => _instance ??= new TerminalService();

    [ObservableProperty]
    private ObservableCollection<TerminalInstance> _terminals = new();

    [ObservableProperty]
    private TerminalInstance? _selectedTerminal;

    private TerminalService() { }

    /// <summary>
    /// Creates a new terminal for an operation
    /// </summary>
    public TerminalInstance CreateTerminal(string title)
    {
        var terminal = new TerminalInstance
        {
            Id = Guid.NewGuid().ToString(),
            Title = title,
            Status = TerminalStatus.Running
        };

        Dispatcher.UIThread.Post(() =>
        {
            Terminals.Add(terminal);
            SelectedTerminal = terminal;
        });

        return terminal;
    }

    /// <summary>
    /// Closes a terminal
    /// </summary>
    public void CloseTerminal(TerminalInstance terminal)
    {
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
    /// Clears all completed terminals
    /// </summary>
    public void ClearCompleted()
    {
        Dispatcher.UIThread.Post(() =>
        {
            for (int i = Terminals.Count - 1; i >= 0; i--)
            {
                if (Terminals[i].Status != TerminalStatus.Running)
                {
                    Terminals.RemoveAt(i);
                }
            }
            if (SelectedTerminal != null && !Terminals.Contains(SelectedTerminal))
            {
                SelectedTerminal = Terminals.Count > 0 ? Terminals[^1] : null;
            }
        });
    }

    /// <summary>
    /// Clears all terminals
    /// </summary>
    public void ClearAll()
    {
        Dispatcher.UIThread.Post(() =>
        {
            Terminals.Clear();
            SelectedTerminal = null;
        });
    }
}

/// <summary>
/// Represents a single terminal instance
/// </summary>
public partial class TerminalInstance : ObservableObject
{
    public string Id { get; set; } = string.Empty;

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private TerminalStatus _status = TerminalStatus.Running;

    [ObservableProperty]
    private string _output = string.Empty;

    private readonly StringBuilder _outputBuilder = new();

    public SolidColorBrush StatusBrush => Status switch
    {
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
    /// Marks the terminal as completed
    /// </summary>
    public void Complete(bool success)
    {
        Dispatcher.UIThread.Post(() =>
        {
            Status = success ? TerminalStatus.Completed : TerminalStatus.Failed;
            OnPropertyChanged(nameof(StatusBrush));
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

public enum TerminalStatus
{
    Running,
    Completed,
    Failed
}
