using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using FluentAssertions;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.ViewModels;
using MakeItOffline.Avalonia.Views;
using MakeItOffline.UI.Tests.Helpers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MakeItOffline.UI.Tests.Views;

/// <summary>
/// Headless Avalonia render tests for the redesigned MainWindow chrome and multi-layout LibraryView
/// (Cinema Vault A, Archival Deck B, Three-Pane Studio C).
/// </summary>
public class UiRedesignRenderTests : AvaloniaTestBase, IDisposable
{
    private readonly string _tempDir;
    private readonly IsolatedDbFactory _contextFactory;

    public UiRedesignRenderTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "MakeItOfflineUITests", "Redesign", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _contextFactory = new IsolatedDbFactory(Path.Combine(_tempDir, "ui.db"));
        using var db = _contextFactory.CreateDbContext();
        db.Database.EnsureCreated();
    }

    [AvaloniaFact]
    public void MainWindow_ShouldExposeThemeAndLayoutSwitchersAndGlobalSearch()
    {
        var window = RunOnUIThread(() => new MainWindow());

        RunOnUIThread(() => window.FindControl<Button>("ThemeSwitcherButton")).Should().NotBeNull();
        RunOnUIThread(() => window.FindControl<Button>("LayoutSwitcherButton")).Should().NotBeNull();
        RunOnUIThread(() => window.FindControl<TextBox>("GlobalSearchBox")).Should().NotBeNull();
        RunOnUIThread(() => window.FindControl<Border>("MainLeftNavRail")).Should().NotBeNull();
    }

    [AvaloniaFact]
    public void LibraryView_ShouldRenderAllThreeLayoutsAndInspectorCleanly()
    {
        var vm = new LibraryViewModel(new VideoRepository(_contextFactory), _contextFactory);
        vm.Videos.Add(new Video
        {
            Id = 1,
            Title = "Building Local-First Desktop Apps with Avalonia",
            Url = "https://example.com/v1",
            Uploader = "Kernel Atelier",
            Duration = TimeSpan.FromMinutes(24),
            FileSizeBytes = 640_000_000,
            Quality = "4K",
            Format = "MKV",
            IsNew = true,
            WatchPercent = 40
        });

        var view = RunOnUIThread(() => new LibraryView { DataContext = vm });
        var window = RunOnUIThread(() =>
        {
            var w = new Window { Width = 1360, Height = 820, Content = view };
            w.Show();
            return w;
        });
        WaitForIdle();

        RunOnUIThread(() => view.FindControl<Border>("FeaturedCinemaBanner")).Should().NotBeNull();
        RunOnUIThread(() => view.FindControl<Border>("VideoInspectorPanel")).Should().NotBeNull();

        foreach (var layout in UiLayoutInfo.All)
        {
            RunOnUIThread(() => vm.SetUiLayout(layout.Mode));
            WaitForIdle();

            RunOnUIThread(() => vm.SetGridViewModeCommand.Execute(null));
            WaitForIdle();
            vm.IsGridViewMode.Should().BeTrue();

            RunOnUIThread(() => vm.SetListViewModeCommand.Execute(null));
            WaitForIdle();
            vm.IsListViewMode.Should().BeTrue();
        }

        RunOnUIThread(() => window.Close());
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_tempDir))
        {
            try { Directory.Delete(_tempDir, true); } catch { }
        }
    }

    private sealed class IsolatedDbFactory(string dbPath) : IDbContextFactory<MakeItOfflineDbContext>
    {
        public MakeItOfflineDbContext CreateDbContext()
        {
            var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>()
                .UseSqlite($"Data Source={dbPath}")
                .Options;
            return new MakeItOfflineDbContext(options);
        }
    }
}
