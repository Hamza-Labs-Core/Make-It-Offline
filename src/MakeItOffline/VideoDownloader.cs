using System.Diagnostics;
using System.Runtime.InteropServices;

namespace MakeItOffline;

public class VideoDownloader
{
    private readonly AppConfig _config;

    public VideoDownloader(AppConfig config)
    {
        _config = config;
    }

    public async Task DownloadAsync(string url, string outputPath, string quality)
    {
        Console.WriteLine($"Downloading video from: {url}");
        Console.WriteLine($"Output path: {outputPath}");
        Console.WriteLine($"Quality: {quality}");

        // Ensure output directory exists
        if (!Directory.Exists(outputPath))
        {
            Directory.CreateDirectory(outputPath);
        }

        // Check if yt-dlp is installed
        if (!await IsYtDlpInstalledAsync())
        {
            Console.WriteLine("Error: yt-dlp is not installed or not in PATH.");
            Console.WriteLine("Please install yt-dlp:");
            Console.WriteLine("  - On Windows: winget install yt-dlp or pip install yt-dlp");
            Console.WriteLine("  - On macOS: brew install yt-dlp");
            Console.WriteLine("  - On Linux: pip install yt-dlp or use your package manager");
            return;
        }

        // Build yt-dlp arguments
        var arguments = new List<string>
        {
            url,
            "-o", Path.Combine(outputPath, "%(title)s.%(ext)s")
        };

        // Add quality/format selection
        if (quality.ToLower() == "best")
        {
            arguments.Add("-f");
            arguments.Add("bestvideo+bestaudio/best");
        }
        else if (quality.ToLower() == "worst")
        {
            arguments.Add("-f");
            arguments.Add("worst");
        }
        else
        {
            arguments.Add("-f");
            arguments.Add(quality);
        }

        // Add progress reporting
        if (_config.ShowProgress)
        {
            arguments.Add("--progress");
            arguments.Add("--newline");
        }

        try
        {
            var processStartInfo = new ProcessStartInfo
            {
                FileName = _config.YtDlpPath,
                Arguments = string.Join(" ", arguments.Select(arg => 
                    arg.Contains(" ") ? $"\"{arg}\"" : arg)),
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(processStartInfo);
            if (process == null)
            {
                Console.WriteLine("Error: Failed to start yt-dlp process");
                return;
            }

            // Read output
            var outputTask = Task.Run(async () =>
            {
                while (!process.StandardOutput.EndOfStream)
                {
                    var line = await process.StandardOutput.ReadLineAsync();
                    if (!string.IsNullOrEmpty(line))
                    {
                        Console.WriteLine(line);
                    }
                }
            });

            var errorTask = Task.Run(async () =>
            {
                while (!process.StandardError.EndOfStream)
                {
                    var line = await process.StandardError.ReadLineAsync();
                    if (!string.IsNullOrEmpty(line))
                    {
                        Console.WriteLine($"Error: {line}");
                    }
                }
            });

            await Task.WhenAll(outputTask, errorTask);
            await process.WaitForExitAsync();

            if (process.ExitCode == 0)
            {
                Console.WriteLine("Download completed successfully!");
            }
            else
            {
                Console.WriteLine($"Download failed with exit code: {process.ExitCode}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error downloading video: {ex.Message}");
        }
    }

    private async Task<bool> IsYtDlpInstalledAsync()
    {
        try
        {
            var processStartInfo = new ProcessStartInfo
            {
                FileName = _config.YtDlpPath,
                Arguments = "--version",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(processStartInfo);
            if (process == null)
            {
                return false;
            }

            await process.WaitForExitAsync();
            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }
}
