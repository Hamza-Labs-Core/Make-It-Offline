using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace MakeItOffline.Avalonia.Services.Import;

/// <summary>
/// Coordinates Tartube import process, handling automatic conversion from pickle to JSON
/// This is the main entry point for Tartube imports - handles both .db (pickle) and .json files seamlessly
/// </summary>
public class TartubeImportCoordinator
{
    private readonly ITartubeImportService _importService;
    private readonly ILogger<TartubeImportCoordinator>? _logger;

    public TartubeImportCoordinator(
        ITartubeImportService importService,
        ILogger<TartubeImportCoordinator>? logger = null)
    {
        _importService = importService;
        _logger = logger;
    }

    /// <summary>
    /// Import from Tartube database or JSON export file
    /// Automatically detects file type and converts if needed
    /// </summary>
    /// <param name="filePath">Path to tartube.db or tartube_export.json</param>
    /// <param name="options">Import options</param>
    /// <param name="progress">Progress reporter</param>
    /// <returns>Import result with statistics</returns>
    public async Task<ImportResult<ImportStatistics>> ImportFromTartubeAsync(
        string filePath,
        ImportOptions options,
        IProgress<ImportProgress>? progress = null)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("File path cannot be empty", nameof(filePath));

        if (!File.Exists(filePath))
            throw new FileNotFoundException($"File not found: {filePath}", filePath);

        string jsonPath = filePath;
        bool isTempFile = false;

