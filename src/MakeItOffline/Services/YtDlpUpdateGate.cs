using System;
using System.Threading;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Says whether yt-dlp is being replaced by an update right now, so that work that runs it on its own, such as
/// schedules, waits instead of failing halfway.
/// </summary>
public static class YtDlpUpdateGate
{
    private static int _updates;

    public static bool IsUpdating => Volatile.Read(ref _updates) > 0;

    /// <summary>Marks an update as running until the result is disposed.</summary>
    public static IDisposable Begin()
    {
        Interlocked.Increment(ref _updates);
        return new End();
    }

    private sealed class End : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
                Interlocked.Decrement(ref _updates);
        }
    }
}
