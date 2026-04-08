using Microsoft.Extensions.Logging;
using SearchRobot.Core.Common.Entities;
using SearchRobot.Core.HtmlDownloader;
using SearchRobot.Core.UrlFrontier.Infrastructure;
using SearchRobot.Core.UrlFrontier.Infrastructure.Constants;
using SearchRobot.Core.UrlFrontier.Abstractions.Queues;

namespace SearchRobot.Application.Workers;

public class DownloaderWorker(
    ScanFrontier urlFrontier,
    IHtmlDownloader htmlDownloader,
    IQueueFactory<DownloadedContent> parseQueueFactory,
    ILogger<DownloaderWorker> logger)
{
    public async Task RunAsync(int workerId, CancellationToken cancellationToken)
    {
        logger.LogInformation("DownloaderWorker {WorkerId} started", workerId);

        try
        {
            await foreach (var urlObject in urlFrontier.GetUrlsAsync(cancellationToken))
            {
                try
                {
                    await ProcessAsync(urlObject, cancellationToken);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "DownloaderWorker {WorkerId}: Error processing URL {Url}", workerId, urlObject.Url);
                }
            }
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("DownloaderWorker {WorkerId} cancelled", workerId);
        }
        catch (Exception ex)
        {
            logger.LogCritical(ex, "DownloaderWorker {WorkerId} crashed", workerId);
        }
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

        var downloadedContent = new DownloadedContent(urlObject.Url, urlObject.ParentUrl, result.Content!);

        var parseQueue = parseQueueFactory.CreateOrGetSimpleQueue(QueuesConstants.ParseQueueName);
        await parseQueue.EnqueueAsync(downloadedContent, cancellationToken);

        logger.LogDebug("Downloaded and queued for parsing: {Url}", urlObject.Url);
    }
}
