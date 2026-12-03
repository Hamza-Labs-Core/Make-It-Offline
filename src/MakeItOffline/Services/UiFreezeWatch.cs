using System;
using System.Diagnostics;
using System.Threading;
using Avalonia.Threading;
using Serilog;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Logs when the window stops responding, and what the app was doing then: the window's thread is asked to answer
/// every second, and a late answer is logged as a freeze with its length. Windows only says the app "stopped
/// interacting"; this tells which step it was in.
/// </summary>
public static class UiFreezeWatch
{
    /// <summary>A freeze shorter than this is not logged.</summary>
    public static readonly TimeSpan Threshold = TimeSpan.FromSeconds(3);

    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);
    private static int _started;

    /// <summary>What the app is doing, as logged with a freeze (a startup step, or "Running").</summary>
    public static string Activity { get; set; } = "Starting";

    /// <summary>Starts watching the window's thread, once; it runs until the app ends.</summary>
    public static void Start()
    {
        if (Interlocked.Exchange(ref _started, 1) == 1)
            return;

        var thread = new Thread(Watch) { IsBackground = true, Name = "UI freeze watch" };
        thread.Start();
    }

    private static void Watch()
    {
        while (true)
        {
            var answered = new ManualResetEventSlim();
            var asked = Stopwatch.StartNew();
            Dispatcher.UIThread.Post(answered.Set, DispatcherPriority.Send);
            if (!answered.Wait(Threshold))
            {
                var activity = Activity;
                Log.Warning("The window is not responding (for {Seconds} s so far) while: {Activity}", (int)Threshold.TotalSeconds, activity);
                while (!answered.Wait(TimeSpan.FromSeconds(10)))
                {
                    Log.Warning("The window is still not responding after {Seconds} s while: {Activity}", (int)asked.Elapsed.TotalSeconds, Activity);
                }

                Log.Warning("The window responds again after {Seconds:0.0} s frozen while: {Activity}", asked.Elapsed.TotalSeconds, activity);
            }

            answered.Dispose();
            Thread.Sleep(Interval);
        }
    }
}
