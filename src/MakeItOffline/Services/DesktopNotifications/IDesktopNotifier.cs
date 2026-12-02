using System;

namespace MakeItOffline.Avalonia.Services.DesktopNotifications;

/// <summary>Shows a notification outside the app's window, through the operating system.</summary>
public interface IDesktopNotifier
{
    /// <summary>A short name for the log ("windows-toast", "notify-send", ...).</summary>
    string Name { get; }

    /// <summary>Shows it; <paramref name="onClick"/> runs when the user clicks it, where the system tells the app.</summary>
    void Show(DesktopNotification notification, Action onClick);
}
