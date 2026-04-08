namespace SearchRobot.Core.HtmlDownloader.WebApi.Options;

public class DownloaderOptions
{
    public const string SectionName = "Downloader";

    public int MaxConcurrentWorkers { get; init; } = 2;
}
