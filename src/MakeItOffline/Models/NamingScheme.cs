using System;
using System.Collections.Generic;

namespace MakeItOffline.Avalonia.Models;

/// <summary>
/// Represents a custom naming scheme for downloaded files
/// Supports template-based file naming with token replacement
/// </summary>
public class NamingScheme
{
    /// <summary>
    /// Gets or sets the template string with tokens to be replaced
    /// Example: "{uploader}/{upload_date}/{title}.{ext}"
    /// </summary>
    public required string Template { get; set; }

    /// <summary>
    /// Gets or sets the name of this naming scheme (for UI display)
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// Gets or sets the description of this naming scheme
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets whether this is the default naming scheme
    /// </summary>
    public bool IsDefault { get; set; }

    /// <summary>
    /// Gets or sets the creation date of this scheme
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Gets or sets the last modified date of this scheme
    /// </summary>
    public DateTime? ModifiedAt { get; set; }
}

/// <summary>
/// Represents a token that can be used in naming schemes
/// </summary>
public class NamingToken
{
    /// <summary>
    /// Gets or sets the token name (e.g., "title", "uploader")
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Gets or sets the human-readable description of the token
    /// </summary>
    public required string Description { get; set; }

    /// <summary>
    /// Gets or sets an example value for this token
    /// </summary>
    public string? Example { get; set; }

    /// <summary>
    /// Gets or sets whether this token is always available
    /// </summary>
    public bool IsRequired { get; set; }

    /// <summary>
    /// Gets or sets the category of this token (e.g., "Video", "Playlist", "Channel")
    /// </summary>
    public string? Category { get; set; }
}

/// <summary>
/// Result of template validation
/// </summary>
public class TemplateValidationResult
{
    /// <summary>
    /// Gets or sets whether the template is valid
    /// </summary>
    public bool IsValid { get; set; }

    /// <summary>
    /// Gets or sets the list of validation errors
    /// </summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>
    /// Gets or sets the list of validation warnings
    /// </summary>
    public List<string> Warnings { get; set; } = new();

    /// <summary>
    /// Gets or sets the list of tokens found in the template
    /// </summary>
    public List<string> FoundTokens { get; set; } = new();
}
