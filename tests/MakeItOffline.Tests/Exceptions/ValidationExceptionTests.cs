using System.Collections.Generic;
using MakeItOffline.Avalonia.Exceptions;
using Xunit;

namespace MakeItOffline.Tests.Exceptions;

public class ValidationExceptionTests
{
    [Fact]
    public void InvalidUrl_ShouldCreateValidationException()
    {
        // Arrange
        var invalidUrl = "not-a-url";

        // Act
        var exception = ValidationException.InvalidUrl(invalidUrl);

        // Assert
        Assert.False(exception.IsRetryable);
        Assert.Contains(invalidUrl, exception.UserMessage);
        Assert.Equal("VALIDATION_FAILED", exception.ErrorCode);
    }

    [Fact]
    public void RequiredField_ShouldCreateValidationException()
    {
        // Arrange
        var fieldName = "Email";

        // Act
        var exception = ValidationException.RequiredField(fieldName);

        // Assert
        Assert.Contains(fieldName, exception.UserMessage);
        Assert.Single(exception.ValidationErrors);
        Assert.Contains(fieldName, exception.ValidationErrors.Keys);
    }

    [Fact]
    public void MultipleErrors_ShouldFormatNicely()
    {
        // Arrange
        var errors = new Dictionary<string, List<string>>
        {
            { "Email", new List<string> { "Email is required", "Email must be valid" } },
            { "Password", new List<string> { "Password is too short" } }
        };

        // Act
        var exception = new ValidationException("Multiple validation errors", errors);

        // Assert
        Assert.Contains("Email is required", exception.UserMessage);
        Assert.Contains("Password is too short", exception.UserMessage);
    }
}
