using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Services;
using Serilog;
using Serilog.Events;
using Xunit;

namespace MakeItOffline.Tests.Services;

public class LoggerServiceTests : IDisposable
{
    private readonly string _testLogPath;
    private readonly ILoggerService _loggerService;

    public LoggerServiceTests()
    {
        // Create temporary log directory for tests
        _testLogPath = Path.Combine(Path.GetTempPath(), "MakeItOffline_LogTests", Guid.NewGuid().ToString());
        Directory.CreateDirectory(_testLogPath);

        // Configure Serilog for testing
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Verbose()
            .WriteTo.File(
                path: Path.Combine(_testLogPath, "test-.log"),
                rollingInterval: RollingInterval.Infinite,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
            .CreateLogger();

        _loggerService = new LoggerService();
    }

    public void Dispose()
    {
        Log.CloseAndFlush();

        // Clean up test log files
        if (Directory.Exists(_testLogPath))
        {
            try
            {
                Directory.Delete(_testLogPath, recursive: true);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    [Fact]
    public void LogInformation_ShouldWriteToFile()
    {
        // Arrange
        var testMessage = "Test information message";

        // Act
        _loggerService.LogInformation(testMessage);
        Log.CloseAndFlush(); // Force flush

        // Assert
        var logFiles = Directory.GetFiles(_testLogPath, "test-*.log");
        Assert.NotEmpty(logFiles);

        var logContent = File.ReadAllText(logFiles[0]);
        Assert.Contains(testMessage, logContent);
        Assert.Contains("[INF]", logContent);
    }

    [Fact]
    public void LogInformation_WithParameters_ShouldFormatCorrectly()
    {
        // Arrange
        var videoId = 42;
        var title = "Test Video";

        // Act
        _loggerService.LogInformation("Processing video {VideoId}: {Title}", videoId, title);
        Log.CloseAndFlush();

        // Assert
        var logFiles = Directory.GetFiles(_testLogPath, "test-*.log");
        var logContent = File.ReadAllText(logFiles[0]);

        Assert.Contains("Processing video 42", logContent);
        Assert.Contains("Test Video", logContent);
    }

    [Fact]
    public void LogError_WithException_ShouldIncludeStackTrace()
    {
        // Arrange
        var exception = new InvalidOperationException("Test exception message");

        // Act
        _loggerService.LogError(exception, "An error occurred during test");
        Log.CloseAndFlush();

        // Assert
        var logFiles = Directory.GetFiles(_testLogPath, "test-*.log");
        var logContent = File.ReadAllText(logFiles[0]);

        Assert.Contains("An error occurred during test", logContent);
        Assert.Contains("Test exception message", logContent);
        Assert.Contains("[ERR]", logContent);
        Assert.Contains("System.InvalidOperationException", logContent);
    }

    [Fact]
    public void LogWarning_ShouldWriteWithWarningLevel()
    {
        // Arrange
        var warningMessage = "This is a warning";

        // Act
        _loggerService.LogWarning(warningMessage);
        Log.CloseAndFlush();

        // Assert
        var logFiles = Directory.GetFiles(_testLogPath, "test-*.log");
        var logContent = File.ReadAllText(logFiles[0]);

        Assert.Contains(warningMessage, logContent);
        Assert.Contains("[WRN]", logContent);
    }

    [Fact]
    public void LogDebug_ShouldWriteWithDebugLevel()
    {
        // Arrange
        var debugMessage = "Debug information";

        // Act
        _loggerService.LogDebug(debugMessage);
        Log.CloseAndFlush();

        // Assert
        var logFiles = Directory.GetFiles(_testLogPath, "test-*.log");
        var logContent = File.ReadAllText(logFiles[0]);

        Assert.Contains(debugMessage, logContent);
        Assert.Contains("[DBG]", logContent);
    }

    [Fact]
    public void LogPerformance_ShouldFormatDuration()
    {
        // Arrange
        var operation = "TestOperation";
        var duration = TimeSpan.FromMilliseconds(1234.567);

        // Act
        _loggerService.LogPerformance(operation, duration);
        Log.CloseAndFlush();

        // Assert
        var logFiles = Directory.GetFiles(_testLogPath, "test-*.log");
        var logContent = File.ReadAllText(logFiles[0]);

        Assert.Contains("Performance", logContent);
        Assert.Contains("TestOperation", logContent);
        Assert.Contains("1234", logContent); // Duration in ms
    }

    [Fact]
    public void LogPerformance_WithAdditionalData_ShouldIncludeData()
    {
        // Arrange
        var operation = "VideoDownload";
        var duration = TimeSpan.FromSeconds(5);
        var additionalData = new { VideoId = 123, FileSize = 50_000_000 };

        // Act
        _loggerService.LogPerformance(operation, duration, additionalData);
        Log.CloseAndFlush();

        // Assert
        var logFiles = Directory.GetFiles(_testLogPath, "test-*.log");
        var logContent = File.ReadAllText(logFiles[0]);

        Assert.Contains("VideoDownload", logContent);
        Assert.Contains("5000", logContent); // 5 seconds in ms
        Assert.Contains("VideoId", logContent);
        Assert.Contains("123", logContent);
    }

    [Fact]
    public void ForContext_ShouldCreateContextualLogger()
    {
        // Act
        var contextLogger = LoggerService.ForContext<LoggerServiceTests>();
        contextLogger.LogInformation("Test with context");
        Log.CloseAndFlush();

        // Assert
        var logFiles = Directory.GetFiles(_testLogPath, "test-*.log");
        var logContent = File.ReadAllText(logFiles[0]);

        Assert.Contains("Test with context", logContent);
        // Context should be included in structured logging
    }

    [Fact]
    public async Task ConcurrentLogging_ShouldBeThreadSafe()
    {
        // Arrange
        var tasks = new Task[100];

        // Act
        for (int i = 0; i < 100; i++)
        {
            var index = i;
            tasks[i] = Task.Run(() =>
            {
                _loggerService.LogInformation("Concurrent log message {Index}", index);
            });
        }

        await Task.WhenAll(tasks);
        Log.CloseAndFlush();

        // Assert
        var logFiles = Directory.GetFiles(_testLogPath, "test-*.log");
        var logContent = File.ReadAllText(logFiles[0]);

        // All 100 messages should be present
        var messageCount = logContent.Split('\n')
            .Count(line => line.Contains("Concurrent log message"));

        Assert.Equal(100, messageCount);
    }

    [Fact]
    public void LogError_WithoutException_ShouldWriteErrorLevel()
    {
        // Arrange
        var errorMessage = "Error without exception";

        // Act
        _loggerService.LogError(errorMessage);
        Log.CloseAndFlush();

        // Assert
        var logFiles = Directory.GetFiles(_testLogPath, "test-*.log");
        var logContent = File.ReadAllText(logFiles[0]);

        Assert.Contains(errorMessage, logContent);
        Assert.Contains("[ERR]", logContent);
    }

    [Fact]
    public void LogVerbose_ShouldWriteWithVerboseLevel()
    {
        // Arrange
        var verboseMessage = "Verbose trace message";

        // Act
        _loggerService.LogVerbose(verboseMessage);
        Log.CloseAndFlush();

        // Assert
        var logFiles = Directory.GetFiles(_testLogPath, "test-*.log");
        var logContent = File.ReadAllText(logFiles[0]);

        Assert.Contains(verboseMessage, logContent);
        Assert.Contains("[VRB]", logContent);
    }

    [Fact]
    public void LogFatal_ShouldWriteWithFatalLevel()
    {
        // Arrange
        var exception = new Exception("Fatal error");
        var fatalMessage = "Application is terminating";

        // Act
        _loggerService.LogFatal(exception, fatalMessage);
        Log.CloseAndFlush();

        // Assert
        var logFiles = Directory.GetFiles(_testLogPath, "test-*.log");
        var logContent = File.ReadAllText(logFiles[0]);

        Assert.Contains(fatalMessage, logContent);
        Assert.Contains("Fatal error", logContent);
        Assert.Contains("[FTL]", logContent);
    }
}
