using Microsoft.AspNetCore.Mvc;
using SearchRobot.Application.Services.HtmlDownloader;

namespace SearchRobot.WebApi.Controllers;

/// <summary>
/// Тестовый контроллер для проверки HTML Downloader.
/// </summary>
[ApiController]
[Route("api/test/[controller]")]
public class DownloaderTestController : ControllerBase
{
    private readonly IHtmlDownloader _htmlDownloader;
    private readonly ILogger<DownloaderTestController> _logger;

    public DownloaderTestController(
        IHtmlDownloader htmlDownloader,
        ILogger<DownloaderTestController> logger)
    {
        _htmlDownloader = htmlDownloader;
        _logger = logger;
    }

    /// <summary>
    /// Тестовая загрузка HTML страницы.
    /// GET /api/test/DownloaderTest/download?url=https://example.com
    /// </summary>
    [HttpGet("download")]
    public async Task<IActionResult> Download([FromQuery] string url, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return BadRequest(new { error = "URL parameter is required" });
        }

        _logger.LogInformation("Testing download for URL: {Url}", url);

        var result = await _htmlDownloader.DownloadAsync(url, cancellationToken);

        return Ok(new
        {
            status = result.Status.ToString(),
            httpStatusCode = (int)result.HttpStatusCode,
            statusCodeName = result.HttpStatusCode.ToString(),
            contentLength = result.Content?.Length ?? 0,
            contentPreview = result.Content?.Length > 200
                ? result.Content.Substring(0, 200) + "..."
                : result.Content,
            redirectUrl = result.RedirectUrl,
            errorMessage = result.ErrorMessage,
            duration = $"{result.Duration.TotalMilliseconds:F2}ms",
            headers = result.Headers.Take(10).ToDictionary(kvp => kvp.Key, kvp => kvp.Value)
        });
    }

    /// <summary>
    /// Тестовая загрузка с кастомными опциями.
    /// POST /api/test/DownloaderTest/download-custom
    /// Body: { "url": "https://example.com", "respectRobotsTxt": false }
    /// </summary>
    [HttpPost("download-custom")]
    public async Task<IActionResult> DownloadCustom([FromBody] DownloadRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Url))
        {
            return BadRequest(new { error = "URL is required" });
        }

        _logger.LogInformation("Testing custom download for URL: {Url}", request.Url);

        var options = new DownloadOptions
        {
            RespectRobotsTxt = request.RespectRobotsTxt,
            RequestTimeout = TimeSpan.FromSeconds(request.TimeoutSeconds),
            MaxContentSize = request.MaxContentSize,
            UserAgent = request.UserAgent ?? "SearchRobot/1.0 (test)"
        };

        var result = await _htmlDownloader.DownloadAsync(request.Url, options, cancellationToken);

        return Ok(new
        {
            status = result.Status.ToString(),
            httpStatusCode = (int)result.HttpStatusCode,
            statusCodeName = result.HttpStatusCode.ToString(),
            contentLength = result.Content?.Length ?? 0,
            contentPreview = result.Content?.Length > 200
                ? result.Content.Substring(0, 200) + "..."
                : result.Content,
            redirectUrl = result.RedirectUrl,
            errorMessage = result.ErrorMessage,
            duration = $"{result.Duration.TotalMilliseconds:F2}ms",
            headers = result.Headers.Take(10).ToDictionary(kvp => kvp.Key, kvp => kvp.Value)
        });
    }

    /// <summary>
    /// Тестовая загрузка нескольких URL одновременно.
    /// POST /api/test/DownloaderTest/download-batch
    /// Body: { "urls": ["https://example.com", "https://google.com"] }
    /// </summary>
    [HttpPost("download-batch")]
    public async Task<IActionResult> DownloadBatch([FromBody] BatchDownloadRequest request, CancellationToken cancellationToken)
    {
        if (request.Urls == null || !request.Urls.Any())
        {
            return BadRequest(new { error = "URLs array is required" });
        }

        _logger.LogInformation("Testing batch download for {Count} URLs", request.Urls.Length);

        var tasks = request.Urls.Select(url => _htmlDownloader.DownloadAsync(url, cancellationToken));
        var results = await Task.WhenAll(tasks);

        return Ok(new
        {
            totalUrls = request.Urls.Length,
            results = results.Select((r, i) => new
            {
                url = request.Urls[i],
                status = r.Status.ToString(),
                httpStatusCode = (int)r.HttpStatusCode,
                contentLength = r.Content?.Length ?? 0,
                duration = $"{r.Duration.TotalMilliseconds:F2}ms",
                errorMessage = r.ErrorMessage
            })
        });
    }
}

public record DownloadRequest(
    string Url,
    bool RespectRobotsTxt = true,
    int TimeoutSeconds = 30,
    long MaxContentSize = 10 * 1024 * 1024,
    string? UserAgent = null
);

public record BatchDownloadRequest(string[] Urls);
