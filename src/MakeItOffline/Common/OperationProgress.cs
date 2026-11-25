using System;

namespace MakeItOffline.Avalonia.Common;

/// <summary>
/// Progress of an operation that ends. Reports arrive later than they are sent, and after the end they are ignored, so that
/// they cannot overwrite the result.
/// </summary>
public sealed class OperationProgress<T> : IProgress<T>, IDisposable
{
    private readonly object _lock = new();
    private readonly Action<T> _handler;
    private readonly IProgress<T> _progress;
    private bool _isEnded;

    public OperationProgress(Action<T> handler)
    {
        _handler = handler;
        _progress = new Progress<T>(Handle);
    }

    public void Report(T value) => _progress.Report(value);

    public void Dispose()
    {
        lock (_lock)
        {
            _isEnded = true;
        }
    }

    private void Handle(T value)
    {
        lock (_lock)
        {
            if (!_isEnded)
            {
                _handler(value);
            }
        }
    }
}
