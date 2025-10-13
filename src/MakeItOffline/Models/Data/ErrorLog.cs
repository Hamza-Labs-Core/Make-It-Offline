using System;

namespace MakeItOffline.Avalonia.Models.Data;

/// <summary>
/// Represents an error log entry in the database
/// </summary>
public class ErrorLog
{
    public int Id { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string ErrorCode { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string UserMessage { get; set; } = string.Empty;
    public string? StackTrace { get; set; }
    public string? Context { get; set; }
    public bool IsRetryable { get; set; }
    public string Severity { get; set; } = "Error"; // Info, Warning, Error, Fatal
    public string? Url { get; set; }
    public int? VideoId { get; set; }
    public Video? Video { get; set; }
}
