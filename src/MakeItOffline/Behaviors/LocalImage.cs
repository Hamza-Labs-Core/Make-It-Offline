using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Serilog;

namespace MakeItOffline.Avalonia.Behaviors;

/// <summary>
/// Shows an image file without making the window wait for it. Files can be on a network drive that is slow or asleep.
/// </summary>
public static class LocalImage
{
    /// <summary>
    /// The largest size at which thumbnails are shown, so that memory is not filled with pixels nobody sees.
    /// </summary>
    private const int DecodeWidth = 320;

    private const int MaxConcurrentLoads = 4;

    private static readonly SemaphoreSlim Loads = new(MaxConcurrentLoads);
    private static readonly ConcurrentDictionary<string, WeakReference<Bitmap>> Loaded = new();

    public static readonly AttachedProperty<string?> PathProperty =
        AvaloniaProperty.RegisterAttached<Image, string?>("Path", typeof(LocalImage));

    static LocalImage()
    {
        PathProperty.Changed.AddClassHandler<Image>((image, change) => OnPathChanged(image, change.NewValue as string));
    }

    public static string? GetPath(Image image) => image.GetValue(PathProperty);

    public static void SetPath(Image image, string? value) => image.SetValue(PathProperty, value);

    private static void OnPathChanged(Image image, string? path)
    {
        image.Source = null;

        if (string.IsNullOrWhiteSpace(path) || path.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (Loaded.TryGetValue(path, out var reference) && reference.TryGetTarget(out var bitmap))
        {
            image.Source = bitmap;
            return;
        }

        _ = ShowAsync(image, path);
    }

    private static async Task ShowAsync(Image image, string path)
    {
        var bitmap = await LoadAsync(image, path).ConfigureAwait(false);
        if (bitmap == null)
        {
            return;
        }

        Dispatcher.UIThread.Post(() =>
        {
            // The row may show another video by now
            if (GetPath(image) == path)
            {
                image.Source = bitmap;
            }
        });
    }

    private static async Task<Bitmap?> LoadAsync(Image image, string path)
    {
        await Loads.WaitAsync().ConfigureAwait(false);
        try
        {
            // Scrolled past while it was waiting
            if (await Dispatcher.UIThread.InvokeAsync(() => GetPath(image)) != path)
            {
                return null;
            }

            return await Task.Factory.StartNew(() => Read(path), TaskCreationOptions.LongRunning).ConfigureAwait(false);
        }
        finally
        {
            Loads.Release();
        }
    }

    private static Bitmap? Read(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            var bitmap = Bitmap.DecodeToWidth(stream, DecodeWidth);
            Loaded[path] = new WeakReference<Bitmap>(bitmap);
            return bitmap;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            // Missing or unreadable: the placeholder stays
            Log.Debug("Cannot show image {Path}: {Message}", path, ex.Message);
            return null;
        }
    }
}
