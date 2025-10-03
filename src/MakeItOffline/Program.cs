using System.CommandLine;
using MakeItOffline;

var configManager = new ConfigManager();
var config = configManager.Load();

var rootCommand = new RootCommand("Make It Offline - A Tartube replacement for downloading and managing videos");

// Download command
var downloadCommand = new Command("download", "Download a video from a URL");
var urlArgument = new Argument<string>("url", "The URL of the video to download");
var outputOption = new Option<string?>(
    aliases: new[] { "--output", "-o" },
    description: "Output directory for downloaded videos",
    getDefaultValue: () => config.DefaultOutputPath);
var qualityOption = new Option<string?>(
    aliases: new[] { "--quality", "-q" },
    description: "Video quality (best, worst, or specific format)",
    getDefaultValue: () => config.DefaultQuality);

downloadCommand.AddArgument(urlArgument);
downloadCommand.AddOption(outputOption);
downloadCommand.AddOption(qualityOption);

downloadCommand.SetHandler(async (string url, string? output, string? quality) =>
{
    var downloader = new VideoDownloader(config);
    await downloader.DownloadAsync(url, output ?? config.DefaultOutputPath, quality ?? config.DefaultQuality);
    
    // Save URL to recent history
    config.AddRecentUrl(url);
    configManager.Save(config);
}, urlArgument, outputOption, qualityOption);

// List command
var listCommand = new Command("list", "List downloaded videos");
listCommand.SetHandler(() =>
{
    Console.WriteLine("Recent downloads:");
    if (config.RecentUrls.Count == 0)
    {
        Console.WriteLine("  No recent downloads found.");
    }
    else
    {
        for (int i = 0; i < config.RecentUrls.Count; i++)
        {
            Console.WriteLine($"  {i + 1}. {config.RecentUrls[i]}");
        }
    }
});

// Config command
var configCommand = new Command("config", "Manage configuration");
var showConfigCommand = new Command("show", "Show current configuration");
showConfigCommand.SetHandler(() =>
{
    Console.WriteLine($"Configuration file: {configManager.GetConfigPath()}");
    Console.WriteLine($"Default output path: {config.DefaultOutputPath}");
    Console.WriteLine($"Default quality: {config.DefaultQuality}");
    Console.WriteLine($"Show progress: {config.ShowProgress}");
    Console.WriteLine($"yt-dlp path: {config.YtDlpPath}");
    Console.WriteLine($"Recent URLs count: {config.RecentUrls.Count}");
});

var setOutputCommand = new Command("set-output", "Set default output directory");
var outputPathArgument = new Argument<string>("path", "The default output directory");
setOutputCommand.AddArgument(outputPathArgument);
setOutputCommand.SetHandler((string path) =>
{
    config.DefaultOutputPath = path;
    configManager.Save(config);
    Console.WriteLine($"Default output path set to: {path}");
}, outputPathArgument);

var setQualityCommand = new Command("set-quality", "Set default video quality");
var qualityArgument = new Argument<string>("quality", "The default quality (best, worst, or format)");
setQualityCommand.AddArgument(qualityArgument);
setQualityCommand.SetHandler((string quality) =>
{
    config.DefaultQuality = quality;
    configManager.Save(config);
    Console.WriteLine($"Default quality set to: {quality}");
}, qualityArgument);

configCommand.AddCommand(showConfigCommand);
configCommand.AddCommand(setOutputCommand);
configCommand.AddCommand(setQualityCommand);

rootCommand.AddCommand(downloadCommand);
rootCommand.AddCommand(listCommand);
rootCommand.AddCommand(configCommand);

return await rootCommand.InvokeAsync(args);
