namespace MakeItOffline.Avalonia.Models;

/// <summary>
/// Types of notifications that can be displayed to the user
/// </summary>
public enum NotificationType
{
    /// <summary>Informational message</summary>
    Info,

    /// <summary>Success message indicating a completed operation</summary>
    Success,

    /// <summary>Warning message for non-critical issues</summary>
    Warning,

    /// <summary>Error message for failures or critical issues</summary>
    Error,

    /// <summary>Update notification with an action button</summary>
    Update
}
