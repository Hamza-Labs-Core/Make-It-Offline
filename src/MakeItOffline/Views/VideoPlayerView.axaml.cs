using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using LibVLCSharp.Avalonia;
using LibVLCSharp.Shared;
using MakeItOffline.Avalonia.ViewModels;
using Microsoft.Extensions.Logging;

namespace MakeItOffline.Avalonia.Views;

/// <summary>
/// Video player view with keyboard shortcuts
/// </summary>
public partial class VideoPlayerView : UserControl
{
    private bool _isDraggingSlider;

    public VideoPlayerView()
    {
        InitializeComponent();

        AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);

        this.AttachedToLogicalTree += OnLoaded;
    }

    private void OnLoaded(object? sender, LogicalTreeAttachmentEventArgs e)
    {
        if (DataContext is VideoPlayerViewModel viewModel)
        {
            var videoView = this.FindControl<VideoView>("VideoView");
            if (videoView != null && viewModel.PlayerService != null)
            {
                var mediaPlayer = viewModel.PlayerService.GetNativePlayer() as MediaPlayer;
                if (mediaPlayer != null)
                {
                    videoView.MediaPlayer = mediaPlayer;
                }
            }
        }
    }

    public void DetachPlayer()
    {
        // NativeControlHost can destroy its handle after the window has closed.
        VideoView.MediaPlayer = null;
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not VideoPlayerViewModel viewModel)
            return;

        var handled = true;

        switch (e.Key)
        {
            case Key.Space:
                viewModel.TogglePlayPauseCommand.Execute(null);
                break;

            case Key.Left:
                viewModel.SeekBackward10Command.Execute(null);
                break;

            case Key.Right:
                viewModel.SeekForward10Command.Execute(null);
                break;

            case Key.Up:
                viewModel.Volume = Math.Clamp(viewModel.Volume + 0.05, 0, 1);
                break;

            case Key.Down:
                viewModel.Volume = Math.Clamp(viewModel.Volume - 0.05, 0, 1);
                break;

            case Key.M:
                viewModel.ToggleMuteCommand.Execute(null);
                break;

            case Key.F:
                viewModel.ToggleFullscreenCommand.Execute(null);
                break;

            case Key.Escape:
                if (viewModel.IsFullscreen)
                {
                    viewModel.ToggleFullscreenCommand.Execute(null);
                }
                else
                {
                    handled = false;
                }
                break;

            case Key.D0:
            case Key.NumPad0:
                SeekToPercent(viewModel, 0);
                break;

            case Key.D1:
            case Key.NumPad1:
                SeekToPercent(viewModel, 10);
                break;

            case Key.D2:
            case Key.NumPad2:
                SeekToPercent(viewModel, 20);
                break;

            case Key.D3:
            case Key.NumPad3:
                SeekToPercent(viewModel, 30);
                break;

            case Key.D4:
            case Key.NumPad4:
                SeekToPercent(viewModel, 40);
                break;

            case Key.D5:
            case Key.NumPad5:
                SeekToPercent(viewModel, 50);
                break;

            case Key.D6:
            case Key.NumPad6:
                SeekToPercent(viewModel, 60);
                break;

            case Key.D7:
            case Key.NumPad7:
                SeekToPercent(viewModel, 70);
                break;

            case Key.D8:
            case Key.NumPad8:
                SeekToPercent(viewModel, 80);
                break;

            case Key.D9:
            case Key.NumPad9:
                SeekToPercent(viewModel, 90);
                break;

            default:
                handled = false;
                break;
        }

        if (handled)
        {
            e.Handled = true;
        }
    }

    private void SeekToPercent(VideoPlayerViewModel viewModel, double percent)
    {
        var position = (percent / 100.0) * viewModel.Duration;
        viewModel.SeekToPositionCommand.Execute(position);
    }

    private void OnProgressSliderPressed(object? sender, PointerPressedEventArgs e)
    {
        _isDraggingSlider = true;
    }

    private void OnProgressSliderReleased(object? sender, PointerReleasedEventArgs e)
    {
        _isDraggingSlider = false;

        if (DataContext is VideoPlayerViewModel viewModel && sender is Slider slider)
        {
            viewModel.SeekToPositionCommand.Execute(slider.Value);
        }
    }
}
