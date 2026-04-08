using Microsoft.Extensions.Options;
using SearchRobot.Core.Common.Entities;
using SearchRobot.Core.HtmlDownloader.WebApi.Options;
using SearchRobot.Core.UrlFrontier.Infrastructure.Constants;
using SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq.MessageBroker.Abstractions;

namespace SearchRobot.Core.HtmlDownloader.WebApi.Workers;

public class DownloaderWorker(
    IHtmlDownloader htmlDownloader,
    IQueueConsumer queueConsumer,
    IQueueProducer queueProducer,
    IOptions<DownloaderOptions> options,
    ILogger<DownloaderWorker> logger) : BackgroundService
{
    private DownloaderOptions Options => options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("DownloaderWorker starting ({Workers} workers)...", Options.MaxConcurrentWorkers);

        var workers = Enumerable
            .Range(0, Options.MaxConcurrentWorkers)
            .Select(workerId => queueConsumer.SubscribeAsync<UrlObject>(
                QueuesConstants.AfterPolitenessQueueName,
                async urlObject => await ProcessAsync(workerId, urlObject, stoppingToken),
                stoppingToken));

        await Task.WhenAll(workers);
    }

    private async Task ProcessAsync(int workerId, UrlObject urlObject, CancellationToken cancellationToken)
    {
        logger.LogDebug("Worker {WorkerId} downloading URL: {Url}", workerId, urlObject.Url);

        var result = await htmlDownloader.DownloadAsync(urlObject.Url, cancellationToken);

        if (!result.IsSuccess)
        {
            logger.LogWarning("Failed to download {Url}: {Error}", urlObject.Url, result.ErrorMessage);
            return;
        }

        var downloadedContent = new DownloadedContent(
            urlObject.Url,
            urlObject.ParentUrl,
            result.Content!);

        await queueProducer.PublishAsync(QueuesConstants.ParseQueueName, downloadedContent, cancellationToken);

        logger.LogInformation("Worker {WorkerId} downloaded and queued for parsing: {Url}", workerId, urlObject.Url);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("DownloaderWorker stopping...");
        await base.StopAsync(cancellationToken);
        logger.LogInformation("DownloaderWorker stopped");
    }
}
