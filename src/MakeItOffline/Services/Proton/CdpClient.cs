using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace MakeItOffline.Avalonia.Services.Proton;

internal sealed class CdpClient : IAsyncDisposable
{
    private readonly ClientWebSocket _socket;
    private readonly SemaphoreSlim _callGate = new(1, 1);
    private int _nextId;

    private CdpClient(ClientWebSocket socket) => _socket = socket;

    public static async Task<CdpClient> ConnectAsync(string url, CancellationToken cancellationToken)
    {
        var socket = new ClientWebSocket();
        try
        {
            await socket.ConnectAsync(new Uri(url), cancellationToken);
            return new CdpClient(socket);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    public async Task<JsonDocument> CallAsync(string method, object? parameters, CancellationToken cancellationToken)
    {
        await _callGate.WaitAsync(cancellationToken);
        try
        {
            var id = Interlocked.Increment(ref _nextId);
            var json = JsonSerializer.Serialize(new { id, method, @params = parameters });
            var bytes = Encoding.UTF8.GetBytes(json);
            await _socket.SendAsync(bytes, WebSocketMessageType.Text, true, cancellationToken);

            while (true)
            {
                using var message = await ReceiveAsync(cancellationToken);
                var document = JsonDocument.Parse(message.ToArray());
                if (!document.RootElement.TryGetProperty("id", out var idProperty) || idProperty.GetInt32() != id)
                {
                    document.Dispose();
                    continue;
                }
                if (document.RootElement.TryGetProperty("error", out var error))
                {
                    var messageText = error.TryGetProperty("message", out var text) ? text.GetString() : method;
                    document.Dispose();
                    throw new InvalidOperationException($"Browser automation failed: {messageText}");
                }
                return document;
            }
        }
        finally
        {
            _callGate.Release();
        }
    }

    public async Task<string?> EvaluateAsync(string expression, CancellationToken cancellationToken)
    {
        using var response = await CallAsync("Runtime.evaluate", new
        {
            expression,
            awaitPromise = true,
            returnByValue = true
        }, cancellationToken);
        var result = response.RootElement.GetProperty("result");
        if (result.TryGetProperty("exceptionDetails", out var exception))
        {
            var text = exception.TryGetProperty("text", out var exceptionValue) ? exceptionValue.GetString() : "The page rejected the request.";
            throw new InvalidOperationException(text);
        }
        var remoteValue = result.GetProperty("result");
        return remoteValue.TryGetProperty("value", out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }

    private async Task<MemoryStream> ReceiveAsync(CancellationToken cancellationToken)
    {
        var output = new MemoryStream();
        var buffer = new byte[16 * 1024];
        while (true)
        {
            var result = await _socket.ReceiveAsync(buffer, cancellationToken);
            if (result.MessageType == WebSocketMessageType.Close)
                throw new InvalidOperationException("The browser closed its automation connection.");
            if (output.Length + result.Count > 32 * 1024 * 1024)
                throw new InvalidOperationException("The browser response was unexpectedly large.");
            output.Write(buffer, 0, result.Count);
            if (result.EndOfMessage)
                return output;
        }
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (_socket.State == WebSocketState.Open)
                await _socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Done", CancellationToken.None);
        }
        catch
        {
        }
        _socket.Dispose();
        _callGate.Dispose();
    }
}
