using SearchRobot.Core.Common.Entities;
using SearchRobot.Core.UrlFrontier.Infrastructure.Constants;
using SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq.MessageBroker.Abstractions;

namespace SearchRobot.Core.HtmlDownloader.WebApi.Workers;

public class DownloaderWorker(
    IHtmlDownloader htmlDownloader,
    IQueueConsumer queueConsumer,
    IQueueProducer queueProducer,
    ILogger<DownloaderWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("DownloaderWorker starting...");

        await queueConsumer.SubscribeAsync<UrlObject>(
            QueuesConstants.AfterPolitenessQueueName,
            async urlObject => await ProcessAsync(urlObject, stoppingToken),
            stoppingToken);
    }

    private async Task ProcessAsync(UrlObject urlObject, CancellationToken cancellationToken)
    {
        logger.LogDebug("Downloading URL: {Url}", urlObject.Url);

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

        logger.LogInformation("Downloaded and queued for parsing: {Url}", urlObject.Url);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("DownloaderWorker stopping...");
        await base.StopAsync(cancellationToken);
        logger.LogInformation("DownloaderWorker stopped");
    }
}
