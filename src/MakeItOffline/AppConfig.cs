namespace MakeItOffline;

public class AppConfig
{
    public string DefaultOutputPath { get; set; } = Environment.CurrentDirectory;
    public string DefaultQuality { get; set; } = "best";
    public bool ShowProgress { get; set; } = true;
    public string YtDlpPath { get; set; } = "yt-dlp";
    public List<string> RecentUrls { get; set; } = new();
    public int MaxRecentUrls { get; set; } = 10;

    public void AddRecentUrl(string url)
    {
        RecentUrls.Remove(url);
        RecentUrls.Insert(0, url);
        
        if (RecentUrls.Count > MaxRecentUrls)
        {
            RecentUrls.RemoveRange(MaxRecentUrls, RecentUrls.Count - MaxRecentUrls);
        }
    }
}