        try
        {
            // Step 1: Detect file type and convert if needed
            if (IsTartubePickleDatabase(filePath))
            {
                _logger?.LogInformation("Detected Tartube pickle database, converting to JSON");

                progress?.Report(new ImportProgress
                {
                    Phase = ImportPhase.Loading,
                    Current = 0,
                    Total = 1,
                    Message = "Converting Tartube database to readable format..."
                });

                jsonPath = await ConvertTartubeDbToJsonAsync(filePath);
                isTempFile = true;

                _logger?.LogInformation("Conversion complete, temporary JSON created at: {Path}", jsonPath);
            }
            else
            {
                _logger?.LogInformation("Detected JSON export file, importing directly");
            }

            // Step 2: Load JSON export
            progress?.Report(new ImportProgress
            {
                Phase = ImportPhase.Loading,
                Current = 0,
                Total = 1,
                Message = "Loading Tartube export data..."
            });

            var loadResult = await _importService.LoadExportAsync(jsonPath);
            if (!loadResult.Success)
            {
                _logger?.LogError("Failed to load Tartube export: {Error}", loadResult.ErrorMessage);
                return new ImportResult<ImportStatistics>
                {
                    Success = false,
                    ErrorMessage = loadResult.ErrorMessage
                };
            }

            // Step 3: Validate
            progress?.Report(new ImportProgress
            {
                Phase = ImportPhase.Validating,
                Current = 0,
                Total = 1,
                Message = "Validating import data..."
            });

            var validationResult = await _importService.ValidateAsync(loadResult.Data!);
            if (!validationResult.IsValid)
            {
                _logger?.LogError("Validation failed: {Errors}", string.Join(", ", validationResult.Errors));
                return new ImportResult<ImportStatistics>
                {
                    Success = false,
                    ErrorMessage = $"Validation failed: {string.Join(", ", validationResult.Errors)}",
                    Warnings = validationResult.Warnings
                };
            }

            if (validationResult.Warnings.Count > 0)
            {
                _logger?.LogWarning("Validation warnings: {Warnings}", string.Join(", ", validationResult.Warnings));
            }

            // Step 4: Import
            _logger?.LogInformation("Starting import process");
            return await _importService.ImportAsync(loadResult.Data!, options, progress);
        }
        finally
        {
            // Step 5: Cleanup temporary JSON file
            if (isTempFile && File.Exists(jsonPath))
            {
                try
                {
                    File.Delete(jsonPath);
                    _logger?.LogDebug("Cleaned up temporary JSON file: {Path}", jsonPath);
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "Failed to delete temporary JSON file: {Path}", jsonPath);
                }
            }
        }
    }

    /// <summary>
    /// Detect if file is a Tartube pickle database
    /// </summary>
    private bool IsTartubePickleDatabase(string filePath)
    {
        // Check file extension first (fast path)
        if (filePath.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            return false;

        if (filePath.EndsWith(".db", StringComparison.OrdinalIgnoreCase))
            return true;

        // Check file content by reading magic bytes (pickle protocol markers)
        try
        {
            using var fs = File.OpenRead(filePath);
            var header = new byte[2];
            if (fs.Read(header, 0, 2) < 2)
                return false;

            // Pickle files start with 0x80 followed by protocol version (0x00-0x05)
            // See: https://docs.python.org/3/library/pickle.html#data-stream-format
            return header[0] == 0x80 && header[1] >= 0x00 && header[1] <= 0x05;
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to detect file type for: {Path}", filePath);
            return false;
        }
    }

    /// <summary>
    /// Convert Tartube pickle database to JSON using the Python converter script
    /// </summary>
    private async Task<string> ConvertTartubeDbToJsonAsync(string dbPath)
    {
        // Create temp file for JSON output
        var tempJsonPath = Path.Combine(
            Path.GetTempPath(),
            $"tartube_import_{Guid.NewGuid():N}.json"
        );

        // Find the Python converter script
        var pythonScript = FindConverterScript();
        if (pythonScript == null)
        {
            throw new FileNotFoundException(
                "Tartube converter script (convert_tartube_db.py) not found. " +
                "Please reinstall the application or ensure the tools directory is present."
            );
        }

        // Find Python executable
        string pythonCommand = await FindPythonCommandAsync();

        // Run the converter
        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = pythonCommand,
                Arguments = $"\"{pythonScript}\" \"{dbPath}\" \"{tempJsonPath}\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            }
        };

        _logger?.LogInformation("Converting Tartube database: {DbPath}", dbPath);
        _logger?.LogDebug("Running: {Command} {Args}", pythonCommand, process.StartInfo.Arguments);

        process.Start();

        var output = await process.StandardOutput.ReadToEndAsync();
        var error = await process.StandardError.ReadToEndAsync();

        await process.WaitForExitAsync();

        if (process.ExitCode != 0)
        {
            _logger?.LogError("Python converter failed with exit code {ExitCode}: {Error}", process.ExitCode, error);
            throw new Exception(
                $"Failed to convert Tartube database. Make sure Python 3.6+ is installed.\n\n" +
                $"Error: {error}\n\n" +
                $"You can also export JSON directly from Tartube:\n" +
                $"File > Database preferences > Dump database to JSON"
            );
        }

        if (!File.Exists(tempJsonPath))
        {
            throw new Exception(
                "Conversion completed but output file not found. " +
                "The converter may have failed silently."
            );
        }

        _logger?.LogInformation("Successfully converted Tartube database to JSON");
        _logger?.LogDebug("Converter output: {Output}", output);

        return tempJsonPath;
    }

    /// <summary>
    /// Find the convert_tartube_db.py script in the application directory
    /// </summary>
    private string? FindConverterScript()
    {
        var baseDirectory = AppDomain.CurrentDomain.BaseDirectory;

        // Try tools/convert_tartube_db.py
        var scriptPath = Path.Combine(baseDirectory, "tools", "convert_tartube_db.py");
        if (File.Exists(scriptPath))
            return scriptPath;

        // Try ../tools/convert_tartube_db.py (for development builds)
        scriptPath = Path.Combine(baseDirectory, "..", "tools", "convert_tartube_db.py");
        if (File.Exists(scriptPath))
            return Path.GetFullPath(scriptPath);

        // Try ../../tools/convert_tartube_db.py (for nested debug builds)
        scriptPath = Path.Combine(baseDirectory, "..", "..", "tools", "convert_tartube_db.py");
        if (File.Exists(scriptPath))
            return Path.GetFullPath(scriptPath);

        _logger?.LogError("Converter script not found in any expected location");
        return null;
    }

    /// <summary>
    /// Find Python executable (python3 or python)
    /// </summary>
    private async Task<string> FindPythonCommandAsync()
    {
        // Try python3 first (Linux/Mac standard, newer Windows installs)
        if (await IsPythonAvailableAsync("python3"))
        {
            _logger?.LogDebug("Using python3 command");
            return "python3";
        }

        // Try python (Windows standard, older installs)
        if (await IsPythonAvailableAsync("python"))
        {
            _logger?.LogDebug("Using python command");
            return "python";
        }

        _logger?.LogError("Python not found in PATH");
        throw new Exception(
            "Python is not installed or not in PATH.\n\n" +
            "Python 3.6+ is required to import Tartube databases.\n" +
            "Please install Python from python.org and restart the application.\n\n" +
            "Alternatively, you can export JSON directly from Tartube:\n" +
            "File > Database preferences > Dump database to JSON"
        );
    }

    /// <summary>
    /// Check if a Python command is available
    /// </summary>
    private async Task<bool> IsPythonAvailableAsync(string command)
    {
        try
        {
            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = command,
                    Arguments = "--version",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                }
            };

            process.Start();
            await process.WaitForExitAsync();

            if (process.ExitCode == 0)
            {
                var version = await process.StandardOutput.ReadToEndAsync();
                _logger?.LogDebug("{Command} version: {Version}", command, version.Trim());
                return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger?.LogDebug(ex, "Failed to check for {Command}", command);
            return false;
        }
    }

    /// <summary>
    /// Auto-detect Tartube database in common locations
    /// </summary>
    /// <returns>Path to tartube.db if found, null otherwise</returns>
    public string? AutoDetectTartubeDatabase()
    {
        _logger?.LogInformation("Searching for Tartube database in common locations");

        // Common Tartube data locations
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

        var possiblePaths = new[]
        {
            Path.Combine(home, "tartube-data", "tartube.db"),
            Path.Combine(home, ".tartube", "tartube.db"),
            Path.Combine(documents, "tartube-data", "tartube.db"),
            Path.Combine(documents, "Tartube", "tartube.db"),
            // Windows-specific paths
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "tartube", "tartube.db"),
            // Mac-specific paths
            Path.Combine(home, "Library", "Application Support", "tartube", "tartube.db"),
        };

        foreach (var path in possiblePaths)
        {
            if (File.Exists(path))
            {
                _logger?.LogInformation("Auto-detected Tartube database at: {Path}", path);
                return path;
            }
        }

        _logger?.LogInformation("No Tartube database found in common locations");
        return null;
    }

    /// <summary>
    /// Get preview statistics without importing
    /// </summary>
    public async Task<ImportResult<ImportStatistics>> GetPreviewAsync(
        string filePath,
        ImportOptions options)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("File path cannot be empty", nameof(filePath));

        if (!File.Exists(filePath))
            throw new FileNotFoundException($"File not found: {filePath}", filePath);

        string jsonPath = filePath;
        bool isTempFile = false;

        try
        {
            // Convert if needed
            if (IsTartubePickleDatabase(filePath))
            {
                _logger?.LogInformation("Converting database for preview");
                jsonPath = await ConvertTartubeDbToJsonAsync(filePath);
                isTempFile = true;
            }

            // Load and validate
            var loadResult = await _importService.LoadExportAsync(jsonPath);
            if (!loadResult.Success)
            {
                return new ImportResult<ImportStatistics>
                {
                    Success = false,
                    ErrorMessage = loadResult.ErrorMessage
                };
            }

            // Get statistics
            var stats = await _importService.GetStatisticsAsync(loadResult.Data!, options);

            return new ImportResult<ImportStatistics>
            {
                Success = true,
                Data = stats
            };
        }
        finally
        {
            // Cleanup
            if (isTempFile && File.Exists(jsonPath))
            {
                try
                {
                    File.Delete(jsonPath);
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "Failed to delete temporary preview file");
                }
            }
        }
    }
}
