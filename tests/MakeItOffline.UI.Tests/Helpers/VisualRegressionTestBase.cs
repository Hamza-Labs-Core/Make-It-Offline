using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Layout;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using VerifyXunit;

namespace MakeItOffline.UI.Tests.Helpers;

/// <summary>
/// Base class for visual regression tests using Verify.Xunit snapshot testing.
/// Provides methods for capturing and verifying UI snapshots.
/// </summary>
public abstract class VisualRegressionTestBase : AvaloniaTestBase
{
    /// <summary>
    /// Captures a snapshot of the entire window and returns the bitmap.
    /// Ensures the window is rendered before capturing.
    /// </summary>
    /// <param name="window">The window to capture</param>
    /// <param name="width">Optional width to resize window to before capture</param>
    /// <param name="height">Optional height to resize window to before capture</param>
    /// <returns>Bitmap of the rendered window</returns>
    protected static async Task<Bitmap?> CaptureWindowSnapshotAsync(
        Window window,
        int? width = null,
        int? height = null)
    {
        return await Dispatcher.UIThread.InvokeAsync(async () =>
        {
            // Resize if dimensions specified
            if (width.HasValue && height.HasValue)
            {
                window.Width = width.Value;
                window.Height = height.Value;
            }

            // Ensure window is shown
            if (!window.IsVisible)
            {
                window.Show();
            }

            // Wait for layout to complete
            await Task.Delay(100);
            Dispatcher.UIThread.RunJobs();

            // Capture the rendered frame
            return window.CaptureRenderedFrame();
        });
    }

    /// <summary>
    /// Captures a snapshot of a specific control within a window.
    /// Useful for testing individual components without full window chrome.
    /// </summary>
    /// <param name="control">The control to capture</param>
    /// <param name="width">Optional width constraint</param>
    /// <param name="height">Optional height constraint</param>
    /// <returns>Bitmap of the rendered control</returns>
    protected static async Task<Bitmap?> CaptureControlSnapshotAsync(
        Control control,
        int? width = null,
        int? height = null)
    {
        return await Dispatcher.UIThread.InvokeAsync(async () =>
        {
            // Apply size constraints if specified
            if (width.HasValue)
            {
                control.Width = width.Value;
            }
            if (height.HasValue)
            {
                control.Height = height.Value;
            }

            // Force layout update
            control.Measure(new Size(
                width ?? double.PositiveInfinity,
                height ?? double.PositiveInfinity));
            control.Arrange(new Rect(control.DesiredSize));

            // Wait for rendering
            await Task.Delay(50);
            Dispatcher.UIThread.RunJobs();

            // Capture using RenderTargetBitmap
            var pixelSize = new PixelSize(
                (int)control.Bounds.Width,
                (int)control.Bounds.Height);

            var renderTarget = new RenderTargetBitmap(pixelSize);
            renderTarget.Render(control);

            return renderTarget;
        });
    }

    /// <summary>
    /// Creates a window with a view model and ensures it's ready for snapshot testing.
    /// </summary>
    /// <typeparam name="TWindow">Window type</typeparam>
    /// <typeparam name="TViewModel">ViewModel type</typeparam>
    /// <param name="viewModelFactory">Factory function to create view model</param>
    /// <returns>Configured window ready for testing</returns>
    protected static async Task<TWindow> CreateWindowWithViewModelAsync<TWindow, TViewModel>(
        Func<TViewModel> viewModelFactory)
        where TWindow : Window, new()
        where TViewModel : class
    {
        return await Dispatcher.UIThread.InvokeAsync(async () =>
        {
            var window = new TWindow
            {
                DataContext = viewModelFactory()
            };

            window.Show();

            // Wait for bindings and layout
            await Task.Delay(100);
            Dispatcher.UIThread.RunJobs();

            return window;
        });
    }

    /// <summary>
    /// Helper to set window size to common test dimensions.
    /// </summary>
    protected static readonly (int Width, int Height) StandardWindowSize = (1280, 720);
    protected static readonly (int Width, int Height) CompactWindowSize = (800, 600);
    protected static readonly (int Width, int Height) LargeWindowSize = (1920, 1080);
}
