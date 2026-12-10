using System;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Services;
using Microsoft.EntityFrameworkCore;

namespace MakeItOffline.Avalonia.ViewModels.Settings;

/// <summary>
/// "Database maintenance" in Settings → Library &amp; storage: runs SQLite integrity/foreign-key checks
/// and tidies/compacts the database (orphan link cleanup + VACUUM + PRAGMA optimize).
/// </summary>
public partial class DatabaseMaintenanceViewModel : ViewModelBase
{
    private readonly Func<Task<DatabaseIntegrityReport>> _check;
    private readonly Func<Task<DatabaseTidyResult>> _tidy;
    private readonly ILoggerService _logger;

    public DatabaseMaintenanceViewModel(IDbContextFactory<MakeItOfflineDbContext> contextFactory)
        : this(
            () => new DatabaseMaintenanceService(contextFactory).CheckIntegrityAsync(),
            () => new DatabaseMaintenanceService(contextFactory).TidyAndVacuumAsync())
    {
    }

    internal DatabaseMaintenanceViewModel(
        Func<Task<DatabaseIntegrityReport>> check,
        Func<Task<DatabaseTidyResult>> tidy)
    {
        _check = check;
        _tidy = tidy;
        _logger = LoggerService.ForContext<DatabaseMaintenanceViewModel>();
    }

    [ObservableProperty]
    private string? _statusText;

    [ObservableProperty]
    private bool _isError;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CheckDatabaseCommand))]
    [NotifyCanExecuteChangedFor(nameof(TidyDatabaseCommand))]
    private bool _isBusy;

    [RelayCommand(CanExecute = nameof(CanRun))]
    private async Task CheckDatabaseAsync()
    {
        IsBusy = true;
        IsError = false;
        StatusText = "Checking database integrity…";
        _logger.LogInformation("Check database chosen in Settings");
        try
        {
            var report = await Task.Run(_check);
            if (report.IsHealthy)
            {
                var reclaimHint = report.ReclaimableBytes >= 1024 * 1024
                    ? $" ({FormatBytes(report.ReclaimableBytes)} reclaimable via Tidy & compact)"
                    : string.Empty;
                StatusText = $"Database is healthy ({FormatBytes(report.DatabaseBytes)}){reclaimHint} — checked in {report.ElapsedMilliseconds} ms.";
            }
            else
            {
                IsError = true;
                var integrityDetail = report.IntegrityMessages.Count == 1 &&
                                      string.Equals(report.IntegrityMessages[0], "ok", StringComparison.OrdinalIgnoreCase)
                    ? "SQLite pages OK"
                    : string.Join("; ", report.IntegrityMessages.Take(3));
                StatusText = $"Issues found: {integrityDetail}; {report.ForeignKeyIssues} foreign-key issue(s), {report.OrphanedLinks} orphaned link(s). Run Tidy & compact or restore a backup.";
            }

            _logger.LogInformation(
                "Database integrity check finished in Settings: IsHealthy={IsHealthy}, ElapsedMs={ElapsedMs}",
                report.IsHealthy, report.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            IsError = true;
            StatusText = $"Could not check the database: {ex.Message}";
            _logger.LogError(ex, "Could not check the database");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanRun))]
    private async Task TidyDatabaseAsync()
    {
        IsBusy = true;
        IsError = false;
        StatusText = "Tidying and compacting the database…";
        _logger.LogInformation("Tidy & compact database chosen in Settings");
        try
        {
            var result = await Task.Run(_tidy);
            var orphanText = result.OrphanedRowsRemoved == 0
                ? "no orphaned links"
                : $"{result.OrphanedRowsRemoved} orphaned {(result.OrphanedRowsRemoved == 1 ? "link" : "links")} cleaned";
            var spaceText = result.BytesReclaimed > 0
                ? $"{FormatBytes(result.BytesReclaimed)} reclaimed (now {FormatBytes(result.BytesAfter)})"
                : $"size {FormatBytes(result.BytesAfter)}";
            StatusText = $"Database tidied and compacted: {orphanText}, {spaceText} in {result.ElapsedMilliseconds} ms.";
            _logger.LogInformation(
                "Database tidy completed from Settings: OrphanedRowsRemoved={Removed}, BytesReclaimed={Reclaimed}, ElapsedMs={ElapsedMs}",
                result.OrphanedRowsRemoved, result.BytesReclaimed, result.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            IsError = true;
            StatusText = $"Could not tidy the database: {ex.Message}";
            _logger.LogError(ex, "Could not tidy the database");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanRun() => !IsBusy;

    private static string FormatBytes(long bytes)
    {
        if (bytes < 1024)
            return $"{bytes} B";
        if (bytes < 1024 * 1024)
            return $"{bytes / 1024.0:F1} KB";
        if (bytes < 1024L * 1024 * 1024)
            return $"{bytes / (1024.0 * 1024.0):F2} MB";
        return $"{bytes / (1024.0 * 1024.0 * 1024.0):F2} GB";
    }
}
