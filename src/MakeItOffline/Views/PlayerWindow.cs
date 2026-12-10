using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using Avalonia.Controls;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace MakeItOffline.Avalonia.Views;

/// <summary>
/// Opens a video or playback queue in the app's player window, from the Library or the download queue.
/// </summary>
public static class PlayerWindow
{
    private static bool _isOpen;

    /// <summary>Shows the player for <paramref name="video"/> and waits until it is closed. Ignored while one is open.</summary>
    public static Task ShowAsync(Window owner, Video video) =>
        ShowQueueAsync(owner, [video], startIndex: 0, shuffle: false);

    /// <summary>Shows the player for a continuous/shuffled playback queue and waits until closed.</summary>
    public static async Task ShowQueueAsync(Window owner, IReadOnlyList<Video> videos, int startIndex = 0, bool shuffle = false)
    {
        if (_isOpen || videos.Count == 0 || App.ServiceProvider is not { } services)
            return;

        var clampedStart = Math.Clamp(startIndex, 0, videos.Count - 1);
        _isOpen = true;
        try
        {
            // Open the window at once; the player engine's first load can take a minute (no plugin cache yet,
            // or Rosetta on Intel Macs), and the window should not wait for it
            var window = new Window
            {
                Title = videos[clampedStart].Title,
                Width = 1000,
                Height = 700,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Content = new TextBlock
                {
                    Text = "Loading video player…",
                    HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Center,
                    VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Center
                }
            };
            var closed = false;
            var startup = Task.CompletedTask;
            var stop = Task.CompletedTask;
            VideoPlayerViewModel? player = null;
            VideoPlayerView? view = null;
            PropertyChangedEventHandler? titleSync = null;
            window.Closing += (_, _) =>
            {
                closed = true;
                if (player != null)
                {
                    if (titleSync != null)
                        player.PropertyChanged -= titleSync;
                    stop = player.StopAndSaveAsync();
                }
                view?.DetachPlayer();
            };

            var shown = window.ShowDialog(owner);
            await VideoPlayerService.WarmUpAsync(services.GetService<ILoggerService>());

            using var scope = services.CreateScope();
            if (!closed)
            {
                player = ActivatorUtilities.CreateInstance<VideoPlayerViewModel>(scope.ServiceProvider);
                titleSync = (_, args) =>
                {
                    if (args.PropertyName == nameof(VideoPlayerViewModel.VideoTitle) && !string.IsNullOrEmpty(player.VideoTitle))
                        window.Title = player.VideoTitle;
                };
                player.PropertyChanged += titleSync;
                view = new VideoPlayerView { DataContext = player };
                var loading = player;
                // Play only once the video surface is in the window; otherwise LibVLC opens its own window
                view.Loaded += (_, _) => startup = videos.Count > 1 || shuffle
                    ? loading.LoadQueueAsync(videos, clampedStart, shuffle, autoplay: true)
                    : loading.LoadVideoAsync(videos[clampedStart], autoplay: true);
                window.Content = view;
            }

            await shown;
            await startup;
            await stop;
            player?.Dispose();
        }
        finally
        {
            _isOpen = false;
        }
    }
}
