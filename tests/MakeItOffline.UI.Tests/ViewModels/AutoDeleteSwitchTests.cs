using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using FluentAssertions;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.ViewModels.Settings;
using Microsoft.EntityFrameworkCore;
using NSubstitute;

namespace MakeItOffline.UI.Tests.ViewModels;

/// <summary>
/// The auto-delete switch in Settings shows off again while the question is open and after Cancel, and can be clicked
/// again; it shows on only after "Turn on auto-delete".
/// </summary>
public class AutoDeleteSwitchTests
{
    [AvaloniaFact]
    public async Task Switch_ShouldShowOffAfterCancel_AndAskAgainOnTheNextClick()
    {
        var settings = new AppSettings();
        var autoDelete = Substitute.For<IAutoDeleteService>();
        autoDelete.GetItemsAsync(default).ReturnsForAnyArgs(Task.FromResult<IReadOnlyList<AutoDeleteItem>>([]));
        autoDelete.PreviewAsync(default, default).ReturnsForAnyArgs(Task.FromResult<IReadOnlyList<AutoDeleteCandidate>>([]));
        var storage = new StorageSettingsViewModel(() => settings, new StorageOverview(Substitute.For<IDbContextFactory<MakeItOfflineDbContext>>()), autoDelete);
        var asked = 0;
        var answer = false;
        var original = AutoDeleteConfirmViewModel.Ask;
        AutoDeleteConfirmViewModel.Ask = _ =>
        {
            asked++;
            return Task.FromResult(answer);
        };
        var toggle = new ToggleSwitch();
        toggle.Bind(ToggleSwitch.IsCheckedProperty, new Binding(nameof(StorageSettingsViewModel.AutoDeleteSwitch)) { Mode = BindingMode.TwoWay });
        var window = new Window { Content = toggle, DataContext = storage };
        window.Show();
        try
        {
            await ClickAsync();
            asked.Should().Be(1);
            toggle.IsChecked.Should().BeFalse("Cancel leaves it off");
            settings.AutoDeleteEnabled.Should().BeFalse();

            await ClickAsync();
            asked.Should().Be(2, "the next click asks again");
            toggle.IsChecked.Should().BeFalse();

            answer = true;
            await ClickAsync();
            asked.Should().Be(3);
            toggle.IsChecked.Should().BeTrue();
            settings.AutoDeleteEnabled.Should().BeTrue();

            await ClickAsync();
            asked.Should().Be(3, "turning it off does not ask");
            toggle.IsChecked.Should().BeFalse();
            settings.AutoDeleteEnabled.Should().BeFalse();
        }
        finally
        {
            AutoDeleteConfirmViewModel.Ask = original;
            window.Close();
        }

        async Task ClickAsync()
        {
            toggle.IsChecked = !toggle.IsChecked;
            for (var i = 0; i < 5; i++)
            {
                Dispatcher.UIThread.RunJobs();
                await Task.Delay(10);
            }
        }
    }
}
