using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SearchRobot.Application.Workers;
using SearchRobot.Core.UrlFrontier.Infrastructure;

namespace SearchRobot.Application;

public class WebCrawlerService(
    ScanFrontier urlFrontier,
    DownloaderWorker downloaderWorker,
    ParserWorker parserWorker,
    ILogger<WebCrawlerService> logger,
    IOptions<WebCrawlerOptions> options)
    : BackgroundService
{
    private WebCrawlerOptions WebCrawlerOptions => options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("WebCrawler starting...");

        await urlFrontier.Initialized;
        logger.LogInformation("ScanFrontier initialized successfully!");

        await InitializeSeedUrlsAsync(stoppingToken);

        logger.LogInformation("WebCrawler started! Downloaders: {D}, Parsers: {P}",
            WebCrawlerOptions.MaxConcurrentWorkers,
            WebCrawlerOptions.MaxConcurrentParsers);

        var downloaders = Enumerable.Range(0, WebCrawlerOptions.MaxConcurrentWorkers)
            .Select(id => downloaderWorker.RunAsync(id, stoppingToken));

        var parsers = Enumerable.Range(0, WebCrawlerOptions.MaxConcurrentParsers)
            .Select(id => parserWorker.RunAsync(id, stoppingToken));

        await Task.WhenAll(downloaders.Concat(parsers));
    }

    private async Task InitializeSeedUrlsAsync(CancellationToken cancellationToken)
    {
        if (WebCrawlerOptions.SeedUrls.Length == 0)
        {
            logger.LogWarning("No seed URLs provided. Crawler will wait for URLs to be added manually.");
            return;
        }

        logger.LogInformation("Adding {Count} seed URLs to the frontier", WebCrawlerOptions.SeedUrls.Length);
        await urlFrontier.AddUrlsAsync(WebCrawlerOptions.SeedUrls, null, cancellationToken);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("WebCrawler stopping...");
        await base.StopAsync(cancellationToken);
        logger.LogInformation("WebCrawler stopped successfully");
    }
}
