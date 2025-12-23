using System.Collections.Generic;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for applying custom naming schemes to downloaded files
/// Supports template-based naming with token replacement and filename sanitization
/// </summary>
public interface INamingService
{
    /// <summary>
    /// Applies a naming scheme template to video metadata
    /// </summary>
    /// <param name="scheme">The naming scheme containing the template</param>
    /// <param name="metadata">Dictionary of metadata values (title, uploader, etc.)</param>
    /// <returns>The formatted filename with sanitized path components</returns>
    /// <exception cref="System.ArgumentNullException">Thrown when scheme or metadata is null</exception>
    string ApplyNamingScheme(NamingScheme scheme, Dictionary<string, object> metadata);

    /// <summary>
    /// Gets the list of all available tokens that can be used in naming schemes
    /// </summary>
    /// <returns>List of available naming tokens with descriptions</returns>
    List<NamingToken> GetAvailableTokens();

    /// <summary>
    /// Validates a template string for correctness
    /// </summary>
    /// <param name="template">The template string to validate</param>
    /// <returns>Validation result with errors and warnings</returns>
    TemplateValidationResult ValidateTemplate(string template);
}
