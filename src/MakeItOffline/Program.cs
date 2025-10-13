using System;
using Avalonia;
using Serilog;
using Serilog.Events;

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
    /// Configure Serilog with file and console sinks
    /// </summary>
    private static void ConfigureSerilog()
    {
        var logPath = GetLogPath();
        var logLevel = GetLogLevel();

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Is(logLevel)
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
            .MinimumLevel.Override("System", LogEventLevel.Warning)
            .Enrich.WithThreadId()
            .Enrich.WithMachineName()
            .Enrich.WithEnvironmentName()
            .WriteTo.File(
                path: System.IO.Path.Combine(logPath, "makeitoffline-.log"),
                rollingInterval: RollingInterval.Day,
                fileSizeLimitBytes: 10_485_760, // 10MB
                retainedFileCountLimit: 30,
                rollOnFileSizeLimit: true,
                shared: false, // Don't share log files (better performance)
                flushToDiskInterval: TimeSpan.FromSeconds(1),
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] [{ThreadId}] {Message:lj}{NewLine}{Exception}"
            )
#if DEBUG
            .WriteTo.Console(
                outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}"
            )
#endif
            .CreateLogger();

        Log.Information("Serilog configured successfully. Log path: {LogPath}", logPath);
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

        return logLevelEnv.ToUpperInvariant() switch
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
}
