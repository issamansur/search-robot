using SearchRobot.Core.UrlFrontier.Infrastructure;

namespace SearchRobot.Core.UrlFrontier.WebApi.Workers;

public class SeedUrlsWorker(
    ScanFrontier frontier,
    IConfiguration configuration,
    ILogger<SeedUrlsWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var seedUrls = configuration.GetSection("Frontier:SeedUrls").Get<string[]>() ?? [];
        if (seedUrls.Length == 0)
            return;

        await frontier.Initialized;

        await frontier.AddUrlsAsync(seedUrls, parentUrl: null, stoppingToken);

        logger.LogInformation("Added {Count} seed URLs to frontier", seedUrls.Length);
    }
}
