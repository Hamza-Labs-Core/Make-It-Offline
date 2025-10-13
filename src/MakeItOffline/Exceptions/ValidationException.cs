using System;
using System.Collections.Generic;
using System.Linq;

namespace MakeItOffline.Avalonia.Exceptions;

/// <summary>
/// Exception thrown when validation fails
/// </summary>
public class ValidationException : MakeItOfflineException
{
    public Dictionary<string, List<string>> ValidationErrors { get; set; } = new();

    public ValidationException(
        string message,
        Dictionary<string, List<string>> validationErrors)
        : base(message, FormatUserMessage(validationErrors), "VALIDATION_FAILED", isRetryable: false)
    {
        ValidationErrors = validationErrors;
        Context = validationErrors;
    }

    public ValidationException(string fieldName, string errorMessage)
        : this("Validation failed", new Dictionary<string, List<string>>
        {
            { fieldName, new List<string> { errorMessage } }
        })
    {
    }

    private static string FormatUserMessage(Dictionary<string, List<string>> errors)
    {
        if (errors.Count == 0)
            return "Validation failed. Please check your input.";

        if (errors.Count == 1 && errors.First().Value.Count == 1)
            return errors.First().Value.First();

        return $"Please fix the following errors:\n- {string.Join("\n- ", errors.SelectMany(e => e.Value))}";
    }

    public static ValidationException InvalidUrl(string url)
    {
        return new ValidationException(
            "Url",
            $"'{url}' is not a valid URL. Please enter a valid video URL.");
    }

    public static ValidationException RequiredField(string fieldName)
    {
        return new ValidationException(
            fieldName,
            $"{fieldName} is required.");
    }

    public static ValidationException InvalidFormat(string fieldName, string expectedFormat)
    {
        return new ValidationException(
            fieldName,
            $"{fieldName} must be in {expectedFormat} format.");
    }
}
