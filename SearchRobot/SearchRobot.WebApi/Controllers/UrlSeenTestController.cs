using Microsoft.AspNetCore.Mvc;
using SearchRobot.Application.Services.ContentAnalyzer;
using SearchRobot.Application.Services.HtmlDownloader;
using SearchRobot.Application.Services.UrlSeen;
using SearchRobot.Domain.Entities;

namespace SearchRobot.WebApi.Controllers;

/// <summary>
/// Тестовый контроллер для проверки UrlSeenService (дедупликация URL и контента).
/// </summary>
[ApiController]
[Route("api/test/[controller]")]
public class UrlSeenTestController(
    IUrlSeenService urlSeenService,
    IHtmlDownloader htmlDownloader,
    IContentAnalyzer contentAnalyzer,
    ILogger<UrlSeenTestController> logger)
    : ControllerBase
{
    private readonly ILogger<UrlSeenTestController> _logger = logger;

    /// <summary>
    /// Полная проверка дедупликации: по URL и по content hash.
    /// Скачивает страницу, анализирует контент и проверяет оба типа дубликатов.
    /// GET /api/test/UrlSeenTest/check-full-deduplication?url=https://example.com
    /// </summary>
    [HttpGet("check-full-deduplication")]
    public async Task<IActionResult> CheckFullDeduplication([FromQuery] string url, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return BadRequest(new { error = "URL parameter is required" });
        }

        _logger.LogInformation("Full deduplication check for: {Url}", url);

        // 1. Проверка по URL
        var hasSeenUrl = await urlSeenService.HasSeenAsync(url, cancellationToken);
        if (hasSeenUrl)
        {
            var existingUrlInfo = await urlSeenService.GetUrlInfoAsync(url, cancellationToken);
            return Ok(new
            {
                url,
                isDuplicate = true,
                duplicateType = "URL",
                reason = "URL already processed",
                existingUrl = new
                {
                    normalizedUrl = existingUrlInfo?.NormalizedUrl,
                    state = existingUrlInfo?.State.ToString(),
                    discoveredAt = existingUrlInfo?.DiscoveredAt
                }
            });
        }

        // 2. Скачиваем страницу
        _logger.LogInformation("Downloading page: {Url}", url);
        var downloadResult = await htmlDownloader.DownloadAsync(url, cancellationToken);

        if (!downloadResult.IsSuccess)
        {
            return Ok(new
            {
                url,
                isDuplicate = false,
                error = $"Failed to download: {downloadResult.ErrorMessage}",
                status = downloadResult.Status.ToString(),
                httpStatusCode = (int)downloadResult.HttpStatusCode
            });
        }

        // 3. Анализируем контент
        _logger.LogInformation("Analyzing content from: {Url}", url);
        var analysisResult = await contentAnalyzer.AnalyzeAsync(downloadResult.Content!, url, cancellationToken);

        if (analysisResult.HasError)
        {
            return Ok(new
            {
                url,
                isDuplicate = false,
                error = $"Failed to analyze: {analysisResult.ErrorMessage}"
            });
        }

        var contentHash = analysisResult.ContentHash;

        // 4. Проверка по content hash
        var hasSeenContent = await urlSeenService.HasSeenContentAsync(contentHash, cancellationToken);
        if (hasSeenContent)
        {
            var firstUrl = await urlSeenService.GetFirstUrlByContentHashAsync(contentHash, cancellationToken);
            return Ok(new
            {
                url,
                isDuplicate = true,
                duplicateType = "ContentHash",
                reason = "Content already seen on another URL",
                contentHash = contentHash[..16] + "...",
                firstSeenAt = firstUrl,
                analysis = new
                {
                    wordCount = analysisResult.WordCount,
                    linksCount = analysisResult.Links.Count,
                    title = analysisResult.Metadata.Title
                }
            });
        }

        // 5. Новый контент! Сохраняем URL и hash
        var urlObject = new UrlObject(url, depth: 0, priority: 1);
        urlObject.MarkAsCompleted();
        await urlSeenService.AddOrUpdateAsync(urlObject, cancellationToken);
        await urlSeenService.MarkContentAsSeenAsync(contentHash, url, cancellationToken);

        _logger.LogInformation("New unique content from: {Url}, Hash: {Hash}", url, contentHash[..8]);

        return Ok(new
        {
            url,
            isDuplicate = false,
            duplicateType = "None",
            reason = "New unique content",
            contentHash = contentHash[..16] + "...",
            analysis = new
            {
                wordCount = analysisResult.WordCount,
                linksCount = analysisResult.Links.Count,
                internalLinks = analysisResult.InternalLinks.Count,
                externalLinks = analysisResult.ExternalLinks.Count,
                title = analysisResult.Metadata.Title,
                description = analysisResult.Metadata.Description?.Length > 100
                    ? analysisResult.Metadata.Description[..100] + "..."
                    : analysisResult.Metadata.Description
            },
            timing = new
            {
                downloadMs = downloadResult.Duration.TotalMilliseconds,
                analysisMs = analysisResult.AnalysisDuration.TotalMilliseconds,
                totalMs = (downloadResult.Duration + analysisResult.AnalysisDuration).TotalMilliseconds
            }
        });
    }

    /// <summary>
    /// Получить статистику по URL.
    /// GET /api/test/UrlSeenTest/statistics
    /// </summary>
    [HttpGet("statistics")]
    public async Task<IActionResult> GetStatistics(CancellationToken cancellationToken)
    {
        var stats = await urlSeenService.GetStatisticsAsync(cancellationToken);

        return Ok(new
        {
            totalUrls = stats.TotalUrls,
            discovered = stats.Discovered,
            queued = stats.Queued,
            downloading = stats.Downloading,
            completed = stats.Completed,
            failed = stats.Failed,
            skipped = stats.Skipped,
            urlsByDomain = stats.UrlsByDomain.Take(10).ToDictionary(x => x.Key, x => x.Value),
            urlsByDepth = stats.UrlsByDepth.OrderBy(x => x.Key).ToDictionary(x => x.Key, x => x.Value)
        });
    }
}
