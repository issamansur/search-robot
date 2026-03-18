using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SearchRobot.Core.ContentParser;
using SearchRobot.Core.ContentSeen;
using SearchRobot.Core.HtmlDownloader;
using SearchRobot.Core.UrlFrontier.Infrastructure;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace SearchRobot.Application;

/// <summary>
/// Главный сервис веб-краулера, объединяющий все компоненты.
///
/// Компоненты:
/// 1. URL Frontier - очередь URL с приоритизацией и politeness
/// 2. HTML Downloader - загрузка веб-страниц
/// 3. Content Parser - извлечение ссылок и контента
/// 4. URL Seen Service - дедупликация URL и контента
/// 5. Robots.txt - соблюдение правил robots.txt
///
/// Процесс краулинга:
/// ScanFrontier (URL Frontier) → HTML Downloader → Content Parser → Content Seen → обратно в Frontier
/// </summary>
public class WebCrawlerService(
    ScanFrontier urlFrontier,
    IHtmlDownloader htmlDownloader,
    IContentAnalyzer contentAnalyzer,
    IUrlSeenService urlSeenService,
    ILogger<WebCrawlerService> logger,
    IOptions<WebCrawlerOptions> options)
    : BackgroundService
{
    private WebCrawlerOptions WebCrawlerOptions => options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("WebCrawler starting...");

        // Ждем полной инициализации ScanFrontier
        logger.LogInformation("Waiting for ScanFrontier initialization...");
        await urlFrontier.Initialized;
        logger.LogInformation("ScanFrontier initialized successfully!");

        await InitializeSeedUrlsAsync(stoppingToken);

        logger.LogInformation("WebCrawler started successfully! Processing URLs...");

        await ProcessCrawlingLoopAsync(stoppingToken);
    }

    private async Task InitializeSeedUrlsAsync(CancellationToken cancellationToken)
    {
        if (WebCrawlerOptions.SeedUrls.Length == 0)
        {
            logger.LogWarning("No seed URLs provided. Crawler will wait for URLs to be added manually.");
            return;
        }

        logger.LogInformation("Adding {Count} seed URLs to the frontier", WebCrawlerOptions.SeedUrls.Length);
        await urlFrontier.AddUrlsAsync(WebCrawlerOptions.SeedUrls, cancellationToken);
    }

    private async Task ProcessCrawlingLoopAsync(CancellationToken stoppingToken)
    {
        // Создаем воркеры для параллельной обработки
        var workers = Enumerable.Range(0, WebCrawlerOptions.MaxConcurrentWorkers)
            .Select(workerId => CrawlWorkerAsync(workerId, stoppingToken))
            .ToArray();

        await Task.WhenAll(workers);
    }

    private async Task CrawlWorkerAsync(int workerId, CancellationToken stoppingToken)
    {
        logger.LogInformation("Worker {WorkerId} started", workerId);

        try
        {
            await foreach (var urlObject in urlFrontier.GetUrlsAsync(stoppingToken))
            {
                try
                {
                    await ProcessUrlAsync(urlObject.Url, stoppingToken);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Worker {WorkerId}: Error processing URL {Url}", workerId, urlObject.Url);
                }
            }
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("Worker {WorkerId} cancelled", workerId);
        }
        catch (Exception ex)
        {
            logger.LogCritical(ex, "Worker {WorkerId} crashed", workerId);
        }
    }

    private async Task ProcessUrlAsync(string url, CancellationToken cancellationToken)
    {
        logger.LogDebug("Processing URL: {Url}", url);

        // 1. Проверяем, не обрабатывали ли мы уже этот URL (URL Deduplication)
        if (await urlSeenService.HasSeenAsync(url, cancellationToken))
        {
            logger.LogDebug("URL already processed (seen): {Url}", url);
            return;
        }

        // 2. Загружаем HTML (HTML Downloader + Robots.txt check)
        var downloadResult = await htmlDownloader.DownloadAsync(url, cancellationToken);

        if (!downloadResult.IsSuccess)
        {
            logger.LogWarning("Failed to download {Url}: {Error}", url, downloadResult.ErrorMessage);
            await urlSeenService.MarkAsSeenAsync(url, cancellationToken); // Помечаем как обработанный чтобы не пытаться снова
            return;
        }

        // 3. Вычисляем hash контента для Content Deduplication
        var contentHash = ComputeSha256Hash(downloadResult.Content!);

        if (await urlSeenService.HasSeenContentAsync(contentHash, cancellationToken))
        {
            var originalUrl = await urlSeenService.GetFirstUrlByContentHashAsync(contentHash, cancellationToken);
            logger.LogDebug("Duplicate content detected. URL: {Url}, Original: {OriginalUrl}", url, originalUrl);
            await urlSeenService.MarkAsSeenAsync(url, cancellationToken);
            return;
        }

        // 4. Парсим контент (Content Parser)
        var analysisResult = await contentAnalyzer.AnalyzeAsync(downloadResult.Content!, url, cancellationToken);

        logger.LogInformation(
            "Successfully processed: {Url} | Links: {LinkCount} | Title: {Title}",
            url,
            analysisResult.Links.Count,
            analysisResult.Metadata.Title ?? "N/A"
        );

        // 5. Помечаем URL и контент как обработанный
        await urlSeenService.MarkAsSeenAsync(url, cancellationToken);
        await urlSeenService.MarkContentAsSeenAsync(url, contentHash, cancellationToken);

        // 6. Фильтруем и добавляем новые URL обратно в frontier (URL Filter)
        var newUrls = FilterUrls(analysisResult.Links);
        if (newUrls.Any())
        {
            await urlFrontier.AddUrlsAsync(newUrls, cancellationToken);
            logger.LogDebug("Added {Count} new URLs to frontier from {SourceUrl}", newUrls.Count, url);
        }

        // TODO: 7. Сохранить проиндексированный контент (Content Storage)
        // await _contentStorage.SaveAsync(url, analysisResult, cancellationToken);
    }

    private IReadOnlyList<string> FilterUrls(IReadOnlyList<string> urls)
    {
        // URL Filter - фильтруем URL по правилам
        return urls
            .Where(url => Uri.TryCreate(url, UriKind.Absolute, out _))
            .Where(url => !WebCrawlerOptions.ExcludedDomains.Contains(new Uri(url).Host))
            .Where(url => WebCrawlerOptions.AllowedSchemes.Contains(new Uri(url).Scheme))
            .ToList();
    }

    private static string ComputeSha256Hash(string text)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        return Convert.ToHexString(bytes);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("WebCrawler stopping...");
        await base.StopAsync(cancellationToken);
        logger.LogInformation("WebCrawler stopped successfully");
    }
}
