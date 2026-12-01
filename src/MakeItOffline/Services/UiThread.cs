using System;
using System.Threading.Tasks;
using Avalonia.Threading;

namespace MakeItOffline.Avalonia.Services;

/// <summary>Runs a change to what the screen shows on the UI thread, from any thread.</summary>
internal static class UiThread
{
    public static Task RunAsync(Action action)
    {
        // Without a running app (tests, the command line before start) there is no UI thread to wait for
        if (global::Avalonia.Application.Current == null || Dispatcher.UIThread.CheckAccess())
        {
            action();
            return Task.CompletedTask;
        }

        return Dispatcher.UIThread.InvokeAsync(action).GetTask();
    }
}
