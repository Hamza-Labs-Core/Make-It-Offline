using System;
using MakeItOffline.Avalonia.Exceptions;

namespace MakeItOffline.Avalonia.Common;

/// <summary>
/// Represents the result of an operation that can succeed or fail
/// </summary>
/// <typeparam name="T">The type of the success value</typeparam>
public class Result<T>
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public T? Value { get; }
    public MakeItOfflineException? Error { get; }
    public string? ErrorMessage => Error?.Message;
    public string? UserMessage => Error?.UserMessage;

    private Result(T value)
    {
        IsSuccess = true;
        Value = value;
        Error = null;
    }

    private Result(MakeItOfflineException error)
    {
        IsSuccess = false;
        Value = default;
        Error = error;
    }

    public static Result<T> Success(T value) => new(value);
    public static Result<T> Failure(MakeItOfflineException error) => new(error);

    /// <summary>
    /// Execute an action if the result is successful
    /// </summary>
    public Result<T> OnSuccess(Action<T> action)
    {
        if (IsSuccess && Value != null)
            action(Value);
        return this;
    }

    /// <summary>
    /// Execute an action if the result is a failure
    /// </summary>
    public Result<T> OnFailure(Action<MakeItOfflineException> action)
    {
        if (IsFailure && Error != null)
            action(Error);
        return this;
    }

    /// <summary>
    /// Transform the success value
    /// </summary>
    public Result<TNew> Map<TNew>(Func<T, TNew> mapper)
    {
        if (IsFailure)
            return Result<TNew>.Failure(Error!);

        try
        {
            return Result<TNew>.Success(mapper(Value!));
        }
        catch (MakeItOfflineException ex)
        {
            return Result<TNew>.Failure(ex);
        }
        catch (Exception ex)
        {
            return Result<TNew>.Failure(new GenericException(
                ex.Message,
                "An unexpected error occurred. Please try again.",
                innerException: ex));
        }
    }

    /// <summary>
    /// Chain another operation that returns a Result
    /// </summary>
    public Result<TNew> Bind<TNew>(Func<T, Result<TNew>> binder)
    {
        if (IsFailure)
            return Result<TNew>.Failure(Error!);

        try
        {
            return binder(Value!);
        }
        catch (MakeItOfflineException ex)
        {
            return Result<TNew>.Failure(ex);
        }
        catch (Exception ex)
        {
            return Result<TNew>.Failure(new GenericException(
                ex.Message,
                "An unexpected error occurred. Please try again.",
                innerException: ex));
        }
    }

    /// <summary>
    /// Match on success or failure
    /// </summary>
    public TResult Match<TResult>(
        Func<T, TResult> onSuccess,
        Func<MakeItOfflineException, TResult> onFailure)
    {
        return IsSuccess ? onSuccess(Value!) : onFailure(Error!);
    }

    /// <summary>
    /// Get the value or throw the error
    /// </summary>
    public T Unwrap()
    {
        if (IsFailure)
            throw Error!;
        return Value!;
    }

    /// <summary>
    /// Get the value or a default value
    /// </summary>
    public T UnwrapOr(T defaultValue)
    {
        return IsSuccess ? Value! : defaultValue;
    }
}

/// <summary>
/// Result without a value (for operations that don't return data)
/// </summary>
public class Result
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public MakeItOfflineException? Error { get; }
    public string? ErrorMessage => Error?.Message;
    public string? UserMessage => Error?.UserMessage;

    private Result(bool isSuccess, MakeItOfflineException? error = null)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public static Result Success() => new(true);
    public static Result Failure(MakeItOfflineException error) => new(false, error);

    public Result OnSuccess(Action action)
    {
        if (IsSuccess)
            action();
        return this;
    }

    public Result OnFailure(Action<MakeItOfflineException> action)
    {
        if (IsFailure && Error != null)
            action(Error);
        return this;
    }

    public void Unwrap()
    {
        if (IsFailure)
            throw Error!;
    }
}

/// <summary>
/// Generic exception for unexpected errors
/// </summary>
public class GenericException : MakeItOfflineException
{
    public GenericException(
        string message,
        string userMessage,
        Exception? innerException = null)
        : base(message, userMessage, "GENERIC_ERROR", isRetryable: false, innerException)
    {
    }
}
