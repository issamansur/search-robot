using System.Diagnostics;
using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SearchRobot.Application.Services.HtmlDownloader;

namespace SearchRobot.Infrastructure.Services.HtmlDownloader;

/// <summary>
/// Реализация HTML Downloader через HttpClient.
/// </summary>
public class HttpClientHtmlDownloader(
    IHttpClientFactory httpClientFactory,
    RobotsTxtService robotsTxtService,
    ILogger<HttpClientHtmlDownloader> logger,
    IOptions<DownloadOptions> defaultOptions)
    : IHtmlDownloader
{
    private readonly DownloadOptions _defaultOptions = defaultOptions.Value;

    public Task<DownloadResult> DownloadAsync(string url, CancellationToken cancellationToken = default)
    {
        return DownloadAsync(url, _defaultOptions, cancellationToken);
    }

    public async Task<DownloadResult> DownloadAsync(string url, DownloadOptions options, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            // Валидация URL
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                logger.LogWarning("Invalid URL: {Url}", url);
                return DownloadResult.Failed($"Invalid URL: {url}", HttpStatusCode.BadRequest, stopwatch.Elapsed);
            }

            // Проверка robots.txt
            if (options.RespectRobotsTxt)
            {
                var isAllowed = await robotsTxtService.IsAllowedAsync(url, options.UserAgent, cancellationToken);
                if (!isAllowed)
                {
                    logger.LogInformation("Robots.txt disallows crawling: {Url}", url);
                    return DownloadResult.RobotsTxtDisallowed(url, stopwatch.Elapsed);
                }
            }

            // Создаем HttpClient
            var client = httpClientFactory.CreateClient("HtmlDownloader");

            // Настраиваем timeout
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(options.RequestTimeout);

            // Создаем request
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("User-Agent", options.UserAgent);
            request.Headers.Add("Accept", options.AcceptHeader);
            request.Headers.Add("Accept-Language", options.AcceptLanguage);

            // Добавляем кастомные заголовки
            foreach (var (key, value) in options.CustomHeaders)
            {
                request.Headers.TryAddWithoutValidation(key, value);
            }

            // Выполняем запрос
            logger.LogDebug("Downloading: {Url}", url);
            var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cts.Token);

            // Обработка редиректов
            if (IsRedirect(response.StatusCode))
            {
                var redirectUrl = response.Headers.Location?.ToString();
                logger.LogDebug("Redirect from {Url} to {RedirectUrl} (status: {StatusCode})",
                    url, redirectUrl, response.StatusCode);

                return DownloadResult.Redirect(
                    redirectUrl ?? string.Empty,
                    response.StatusCode,
                    stopwatch.Elapsed
                );
            }

            // Обработка 404
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                logger.LogDebug("Not found: {Url}", url);
                return DownloadResult.NotFound(stopwatch.Elapsed);
            }

            // Обработка других ошибок
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Failed to download {Url}: {StatusCode}", url, response.StatusCode);
                return DownloadResult.Failed(
                    $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}",
                    response.StatusCode,
                    stopwatch.Elapsed
                );
            }

            // Проверка Content-Type
            var contentType = response.Content.Headers.ContentType?.MediaType ?? string.Empty;
            if (!IsHtmlContent(contentType))
            {
                logger.LogDebug("Skipping non-HTML content: {Url} (Content-Type: {ContentType})", url, contentType);
                return DownloadResult.Failed(
                    $"Not HTML content: {contentType}",
                    response.StatusCode,
                    stopwatch.Elapsed
                );
            }

            // Проверка размера контента
            var contentLength = response.Content.Headers.ContentLength;
            if (contentLength.HasValue && contentLength.Value > options.MaxContentSize)
            {
                logger.LogWarning("Content too large: {Url} ({Size} bytes)", url, contentLength.Value);
                return DownloadResult.Failed(
                    $"Content too large: {contentLength.Value} bytes (max: {options.MaxContentSize})",
                    response.StatusCode,
                    stopwatch.Elapsed
                );
            }

            // Читаем контент
            var content = await response.Content.ReadAsStringAsync(cts.Token);

            // Дополнительная проверка размера после загрузки
            if (content.Length > options.MaxContentSize)
            {
                logger.LogWarning("Content too large after download: {Url} ({Size} chars)", url, content.Length);
                return DownloadResult.Failed(
                    $"Content too large: {content.Length} chars (max: {options.MaxContentSize})",
                    response.StatusCode,
                    stopwatch.Elapsed
                );
            }

            // Собираем заголовки
            var headers = new Dictionary<string, string>();
            foreach (var header in response.Headers)
            {
                headers[header.Key] = string.Join(", ", header.Value);
            }
            foreach (var header in response.Content.Headers)
            {
                headers[header.Key] = string.Join(", ", header.Value);
            }

            logger.LogDebug("Successfully downloaded: {Url} ({Size} chars in {Duration}ms)",
                url, content.Length, stopwatch.ElapsedMilliseconds);

            return DownloadResult.Success(content, response.StatusCode, headers, stopwatch.Elapsed);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogInformation("Download cancelled: {Url}", url);
            throw;
        }
        catch (OperationCanceledException) // Timeout
        {
            logger.LogWarning("Download timeout: {Url}", url);
            return DownloadResult.Failed(
                $"Request timeout after {options.RequestTimeout.TotalSeconds}s",
                HttpStatusCode.RequestTimeout,
                stopwatch.Elapsed
            );
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "HTTP error downloading {Url}", url);
            return DownloadResult.Failed(
                $"HTTP error: {ex.Message}",
                HttpStatusCode.BadGateway,
                stopwatch.Elapsed
            );
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error downloading {Url}", url);
            return DownloadResult.Failed(
                $"Unexpected error: {ex.Message}",
                HttpStatusCode.InternalServerError,
                stopwatch.Elapsed
            );
        }
    }

    private static bool IsRedirect(HttpStatusCode statusCode)
    {
        return statusCode is
            HttpStatusCode.MovedPermanently or
            HttpStatusCode.Found or
            HttpStatusCode.SeeOther or
            HttpStatusCode.TemporaryRedirect or
            HttpStatusCode.PermanentRedirect;
    }

    private static bool IsHtmlContent(string contentType)
    {
        return contentType.Contains("text/html", StringComparison.OrdinalIgnoreCase) ||
               contentType.Contains("application/xhtml+xml", StringComparison.OrdinalIgnoreCase);
    }
}
