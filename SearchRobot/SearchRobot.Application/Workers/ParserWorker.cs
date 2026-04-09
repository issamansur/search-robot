using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SearchRobot.Core.Common.Entities;
using SearchRobot.Core.ContentParser;
using SearchRobot.Core.ContentSeen;
using SearchRobot.Core.UrlFrontier.Abstractions.Queues;
using SearchRobot.Core.UrlFrontier.Infrastructure;
using SearchRobot.Core.UrlFrontier.Infrastructure.Constants;
using SearchRobot.Infrastructure.Storage;

namespace SearchRobot.Application.Workers;

public class ParserWorker(
    IQueueFactory<DownloadedContent> parseQueueFactory,
    IContentAnalyzer contentAnalyzer,
    IUrlSeenService urlSeenService,
    IHtmlStorage htmlStorage,
    ScanFrontier urlFrontier,
    IServiceScopeFactory scopeFactory,
    IOptions<WebCrawlerOptions> options,
    ILogger<ParserWorker> logger)
{
    private WebCrawlerOptions Options => options.Value;

    public async Task RunAsync(int workerId, CancellationToken cancellationToken)
    {
        logger.LogInformation("ParserWorker {WorkerId} started", workerId);

        var parseQueue = parseQueueFactory.CreateOrGetSimpleQueue(QueuesConstants.ParseQueueName);

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var content = await parseQueue.DequeueAsync(cancellationToken);

                if (content is null)
                {
                    await Task.Delay(150, cancellationToken);
                    continue;
                }

                try
                {
                    await ProcessAsync(content, cancellationToken);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "ParserWorker {WorkerId}: Error parsing {Url}", workerId, content.Url);
                }
            }
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("ParserWorker {WorkerId} cancelled", workerId);
        }
        catch (Exception ex)
        {
            logger.LogCritical(ex, "ParserWorker {WorkerId} crashed", workerId);
        }
    }

    private async Task ProcessAsync(DownloadedContent downloadedContent, CancellationToken cancellationToken)
    {
        logger.LogDebug("Parsing URL: {Url}", downloadedContent.Url);

        // 1. Сохраняем сырой HTML в S3 (необязательно — если MinIO недоступен, продолжаем без ключа)
        string? htmlStorageKey = null;
        try
        {
            htmlStorageKey = await htmlStorage.SaveAsync(downloadedContent.Url, downloadedContent.HtmlContent, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "S3 save failed for {Url}, continuing without storage key", downloadedContent.Url);
        }

        // 2. Дедупликация по контенту
        var contentHash = ComputeSha256Hash(downloadedContent.HtmlContent);

        if (await urlSeenService.HasSeenContentAsync(contentHash, cancellationToken))
        {
            logger.LogDebug("Duplicate content skipped: {Url}", downloadedContent.Url);
            return;
        }

        // 3. Парсим HTML
        var analysisResult = await contentAnalyzer.AnalyzeAsync(downloadedContent.HtmlContent, downloadedContent.Url, cancellationToken);

        logger.LogInformation("Parsed: {Url} | Links: {LinkCount} | Title: {Title}",
            downloadedContent.Url, analysisResult.Links.Count, analysisResult.Metadata.Title ?? "N/A");

        // 4. Помечаем контент как обработанный
        await urlSeenService.MarkContentAsSeenAsync(downloadedContent.Url, contentHash, cancellationToken);

        // 5. Фильтруем и добавляем новые URL в frontier
        var newUrls = await FilterUnseenUrlsAsync(analysisResult.Links, cancellationToken);
        if (newUrls.Count > 0)
        {
            await urlFrontier.AddUrlsAsync(newUrls, parentUrl: downloadedContent.Url, cancellationToken);
            logger.LogDebug("Added {Count} new URLs to frontier from {Url}", newUrls.Count, downloadedContent.Url);
        }

        // 6. Сохраняем в Postgres
        await using var scope = scopeFactory.CreateAsyncScope();
        var contentStorage = scope.ServiceProvider.GetRequiredService<IContentStorage>();
        await contentStorage.SaveAsync(downloadedContent.Url, downloadedContent.ParentUrl, analysisResult, htmlStorageKey, cancellationToken);
    }

    private async Task<List<string>> FilterUnseenUrlsAsync(IEnumerable<string> urls, CancellationToken cancellationToken)
    {
        var result = new List<string>();
        foreach (var url in urls)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) continue;
            if (Options.ExcludedDomains.Contains(uri.Host)) continue;
            if (!Options.AllowedSchemes.Contains(uri.Scheme)) continue;
            if (await urlSeenService.TryMarkAsSeenAsync(url, cancellationToken))
                result.Add(url);
        }
        return result;
    }

    private static string ComputeSha256Hash(string text)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        return Convert.ToHexString(bytes);
    }
}
