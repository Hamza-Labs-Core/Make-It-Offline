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
    private const int DefaultDecodeWidth = 320;

    private const int MaxConcurrentLoads = 4;

    private static readonly SemaphoreSlim Loads = new(MaxConcurrentLoads);
    private static readonly ConcurrentDictionary<string, WeakReference<Bitmap>> Loaded = new();

    public static readonly AttachedProperty<string?> PathProperty =
        AvaloniaProperty.RegisterAttached<Image, string?>("Path", typeof(LocalImage));

    public static readonly AttachedProperty<int> DecodeWidthProperty =
        AvaloniaProperty.RegisterAttached<Image, int>("DecodeWidth", typeof(LocalImage), DefaultDecodeWidth);

    static LocalImage()
    {
        PathProperty.Changed.AddClassHandler<Image>((image, change) => OnPathChanged(image, change.NewValue as string));
        DecodeWidthProperty.Changed.AddClassHandler<Image>((image, _) =>
        {
            var currentPath = GetPath(image);
            if (!string.IsNullOrWhiteSpace(currentPath))
                OnPathChanged(image, currentPath);
        });
    }

    public static string? GetPath(Image image) => image.GetValue(PathProperty);

    public static void SetPath(Image image, string? value) => image.SetValue(PathProperty, value);

    public static int GetDecodeWidth(Image image) => image.GetValue(DecodeWidthProperty);

    public static void SetDecodeWidth(Image image, int value) => image.SetValue(DecodeWidthProperty, value);

    /// <summary>Evicts a cached image path so updated files (e.g. refreshed channel avatars/banners) reload from disk.</summary>
    public static void Invalidate(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return;

        foreach (var key in Loaded.Keys)
        {
            if (key.StartsWith(path + "|", StringComparison.OrdinalIgnoreCase) || string.Equals(key, path, StringComparison.OrdinalIgnoreCase))
                Loaded.TryRemove(key, out _);
        }
    }

    private static void OnPathChanged(Image image, string? path)
    {
        image.Source = null;

        if (string.IsNullOrWhiteSpace(path) || path.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var decodeWidth = Math.Max(64, GetDecodeWidth(image));
        var cacheKey = $"{path}|{decodeWidth}";
        if (Loaded.TryGetValue(cacheKey, out var reference) && reference.TryGetTarget(out var bitmap))
        {
            image.Source = bitmap;
            return;
        }

        _ = ShowAsync(image, path, decodeWidth, cacheKey);
    }

    private static async Task ShowAsync(Image image, string path, int decodeWidth, string cacheKey)
    {
        var bitmap = await LoadAsync(image, path, decodeWidth, cacheKey).ConfigureAwait(false);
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

    private static async Task<Bitmap?> LoadAsync(Image image, string path, int decodeWidth, string cacheKey)
    {
        await Loads.WaitAsync().ConfigureAwait(false);
        try
        {
            // Scrolled past while it was waiting
            if (await Dispatcher.UIThread.InvokeAsync(() => GetPath(image)) != path)
            {
                return null;
            }

            return await Task.Factory.StartNew(() => Read(path, decodeWidth, cacheKey), TaskCreationOptions.LongRunning).ConfigureAwait(false);
        }
        finally
        {
            Loads.Release();
        }
    }

    private static Bitmap? Read(string path, int decodeWidth, string cacheKey)
    {
        try
        {
            using var stream = File.OpenRead(path);
            var bitmap = Bitmap.DecodeToWidth(stream, decodeWidth);
            Loaded[cacheKey] = new WeakReference<Bitmap>(bitmap);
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
