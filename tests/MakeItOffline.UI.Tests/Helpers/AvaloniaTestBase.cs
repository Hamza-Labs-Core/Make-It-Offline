using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;

namespace MakeItOffline.UI.Tests.Helpers;

/// <summary>
/// Base class for Avalonia headless UI tests.
/// Provides helper methods for common testing scenarios.
/// </summary>
public abstract class AvaloniaTestBase
{
    /// <summary>
    /// Runs an action on the UI thread and waits for it to complete.
    /// </summary>
    protected static void RunOnUIThread(Action action)
    {
        Dispatcher.UIThread.Invoke(action);
    }

    /// <summary>
    /// Runs an async action on the UI thread and waits for it to complete.
    /// </summary>
    protected static T RunOnUIThread<T>(Func<T> func)
    {
        return Dispatcher.UIThread.Invoke(func);
    }

    /// <summary>
    /// Runs an async task on the UI thread and waits for it to complete.
    /// </summary>
    protected static async Task<T> RunOnUIThreadAsync<T>(Func<Task<T>> func)
    {
        return await Dispatcher.UIThread.InvokeAsync(func);
    }

    /// <summary>
    /// Creates and shows a window for testing, returning it for assertions.
    /// </summary>
    protected static async Task<T> ShowWindowAsync<T>() where T : Window, new()
    {
        return await Dispatcher.UIThread.InvokeAsync(() =>
        {
            var window = new T();
            window.Show();
            return window;
        });
    }

    /// <summary>
    /// Waits for the UI thread to become idle.
    /// </summary>
    protected static void WaitForIdle()
    {
        Dispatcher.UIThread.RunJobs();
    }
}
