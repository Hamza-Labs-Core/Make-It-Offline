using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.ViewModels;
using MakeItOffline.Avalonia.ViewModels.Settings;
using MakeItOffline.Avalonia.Views;
using MakeItOffline.Avalonia.Views.Controls;
using MakeItOffline.Avalonia.Views.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace MakeItOffline.Avalonia.Automation;

/// <summary>
/// A screen that can be opened by name.
/// </summary>
public sealed record Screen(string Name, string Description, bool InApp, Func<Task> Open);

/// <summary>
/// Every screen of the application, including finished screens that no button leads to yet.
/// </summary>
public sealed class ScreenCatalog
{
    private readonly IServiceProvider _services;
    private readonly Func<Window?> _getMainWindow;

    public ScreenCatalog(IServiceProvider services, Func<Window?> getMainWindow)
    {
        _services = services;
        _getMainWindow = getMainWindow;

        Screens =
        [
            new("library", "Video library", true, () => Navigate(m => m.NavigateToLibraryCommand)),
            new("queue", "Download queue, operations and terminals", true, () => Navigate(m => m.NavigateToQueueCommand)),
            new("subscriptions", "Channels and playlists", true, () => Navigate(m => m.NavigateToSubscriptionsCommand)),
            new("settings", "Settings panel, with the name of a page to show it (General, Downloads, Quality, Subtitles, Subscriptions, Network, Library, Tools, Advanced)", true, OpenSettingsAsync),
            new("add-download", "Add Download form", true, () => Run(m => m.ShowAddDownloadDialogCommand)),
            new("add-url", "Add URL form of the queue", true, () => OpenIn(m => m.NavigateToQueueCommand, "#AddUrlButton")),
            new("add-urls", "Add Multiple URLs form of the queue", true, () => OpenIn(m => m.NavigateToQueueCommand, "Add multiple URLs")),
            new("add-subscription", "Add Subscription form", true, () => OpenIn(m => m.NavigateToSubscriptionsCommand, "+ Add")),
            new("import", "Import from Tartube wizard", true, () => Press("Import from Tartube")),
            new("scanner", "File scanner", true, () => Run(m => m.ShowFileScannerCommand)),
            new("repair-split", "Repair split video + audio downloads", true, async () =>
            {
                await Navigate(m => m.NavigateToLibraryCommand);
                var library = Main.CurrentContentViewModel as LibraryViewModel
                    ?? throw new AutomationException("Library view is not active");
                await library.RepairSplitDownloadsCommand.ExecuteAsync(null);
            }),
            new("about", "About window", true, () => PressMenu("More options", "About")),
            new("welcome", "Welcome window of the first start", true, () =>
                Show(new WelcomeWindow(new WelcomeViewModel(Get<SettingsService>())))),
            new("error", "Error window, with an example error", true, () =>
                Show(new ErrorDialog(new ErrorDialogViewModel("Example", "This is an example error.", "Nothing to do.", "No details")))),

            new("notification", "Notification, with an example", true, () =>
            {
                // Two actions, like a livestream that went live: "Record" beside "Open in browser"
                Get<INotificationService>().Show(new AppNotification
                {
                    Type = NotificationType.Update,
                    Title = "Example",
                    Message = "This is an example notification.",
                    ActionText = "Do it",
                    OnAction = () => { },
                    SecondaryActionText = "Later",
                    OnSecondaryAction = () => { }
                });
                return Task.CompletedTask;
            }),
            new("job", "Background job in the status bar, with an example", true, () =>
            {
                Get<BackgroundJobService>().CreateAutoDownloadJob("Example job");
                return Task.CompletedTask;
            }),

            new("player", "Video player, with the title of a video to play it", false, OpenPlayerAsync),
            new("translation-settings", "Subtitle translation account", false, () =>
                Host("Translation", new TranslationSettingsPanel
                {
                    DataContext = new TranslationSettingsViewModel(Get<ISettingsService>())
                }))
        ];
    }

    public IReadOnlyList<Screen> Screens { get; }

    public async Task OpenAsync(string name, string? argument = null)
    {
        _argument = argument;
        var screen = Screens.FirstOrDefault(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase))
            ?? throw new AutomationException($"There is no screen '{name}'. Screens: {string.Join(", ", Screens.Select(s => s.Name))}");

        // The settings panel covers everything else
        if (_getMainWindow()?.DataContext is MainWindowViewModel { IsSettingsOverlayVisible: true } main)
        {
            main.CloseSettingsOverlayCommand.Execute(null);
        }

