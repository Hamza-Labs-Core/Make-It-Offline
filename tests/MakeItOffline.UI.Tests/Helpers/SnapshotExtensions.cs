using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace MakeItOffline.UI.Tests.Helpers;

public static class SnapshotExtensions
{
    public static async Task<Bitmap?> CaptureSnapshotAsync(this Window window)
    {
        await Task.Delay(100); // Allow rendering
        
        return window.CaptureRenderedFrame();
    }
}
