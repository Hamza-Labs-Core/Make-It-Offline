using System.CommandLine;
using MakeItOffline;

var rootCommand = new RootCommand("Make It Offline - A Tartube replacement for downloading and managing videos");

var downloadCommand = new Command("download", "Download a video from a URL");
var urlArgument = new Argument<string>("url", "The URL of the video to download");
var outputOption = new Option<string?>(
    aliases: new[] { "--output", "-o" },
    description: "Output directory for downloaded videos",
    getDefaultValue: () => Environment.CurrentDirectory);
var qualityOption = new Option<string?>(
    aliases: new[] { "--quality", "-q" },
    description: "Video quality (best, worst, or specific format)",
    getDefaultValue: () => "best");

downloadCommand.AddArgument(urlArgument);
downloadCommand.AddOption(outputOption);
downloadCommand.AddOption(qualityOption);

downloadCommand.SetHandler(async (string url, string? output, string? quality) =>
{
    var downloader = new VideoDownloader();
    await downloader.DownloadAsync(url, output ?? Environment.CurrentDirectory, quality ?? "best");
}, urlArgument, outputOption, qualityOption);

var listCommand = new Command("list", "List downloaded videos");
listCommand.SetHandler(() =>
{
    Console.WriteLine("Listing downloaded videos...");
    // TODO: Implement video listing
});

rootCommand.AddCommand(downloadCommand);
rootCommand.AddCommand(listCommand);

return await rootCommand.InvokeAsync(args);
