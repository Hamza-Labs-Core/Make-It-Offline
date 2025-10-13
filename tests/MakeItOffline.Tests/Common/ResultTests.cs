using System;
using MakeItOffline.Avalonia.Common;
using MakeItOffline.Avalonia.Exceptions;
using Xunit;

namespace MakeItOffline.Tests.Common;

public class ResultTests
{
    [Fact]
    public void Success_ShouldCreateSuccessResult()
    {
        // Act
        var result = Result<int>.Success(42);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal(42, result.Value);
        Assert.Null(result.Error);
    }

    [Fact]
    public void Failure_ShouldCreateFailureResult()
    {
        // Arrange
        var exception = ValidationException.RequiredField("Name");

        // Act
        var result = Result<int>.Failure(exception);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.True(result.IsFailure);
        Assert.Equal(0, result.Value);
        Assert.NotNull(result.Error);
        Assert.Same(exception, result.Error);
    }

    [Fact]
    public void OnSuccess_ShouldExecuteActionWhenSuccessful()
    {
        // Arrange
        var result = Result<int>.Success(42);
        var executed = false;

        // Act
        result.OnSuccess(value =>
        {
            executed = true;
            Assert.Equal(42, value);
        });

        // Assert
        Assert.True(executed);
    }

    [Fact]
    public void OnSuccess_ShouldNotExecuteActionWhenFailed()
    {
        // Arrange
        var result = Result<int>.Failure(ValidationException.RequiredField("Test"));
        var executed = false;

        // Act
        result.OnSuccess(_ => executed = true);

        // Assert
        Assert.False(executed);
    }

    [Fact]
    public void OnFailure_ShouldExecuteActionWhenFailed()
    {
        // Arrange
        var exception = ValidationException.RequiredField("Test");
        var result = Result<int>.Failure(exception);
        var executed = false;

        // Act
        result.OnFailure(error =>
        {
            executed = true;
            Assert.Same(exception, error);
        });

        // Assert
        Assert.True(executed);
    }

    [Fact]
    public void Map_ShouldTransformSuccessValue()
    {
        // Arrange
        var result = Result<int>.Success(42);

        // Act
        var mapped = result.Map(value => value.ToString());

        // Assert
        Assert.True(mapped.IsSuccess);
        Assert.Equal("42", mapped.Value);
    }

    [Fact]
    public void Map_ShouldPropagateFailure()
    {
        // Arrange
        var exception = ValidationException.RequiredField("Test");
        var result = Result<int>.Failure(exception);

        // Act
        var mapped = result.Map(value => value.ToString());

        // Assert
        Assert.False(mapped.IsSuccess);
        Assert.Same(exception, mapped.Error);
    }

    [Fact]
    public void Bind_ShouldChainOperations()
    {
        // Arrange
        var result = Result<int>.Success(42);

        // Act
        var bound = result.Bind(value =>
            value > 0
                ? Result<string>.Success(value.ToString())
                : Result<string>.Failure(ValidationException.RequiredField("Value")));

        // Assert
        Assert.True(bound.IsSuccess);
        Assert.Equal("42", bound.Value);
    }

    [Fact]
    public void Unwrap_ShouldReturnValueWhenSuccessful()
    {
        // Arrange
        var result = Result<int>.Success(42);

        // Act
        var value = result.Unwrap();

        // Assert
        Assert.Equal(42, value);
    }

    [Fact]
    public void Unwrap_ShouldThrowWhenFailed()
    {
        // Arrange
        var exception = ValidationException.RequiredField("Test");
        var result = Result<int>.Failure(exception);

        // Act & Assert
        var thrownException = Assert.Throws<ValidationException>(() => result.Unwrap());
        Assert.Same(exception, thrownException);
    }

    [Fact]
    public void UnwrapOr_ShouldReturnValueWhenSuccessful()
    {
        // Arrange
        var result = Result<int>.Success(42);

        // Act
        var value = result.UnwrapOr(0);

        // Assert
        Assert.Equal(42, value);
    }

    [Fact]
    public void UnwrapOr_ShouldReturnDefaultWhenFailed()
    {
        // Arrange
        var result = Result<int>.Failure(ValidationException.RequiredField("Test"));

        // Act
        var value = result.UnwrapOr(99);

        // Assert
        Assert.Equal(99, value);
    }

    [Fact]
    public void Match_ShouldExecuteSuccessPath()
    {
        // Arrange
        var result = Result<int>.Success(42);

        // Act
        var output = result.Match(
            onSuccess: value => $"Success: {value}",
            onFailure: error => $"Failure: {error.Message}");

        // Assert
        Assert.Equal("Success: 42", output);
    }

    [Fact]
    public void Match_ShouldExecuteFailurePath()
    {
        // Arrange
        var exception = ValidationException.RequiredField("Test");
        var result = Result<int>.Failure(exception);

        // Act
        var output = result.Match(
            onSuccess: value => $"Success: {value}",
            onFailure: error => $"Failure: {error.ErrorCode}");

        // Assert
        Assert.Contains("VALIDATION_FAILED", output);
    }

    [Fact]
    public void ResultWithoutValue_Success_ShouldWork()
    {
        // Act
        var result = Result.Success();

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
    }

    [Fact]
    public void ResultWithoutValue_Failure_ShouldWork()
    {
        // Arrange
        var exception = ValidationException.RequiredField("Test");

        // Act
        var result = Result.Failure(exception);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Same(exception, result.Error);
    }
}
