using Microsoft.AspNetCore.Mvc;
using SearchRobot.Application.Services.ContentAnalyzer;
using SearchRobot.Application.Services.HtmlDownloader;

namespace SearchRobot.WebApi.Controllers;

/// <summary>
/// Тестовый контроллер для проверки ContentAnalyzer.
/// </summary>
[ApiController]
[Route("api/test/[controller]")]
public class ContentAnalyzerTestController : ControllerBase
{
    private readonly IContentAnalyzer _contentAnalyzer;
    private readonly IHtmlDownloader _htmlDownloader;
    private readonly ILogger<ContentAnalyzerTestController> _logger;

    public ContentAnalyzerTestController(
        IContentAnalyzer contentAnalyzer,
        IHtmlDownloader htmlDownloader,
        ILogger<ContentAnalyzerTestController> logger)
    {
        _contentAnalyzer = contentAnalyzer;
        _htmlDownloader = htmlDownloader;
        _logger = logger;
    }

    /// <summary>
    /// Анализирует HTML контент (прямой ввод).
    /// POST /api/test/ContentAnalyzerTest/analyze
    /// Body: { "html": "<html>...</html>", "sourceUrl": "https://example.com" }
    /// </summary>
    [HttpPost("analyze")]
    public async Task<IActionResult> AnalyzeHtml([FromBody] AnalyzeRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Html))
        {
            return BadRequest(new { error = "HTML content is required" });
        }

        if (string.IsNullOrWhiteSpace(request.SourceUrl))
        {
            return BadRequest(new { error = "Source URL is required" });
        }

        _logger.LogInformation("Analyzing HTML content from: {Url}", request.SourceUrl);

        var result = await _contentAnalyzer.AnalyzeAsync(request.Html, request.SourceUrl, cancellationToken);

        if (result.HasError)
        {
            return StatusCode(500, new
            {
                error = result.ErrorMessage,
                duration = $"{result.AnalysisDuration.TotalMilliseconds:F2}ms"
            });
        }

        return Ok(new
        {
            sourceUrl = result.SourceUrl,
            metadata = new
            {
                title = result.Metadata.Title,
                description = result.Metadata.Description,
                keywords = result.Metadata.Keywords,
                language = result.Metadata.Language,
                canonicalUrl = result.Metadata.CanonicalUrl,
                author = result.Metadata.Author,
                publishedDate = result.Metadata.PublishedDate,
                ogTitle = result.Metadata.OgTitle,
                ogDescription = result.Metadata.OgDescription,
                ogImage = result.Metadata.OgImage
            },
            statistics = new
            {
                totalLinks = result.Links.Count,
                internalLinks = result.InternalLinks.Count,
                externalLinks = result.ExternalLinks.Count,
                images = result.Images.Count,
                wordCount = result.WordCount,
                contentSize = result.ContentSize,
                contentHash = result.ContentHash
            },
            links = result.Links.Take(20).ToList(), // Первые 20 ссылок
            internalLinks = result.InternalLinks.Take(10).ToList(),
            externalLinks = result.ExternalLinks.Take(10).ToList(),
            images = result.Images.Take(10).ToList(),
            textPreview = result.TextContent.Length > 500
                ? result.TextContent[..500] + "..."
                : result.TextContent,
            duration = $"{result.AnalysisDuration.TotalMilliseconds:F2}ms"
        });
    }

    /// <summary>
    /// Загружает страницу и анализирует её.
    /// GET /api/test/ContentAnalyzerTest/analyze-url?url=https://example.com
    /// </summary>
    [HttpGet("analyze-url")]
    public async Task<IActionResult> AnalyzeUrl([FromQuery] string url, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return BadRequest(new { error = "URL parameter is required" });
        }

        _logger.LogInformation("Downloading and analyzing: {Url}", url);

        // Шаг 1: Загружаем HTML
        var downloadResult = await _htmlDownloader.DownloadAsync(url, cancellationToken);

        if (!downloadResult.IsSuccess)
        {
            return Ok(new
            {
                step = "download",
                status = downloadResult.Status.ToString(),
                error = downloadResult.ErrorMessage,
                httpStatusCode = (int)downloadResult.HttpStatusCode,
                redirectUrl = downloadResult.RedirectUrl
            });
        }

        // Шаг 2: Анализируем HTML
        var analysisResult = await _contentAnalyzer.AnalyzeAsync(downloadResult.Content!, url, cancellationToken);

        if (analysisResult.HasError)
        {
            return StatusCode(500, new
            {
                step = "analysis",
                error = analysisResult.ErrorMessage,
                duration = $"{analysisResult.AnalysisDuration.TotalMilliseconds:F2}ms"
            });
        }

        return Ok(new
        {
            downloadDuration = $"{downloadResult.Duration.TotalMilliseconds:F2}ms",
            analysisDuration = $"{analysisResult.AnalysisDuration.TotalMilliseconds:F2}ms",
            totalDuration = $"{(downloadResult.Duration + analysisResult.AnalysisDuration).TotalMilliseconds:F2}ms",
            sourceUrl = analysisResult.SourceUrl,
            metadata = new
            {
                title = analysisResult.Metadata.Title,
                description = analysisResult.Metadata.Description,
                keywords = analysisResult.Metadata.Keywords,
                language = analysisResult.Metadata.Language,
                canonicalUrl = analysisResult.Metadata.CanonicalUrl,
                author = analysisResult.Metadata.Author,
                publishedDate = analysisResult.Metadata.PublishedDate,
                ogTitle = analysisResult.Metadata.OgTitle,
                ogDescription = analysisResult.Metadata.OgDescription,
                ogImage = analysisResult.Metadata.OgImage
            },
            statistics = new
            {
                totalLinks = analysisResult.Links.Count,
                internalLinks = analysisResult.InternalLinks.Count,
                externalLinks = analysisResult.ExternalLinks.Count,
                images = analysisResult.Images.Count,
                wordCount = analysisResult.WordCount,
                contentSize = analysisResult.ContentSize,
                contentHash = analysisResult.ContentHash
            },
            links = analysisResult.Links.Take(20).ToList(),
            internalLinks = analysisResult.InternalLinks.Take(10).ToList(),
            externalLinks = analysisResult.ExternalLinks.Take(10).ToList(),
            images = analysisResult.Images.Take(10).ToList(),
            textPreview = analysisResult.TextContent.Length > 500
                ? analysisResult.TextContent[..500] + "..."
                : analysisResult.TextContent
        });
    }

    /// <summary>
    /// Batch анализ нескольких URL.
    /// POST /api/test/ContentAnalyzerTest/analyze-batch
    /// Body: { "urls": ["https://example.com", "https://google.com"] }
    /// </summary>
    [HttpPost("analyze-batch")]
    public async Task<IActionResult> AnalyzeBatch([FromBody] BatchAnalyzeRequest request, CancellationToken cancellationToken)
    {
        if (request.Urls == null || !request.Urls.Any())
        {
            return BadRequest(new { error = "URLs array is required" });
        }

        _logger.LogInformation("Batch analyzing {Count} URLs", request.Urls.Length);

        var tasks = request.Urls.Select(url => AnalyzeUrlForBatch(url, cancellationToken));
        var results = await Task.WhenAll(tasks);

        return Ok(new
        {
            totalUrls = request.Urls.Length,
            successCount = results.Count(r => r.Success),
            failureCount = results.Count(r => !r.Success),
            results
        });
    }

    private async Task<BatchAnalysisResult> AnalyzeUrlForBatch(string url, CancellationToken cancellationToken)
    {
        try
        {
            var downloadResult = await _htmlDownloader.DownloadAsync(url, cancellationToken);
            if (!downloadResult.IsSuccess)
            {
                return new BatchAnalysisResult
                {
                    Url = url,
                    Success = false,
                    Error = downloadResult.ErrorMessage,
                    Status = downloadResult.Status.ToString()
                };
            }

            var analysisResult = await _contentAnalyzer.AnalyzeAsync(downloadResult.Content!, url, cancellationToken);

            return new BatchAnalysisResult
            {
                Url = url,
                Success = !analysisResult.HasError,
                Error = analysisResult.ErrorMessage,
                Status = "Success",
                Metadata = new BatchMetadata
                {
                    Title = analysisResult.Metadata.Title,
                    Description = analysisResult.Metadata.Description?.Length > 100
                        ? analysisResult.Metadata.Description[..100] + "..."
                        : analysisResult.Metadata.Description
                },
                Statistics = new BatchStatistics
                {
                    TotalLinks = analysisResult.Links.Count,
                    InternalLinks = analysisResult.InternalLinks.Count,
                    ExternalLinks = analysisResult.ExternalLinks.Count,
                    WordCount = analysisResult.WordCount
                }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing URL: {Url}", url);
            return new BatchAnalysisResult
            {
                Url = url,
                Success = false,
                Error = ex.Message,
                Status = "Error"
            };
        }
    }
}

public record AnalyzeRequest(string Html, string SourceUrl);
public record BatchAnalyzeRequest(string[] Urls);

public class BatchAnalysisResult
{
    public required string Url { get; init; }
    public required bool Success { get; init; }
    public string? Error { get; init; }
    public required string Status { get; init; }
    public BatchMetadata? Metadata { get; init; }
    public BatchStatistics? Statistics { get; init; }
}

public class BatchMetadata
{
    public string? Title { get; init; }
    public string? Description { get; init; }
}

public class BatchStatistics
{
    public int TotalLinks { get; init; }
    public int InternalLinks { get; init; }
    public int ExternalLinks { get; init; }
    public int WordCount { get; init; }
}