        await screen.Open();
    }

    /// <summary>
    /// Close every form and question inside the main window.
    /// </summary>
    public void CloseForms()
    {
        var main = Main;
        main.CloseSettingsOverlayCommand.Execute(null);
        main.CloseAddDownloadDialogCommand.Execute(null);

        var viewModels = _viewModels ??= new ViewModelAccess(_services, () => _getMainWindow() is { } window ? [window] : []);
        if (viewModels.Resolve("Queue") is QueueViewModel queue)
        {
            queue.CloseAddUrlDialogCommand.Execute(null);
            queue.CloseAddMultipleDialogCommand.Execute(null);
            queue.CloseClearAllConfirmDialogCommand.Execute(null);
        }

        if (viewModels.Resolve("Subscriptions") is SubscriptionsViewModel subscriptions)
        {
            subscriptions.CloseAddSubscriptionDialogCommand.Execute(null);
            subscriptions.CloseChannelDetailsCommand.Execute(null);
            subscriptions.Import.CloseCommand.Execute(null);
            subscriptions.LibraryFolders?.CancelCommand.Execute(null);
        }

        if (viewModels.Resolve("Library") is LibraryViewModel library)
        {
            library.CancelDeleteVideoCommand.Execute(null);
            library.CancelAddToLibraryFolderCommand.Execute(null);
            library.CloseTagEditorCommand.Execute(null);
            library.CloseTagManagerCommand.Execute(null);
            library.CancelCollectionEditorCommand.Execute(null);
            library.CancelAddToCollectionCommand.Execute(null);
            library.CancelDeleteCollectionCommand.Execute(null);
            library.DismissActionResultCommand.Execute(null);
            library.IsRepairSplitTabOpen = false;
            library.IsOrganizerOpen = false;
            library.IsSelectionMode = false;
            if (library.FolderTreeViewModel is { } folders)
            {
                folders.CancelFolderEditorCommand.Execute(null);
                folders.CancelDeleteFolderCommand.Execute(null);
            }
        }
    }

    private ViewModelAccess? _viewModels;

    private string? _argument;

    private async Task OpenPlayerAsync()
    {
        var player = Create<VideoPlayerViewModel>();
        await Host("Video Player", new VideoPlayerView { DataContext = player }, 1000, 700);

        if (_argument == null)
        {
            return;
        }

        var video = (await Get<IVideoRepository>().SearchPagedAsync(_argument, 0, 1)).FirstOrDefault()
            ?? throw new AutomationException($"There is no video called '{_argument}'");
        await player.LoadVideoAsync(video);
    }

    private MainWindowViewModel Main => _getMainWindow()?.DataContext as MainWindowViewModel
        ?? throw new AutomationException("The main window is not ready yet");

    private T Get<T>()
        where T : notnull => _services.GetRequiredService<T>();

    private T Create<T>() => ActivatorUtilities.CreateInstance<T>(_services);

    /// <summary>Open Settings, on the page the argument names.</summary>
    private Task OpenSettingsAsync()
    {
        var main = Main;
        main.NavigateToSettingsCommand.Execute(null);
        if (!string.IsNullOrWhiteSpace(_argument))
        {
            var section = Enum.TryParse<SettingsSection>(_argument.Trim(), ignoreCase: true, out var parsed)
                ? parsed
                : main.SettingsScreen.Categories.FirstOrDefault(c => string.Equals(c.Title, _argument.Trim(), StringComparison.OrdinalIgnoreCase))?.Section
                  ?? throw new AutomationException(
                      $"There is no Settings page '{_argument}'. Pages: {string.Join(", ", Enum.GetNames<SettingsSection>())}");
            main.SettingsScreen.ShowSection(section);
        }

        return Task.CompletedTask;
    }

    private Task Run(Func<MainWindowViewModel, IRelayCommand> getCommand)
    {
        getCommand(Main).Execute(null);
        return Task.CompletedTask;
    }

    private async Task Navigate(Func<MainWindowViewModel, IRelayCommand> getCommand)
    {
        await Run(getCommand);
        _getMainWindow()?.Activate();
    }

    private async Task OpenIn(Func<MainWindowViewModel, IRelayCommand> getPage, string button)
    {
        await Run(getPage);
        await Press(button);
    }

    private async Task Press(string button)
    {
        var window = _getMainWindow() ?? throw new AutomationException("The main window is not ready yet");
        window.UpdateLayout();
        var control = await new ElementFinder(() => [window]).FindAsync(button);
        await ElementActions.EnsureUsableAsync(control);
        ElementActions.Click(control);
    }

    private async Task PressMenu(string button, string entry)
    {
        var window = _getMainWindow() ?? throw new AutomationException("The main window is not ready yet");
        window.UpdateLayout();
        var control = await new ElementFinder(() => [window]).FindAsync(button);
        await ElementActions.EnsureUsableAsync(control);
        var close = ElementActions.OpenMenu(control);
        try
        {
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.ContextIdle);
            ElementActions.ClickMenuItem(ElementActions.FindMenuItem(control, [entry]));
        }
        finally
        {
            close();
        }
    }

    private static Task Show(Window window)
    {
        window.Show();
        return Task.CompletedTask;
    }

    private static Task Host(string title, Control content, double width = 760, double height = 640)
    {
        return Show(new Window { Title = title, Content = content, Width = width, Height = height });
    }
}
