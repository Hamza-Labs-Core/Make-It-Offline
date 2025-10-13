using System;

namespace MakeItOffline.Avalonia.Exceptions;

/// <summary>
/// Exception thrown when a database operation fails
/// </summary>
public class DatabaseException : MakeItOfflineException
{
    public DatabaseOperationType OperationType { get; set; }

    public DatabaseException(
        string message,
        string userMessage,
        DatabaseOperationType operationType,
        bool isRetryable = true,
        Exception? innerException = null)
        : base(message, userMessage, $"DATABASE_{operationType}", isRetryable, innerException)
    {
        OperationType = operationType;
        Context = new { OperationType = operationType };
    }

    public static DatabaseException ConnectionFailed(Exception? innerException = null)
    {
        return new DatabaseException(
            "Failed to connect to database",
            "Unable to connect to the database. The application may not function correctly.",
            DatabaseOperationType.ConnectionFailed,
            isRetryable: true,
            innerException: innerException);
    }

    public static DatabaseException MigrationFailed(Exception? innerException = null)
    {
        return new DatabaseException(
            "Database migration failed",
            "Failed to update the database schema. Please restart the application.",
            DatabaseOperationType.MigrationFailed,
            isRetryable: false,
            innerException: innerException);
    }

    public static DatabaseException QueryFailed(string operation, Exception? innerException = null)
    {
        return new DatabaseException(
            $"Database query failed: {operation}",
            "A database error occurred. Please try again.",
            DatabaseOperationType.QueryFailed,
            isRetryable: true,
            innerException: innerException)
        {
            Context = new { Operation = operation }
        };
    }

    public static DatabaseException ConstraintViolation(string constraint, Exception? innerException = null)
    {
        return new DatabaseException(
            $"Database constraint violation: {constraint}",
            "This operation would create a conflict. Please check your input and try again.",
            DatabaseOperationType.ConstraintViolation,
            isRetryable: false,
            innerException: innerException)
        {
            Context = new { Constraint = constraint }
        };
    }
}

public enum DatabaseOperationType
{
    ConnectionFailed,
    MigrationFailed,
    QueryFailed,
    ConstraintViolation,
    Timeout,
    Deadlock
}
