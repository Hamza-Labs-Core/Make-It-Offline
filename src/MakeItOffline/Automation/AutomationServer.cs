using System;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.Automation;

/// <summary>
/// Receives commands from the command line. Only processes of the same user can connect.
/// </summary>
public sealed class AutomationServer : IDisposable
{
    private readonly string _channelName;
    private readonly Func<AutomationRequest, Task<string>> _execute;
    private readonly ILoggerService _logger;
    private readonly CancellationTokenSource _stopping = new();

    public AutomationServer(string channelName, Func<AutomationRequest, Task<string>> execute)
    {
        _channelName = channelName;
        _execute = execute;
        _logger = LoggerService.ForContext<AutomationServer>();
    }

    /// <summary>
    /// Start listening. Returns false when another instance with the same data already listens.
    /// </summary>
    public bool Start()
    {
        NamedPipeServerStream first;
        try
        {
            first = CreatePipe(PipeOptions.FirstPipeInstance);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // On Linux and macOS the channel is a file, left behind when an instance ended without closing it
            if (!AutomationChannel.IsAbandoned(_channelName) || !TryRemoveAbandoned())
            {
                _logger.LogWarning("Command line control is off, another instance already provides it: {Message}", ex.Message);
                return false;
            }

            try
            {
                first = CreatePipe(PipeOptions.FirstPipeInstance);
            }
            catch (Exception retry) when (retry is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning("Command line control is off: {Message}", retry.Message);
                return false;
            }
        }

        _ = AcceptAsync(first, _stopping.Token);
        _logger.LogInformation("Command line control is ready on channel {Channel}", _channelName);
        return true;
    }

    private bool TryRemoveAbandoned()
    {
        var path = AutomationChannel.GetSocketPath(_channelName);
        try
        {
            File.Delete(path);
            _logger.LogInformation("Removed the command line channel {Path} a closed instance left behind", path);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning("Could not remove the abandoned command line channel {Path}: {Message}", path, ex.Message);
            return false;
        }
    }

    public void Dispose()
    {
        _stopping.Cancel();
        _stopping.Dispose();
    }

    private NamedPipeServerStream CreatePipe(PipeOptions extra = PipeOptions.None)
    {
        return new NamedPipeServerStream(
            _channelName,
            PipeDirection.InOut,
            NamedPipeServerStream.MaxAllowedServerInstances,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly | extra);
    }

    private async Task AcceptAsync(NamedPipeServerStream pipe, CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                await pipe.WaitForConnectionAsync(token);
                var connected = pipe;
                pipe = CreatePipe();
                _ = HandleAsync(connected, token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (IOException ex)
            {
                _logger.LogWarning("Command line connection failed: {Message}", ex.Message);
                await pipe.DisposeAsync();
                pipe = CreatePipe();
            }
        }

        await pipe.DisposeAsync();
    }

    private async Task HandleAsync(NamedPipeServerStream pipe, CancellationToken token)
    {
        await using (pipe)
        {
            try
            {
                using var reader = new StreamReader(pipe, Encoding.UTF8, leaveOpen: true);
                await using var writer = new StreamWriter(pipe, new UTF8Encoding(false), leaveOpen: true);

                var line = await reader.ReadLineAsync(token);
                if (line == null)
                {
                    return;
                }

                var response = await ExecuteAsync(line);
                await writer.WriteLineAsync(JsonSerializer.Serialize(response));
                await writer.FlushAsync(token);
            }
            catch (Exception ex) when (ex is IOException or OperationCanceledException or ObjectDisposedException)
            {
                _logger.LogDebug("Command line disconnected: {Message}", ex.Message);
            }
        }
    }

    private async Task<AutomationResponse> ExecuteAsync(string line)
    {
        try
        {
            var request = JsonSerializer.Deserialize<AutomationRequest>(line)
                ?? throw new AutomationException("Empty command");

            // Only the command name is logged: arguments can contain passwords typed into a form
            _logger.LogInformation("Command line: {Command}", request.Args.Length > 0 ? request.Args[0] : string.Empty);
            return new AutomationResponse(true, await _execute(request));
        }
        catch (AutomationException ex)
        {
            return new AutomationResponse(false, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Command line command failed");
            return new AutomationResponse(false, $"{ex.GetType().Name}: {ex.Message}");
        }
    }
}
