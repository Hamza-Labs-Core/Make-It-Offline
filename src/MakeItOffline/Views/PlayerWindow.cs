using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace MakeItOffline.Avalonia.Views;

/// <summary>
/// Opens a video in the app's player window, from the Library or the download queue.
/// </summary>
public static class PlayerWindow
{
    private static bool _isOpen;

    /// <summary>Shows the player for <paramref name="video"/> and waits until it is closed. Ignored while one is open.</summary>
    public static async Task ShowAsync(Window owner, Video video)
    {
        if (_isOpen || App.ServiceProvider is not { } services)
            return;

        _isOpen = true;
        try
        {
            // LibVLC's first load is slow; load it off the UI thread so the window stays responsive
            await VideoPlayerService.WarmUpAsync(services.GetService<ILoggerService>());
            using var scope = services.CreateScope();
            using var player = ActivatorUtilities.CreateInstance<VideoPlayerViewModel>(scope.ServiceProvider);
            var view = new VideoPlayerView { DataContext = player };
            var window = new Window
            {
                Title = video.Title,
                Width = 1000,
                Height = 700,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Content = view
            };

            var startup = Task.CompletedTask;
            var stop = Task.CompletedTask;
            window.Loaded += (_, _) => startup = player.LoadVideoAsync(video, autoplay: true);
            window.Closing += (_, _) =>
            {
                stop = player.StopAndSaveAsync();
                view.DetachPlayer();
            };

            await window.ShowDialog(owner);
            await startup;
            await stop;
        }
        finally
        {
            _isOpen = false;
        }
    }
}
