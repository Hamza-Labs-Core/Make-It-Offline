using System;
using System.IO;
using System.Text.Json;
using Avalonia;
using MakeItOffline.Avalonia.Models;
using Serilog;
using Serilog.Events;
using Serilog.Sinks.Splunk;

namespace MakeItOffline.Avalonia;

class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        // Initialize Serilog BEFORE anything else
        ConfigureSerilog();

        try
        {
            Log.Information("Starting Make-It-Offline application");
            BuildAvaloniaApp()
                .StartWithClassicDesktopLifetime(args);
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Application terminated unexpectedly");
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();

    /// <summary>
    /// Configure Serilog with file, console, and optionally Splunk sinks
    /// </summary>
    private static void ConfigureSerilog()
    {
        var logPath = GetLogPath();
        var logLevel = GetLogLevel();
        var splunkSettings = LoadSplunkSettings();

        var loggerConfig = new LoggerConfiguration()
            .MinimumLevel.Is(logLevel)
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
            .MinimumLevel.Override("System", LogEventLevel.Warning)
            .Enrich.WithThreadId()
            .Enrich.WithMachineName()
            .Enrich.WithEnvironmentName()
            .Enrich.WithProperty("Application", "Make-It-Offline")
            .Enrich.WithProperty("Version", typeof(Program).Assembly.GetName().Version?.ToString() ?? "unknown")
            // File logging (always enabled)
            .WriteTo.File(
                path: Path.Combine(logPath, "makeitoffline-.log"),
                rollingInterval: RollingInterval.Day,
                fileSizeLimitBytes: 10_485_760, // 10MB
                retainedFileCountLimit: 30,
                rollOnFileSizeLimit: true,
                shared: false, // Don't share log files (better performance)
                flushToDiskInterval: TimeSpan.FromSeconds(1),
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] [{ThreadId}] {Message:lj}{NewLine}{Exception}"
            );

#if DEBUG
        // Console logging (debug builds only)
        loggerConfig = loggerConfig.WriteTo.Console(
            outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}"
        );
#endif

        // Splunk logging (if enabled and configured)
        if (splunkSettings?.Enabled == true && splunkSettings.IsValid())
        {
            try
            {
                var splunkMinLevel = ParseLogLevel(splunkSettings.MinimumLevel);

                loggerConfig = loggerConfig.WriteTo.EventCollector(
                    splunkHost: splunkSettings.Host,
                    eventCollectorToken: splunkSettings.Token,
                    index: splunkSettings.Index,
                    source: splunkSettings.Source,
                    sourceType: splunkSettings.SourceType,
                    restrictedToMinimumLevel: splunkMinLevel,
                    batchSizeLimit: splunkSettings.BatchSizeLimit,
                    batchIntervalInSeconds: splunkSettings.BatchIntervalSeconds,
                    messageHandler: splunkSettings.SkipCertificateValidation
                        ? new System.Net.Http.HttpClientHandler
                        {
                            ServerCertificateCustomValidationCallback = (_, _, _, _) => true
                        }
                        : null
                );

                Log.Logger = loggerConfig.CreateLogger();
                Log.Information("Serilog configured with Splunk sink. Host: {SplunkHost}, Index: {SplunkIndex}",
                    splunkSettings.Host, splunkSettings.Index);
            }
            catch (Exception ex)
            {
                // If Splunk configuration fails, continue with file/console logging only
                Log.Logger = loggerConfig.CreateLogger();
                Log.Warning(ex, "Failed to configure Splunk logging. Continuing with file/console logging only.");
            }
        }
        else
        {
            Log.Logger = loggerConfig.CreateLogger();
            if (splunkSettings?.Enabled == true)
            {
                Log.Warning("Splunk logging is enabled but configuration is invalid. Using file/console logging only.");
            }
        }

        Log.Information("Serilog configured successfully. Log path: {LogPath}, Splunk enabled: {SplunkEnabled}",
            logPath, splunkSettings?.Enabled ?? false);
    }

    /// <summary>
    /// Get the log directory path (creates if doesn't exist)
    /// </summary>
    private static string GetLogPath()
    {
        var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var logPath = System.IO.Path.Combine(appDataPath, "Make-It-Offline", "logs");
        System.IO.Directory.CreateDirectory(logPath);
        return logPath;
    }

    /// <summary>
    /// Get log level from environment variable or default to Information
    /// </summary>
    private static LogEventLevel GetLogLevel()
    {
        var logLevelEnv = Environment.GetEnvironmentVariable("MAKEITOFFLINE_LOG_LEVEL");

        if (string.IsNullOrEmpty(logLevelEnv))
            return LogEventLevel.Information;

        return ParseLogLevel(logLevelEnv);
    }

    /// <summary>
    /// Parse log level string to LogEventLevel
    /// </summary>
    private static LogEventLevel ParseLogLevel(string logLevel)
    {
        return logLevel?.ToUpperInvariant() switch
        {
            "DEBUG" => LogEventLevel.Debug,
            "VERBOSE" => LogEventLevel.Verbose,
            "INFORMATION" => LogEventLevel.Information,
            "WARNING" => LogEventLevel.Warning,
            "ERROR" => LogEventLevel.Error,
            "FATAL" => LogEventLevel.Fatal,
            _ => LogEventLevel.Information
        };
    }

    /// <summary>
    /// Load Splunk settings from appsettings.json
    /// </summary>
    private static SplunkSettings? LoadSplunkSettings()
    {
        try
        {
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var settingsPath = Path.Combine(appDataPath, "Make-It-Offline", "appsettings.json");

            if (!File.Exists(settingsPath))
            {
                // Try environment variables as fallback
                var envEnabled = Environment.GetEnvironmentVariable("MAKEITOFFLINE_SPLUNK_ENABLED");
                if (envEnabled?.ToLowerInvariant() == "true")
                {
                    return new SplunkSettings
                    {
                        Enabled = true,
                        Host = Environment.GetEnvironmentVariable("MAKEITOFFLINE_SPLUNK_HOST") ?? "https://127.0.0.1:8089",
                        Token = Environment.GetEnvironmentVariable("MAKEITOFFLINE_SPLUNK_TOKEN") ?? string.Empty,
                        Index = Environment.GetEnvironmentVariable("MAKEITOFFLINE_SPLUNK_INDEX") ?? "main",
                        Source = Environment.GetEnvironmentVariable("MAKEITOFFLINE_SPLUNK_SOURCE") ?? "makeitoffline",
                        SourceType = Environment.GetEnvironmentVariable("MAKEITOFFLINE_SPLUNK_SOURCETYPE") ?? "_json",
                        SkipCertificateValidation = Environment.GetEnvironmentVariable("MAKEITOFFLINE_SPLUNK_SKIP_CERT_VALIDATION")?.ToLowerInvariant() == "true"
                    };
                }

                return null;
            }

            var json = File.ReadAllText(settingsPath);
            var settings = JsonSerializer.Deserialize<AppSettings>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                ReadCommentHandling = JsonCommentHandling.Skip
            });

            return settings?.Splunk;
        }
        catch (Exception ex)
        {
            // If settings loading fails, log and continue without Splunk
            Console.WriteLine($"Warning: Failed to load Splunk settings: {ex.Message}");
            return null;
        }
    }
}
