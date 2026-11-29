using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Text.Json;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.Services.Proton;

public interface IProtonVpnExportService
{
    Task<VpnBulkImportResult> ExportAndImportAsync(
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default);
}

public sealed class ProtonVpnExportService : IProtonVpnExportService
{
    private readonly IVpnGatewayManager _gatewayManager;
    private readonly ILoggerService _logger;

    public ProtonVpnExportService(IVpnGatewayManager gatewayManager, ILoggerService logger)
    {
        _gatewayManager = gatewayManager;
        _logger = logger;
    }

    public async Task<VpnBulkImportResult> ExportAndImportAsync(
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var staging = Path.Combine(AppPaths.LocalRoot, "Make-It-Offline", "vpn", "exports", Guid.NewGuid().ToString("N"));
        try
        {
            progress?.Report("Opening Proton sign-in...");
            await using var session = await ProtonBrowserSession.LaunchAsync(cancellationToken);
            await session.WaitForAuthenticationAsync(progress, cancellationToken);
            progress?.Report("Reading your Proton plan and available servers...");
            var existing = _gatewayManager.GetRoutes().Select(route => route.Name).ToList();
            var configs = await ProtonWireGuardExporter.ExportAsync(session, existing, 3, progress, cancellationToken);
            if (configs.Count == 0)
                return new VpnBulkImportResult(0, 0, 0, []);

            Directory.CreateDirectory(staging);
            var paths = new System.Collections.Generic.List<string>();
            foreach (var config in configs)
            {
                var invalid = Path.GetInvalidFileNameChars().ToHashSet();
                var fileName = new string(config.ServerName.Select(c => invalid.Contains(c) ? '-' : c).ToArray()).Trim();
                if (fileName.Length == 0)
                    fileName = "Proton server";
                var path = Path.Combine(staging, fileName + ".conf");
                await File.WriteAllTextAsync(path, config.Content, new System.Text.UTF8Encoding(false), cancellationToken);
                paths.Add(path);
            }

            progress?.Report("Importing the generated configs...");
            var result = await _gatewayManager.ImportWireGuardConfigsAsync(paths, cancellationToken);
            _logger.LogInformation("Automatic Proton export completed: Imported={Imported}, Skipped={Skipped}, Failed={Failed}",
                result.Imported, result.Skipped, result.Failed);
            return result;
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException or OperationCanceledException or JsonException or ProtonAuthenticationRequiredException)
        {
            _logger.LogWarning("Automatic Proton export failed: {Error}", ex.Message);
            return new VpnBulkImportResult(0, 0, 1, [ex.Message]);
        }
        finally
        {
            try
            {
                if (Directory.Exists(staging))
                    Directory.Delete(staging, true);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
