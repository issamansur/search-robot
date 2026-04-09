using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using SearchRobot.Core.Common.Entities;
using SearchRobot.Core.ContentParser.WebApi.Options;
using SearchRobot.Core.ContentParser.WebApi.Services;
using SearchRobot.Core.ContentSeen;
using SearchRobot.Core.UrlFrontier.Infrastructure.Constants;
using SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq.MessageBroker.Abstractions;
using SearchRobot.Infrastructure.Storage;

namespace SearchRobot.Core.ContentParser.WebApi.Workers;

public class ParserWorker(
    IQueueConsumer queueConsumer,
    IContentAnalyzer contentAnalyzer,
    IUrlSeenService urlSeenService,
    IHtmlStorage htmlStorage,
    FrontierClient frontierClient,
    IServiceScopeFactory scopeFactory,
    IOptions<ParserOptions> options,
    ILogger<ParserWorker> logger) : BackgroundService
{
    private ParserOptions Options => options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("ParserWorker starting ({Workers} workers)...", Options.MaxConcurrentWorkers);

        var workers = Enumerable
            .Range(0, Options.MaxConcurrentWorkers)
            .Select(workerId => queueConsumer.SubscribeAsync<DownloadedContent>(
                QueuesConstants.ParseQueueName,
                async content => await ProcessAsync(workerId, content, stoppingToken),
                stoppingToken));

        await Task.WhenAll(workers);
    }

    private async Task ProcessAsync(int workerId, DownloadedContent downloadedContent, CancellationToken cancellationToken)
    {
        logger.LogDebug("Worker {WorkerId} parsing URL: {Url}", workerId, downloadedContent.Url);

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

        // 2. Парсим HTML
        var analysisResult = await contentAnalyzer.AnalyzeAsync(
            downloadedContent.HtmlContent,
            downloadedContent.Url,
            cancellationToken);

        logger.LogInformation(
            "Worker {WorkerId} parsed: {Url} | Links: {LinkCount} | Title: {Title}",
            workerId,
            downloadedContent.Url,
            analysisResult.Links.Count,
            analysisResult.Metadata.Title ?? "N/A");

        // 3. Помечаем контент как обработанный
        await urlSeenService.MarkContentAsSeenAsync(downloadedContent.Url, contentHash, cancellationToken);

        // 4. Фильтруем URL, помечаем как seen и отправляем в границу
        var newUrls = await FilterUnseenUrlsAsync(analysisResult.Links, cancellationToken);
        if (newUrls.Count > 0)
        {
            await frontierClient.AddUrlsAsync(newUrls, downloadedContent.Url, cancellationToken);
            logger.LogDebug("Sent {Count} new URLs to frontier from {Url}", newUrls.Count, downloadedContent.Url);
        }

        // 5. Сохраняем в Postgres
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

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("ParserWorker stopping...");
        await base.StopAsync(cancellationToken);
        logger.LogInformation("ParserWorker stopped");
    }
}
