using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using SearchRobot.Application.Services.UrlSeen;
using SearchRobot.Domain.Entities;
using SearchRobot.Domain.Enums;

namespace SearchRobot.Infrastructure.Services.UrlSeen;

/// <summary>
/// In-memory реализация UrlSeenService для прототипирования и тестирования.
/// Хранит URL в ConcurrentDictionary.
/// ВНИМАНИЕ: При перезапуске приложения все данные теряются!
/// Для продакшна использовать Redis или базу данных.
/// </summary>
public class InMemoryUrlSeenService(
    ILogger<InMemoryUrlSeenService> logger) : IUrlSeenService
{
    private readonly ConcurrentDictionary<string, UrlObject> _urlCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, string> _contentHashCache = new(StringComparer.OrdinalIgnoreCase);

    public Task<bool> HasSeenAsync(string url, CancellationToken cancellationToken = default)
    {
        var normalizedUrl = NormalizeUrl(url);
        var hasSeen = _urlCache.ContainsKey(normalizedUrl);

        logger.LogDebug("HasSeen check for {Url} (normalized: {NormalizedUrl}): {Result}",
            url, normalizedUrl, hasSeen);

        return Task.FromResult(hasSeen);
    }

    public Task<UrlObject?> GetUrlInfoAsync(string url, CancellationToken cancellationToken = default)
    {
        var normalizedUrl = NormalizeUrl(url);
        _urlCache.TryGetValue(normalizedUrl, out var urlObject);

        return Task.FromResult(urlObject);
    }

    public Task AddOrUpdateAsync(UrlObject urlObject, CancellationToken cancellationToken = default)
    {
        var normalizedUrl = urlObject.NormalizedUrl;

        _urlCache.AddOrUpdate(
            normalizedUrl,
            urlObject, // Add
            (_, existing) => // Update
            {
                logger.LogDebug("Updating URL {Url}: {OldState} → {NewState}",
                    urlObject.Url, existing.State, urlObject.State);
                return urlObject;
            }
        );

        logger.LogDebug("Added/Updated URL: {Url} (state: {State})", urlObject.Url, urlObject.State);

        return Task.CompletedTask;
    }

    public Task UpdateStateAsync(string url, UrlState state, string? errorMessage = null, CancellationToken cancellationToken = default)
    {
        var normalizedUrl = NormalizeUrl(url);

        if (!_urlCache.TryGetValue(normalizedUrl, out var urlObject))
        {
            logger.LogWarning("Attempted to update non-existent URL: {Url}", url);
            return Task.CompletedTask;
        }

        // Обновляем состояние через методы UrlObject
        switch (state)
        {
            case UrlState.Queued:
                urlObject.MarkAsQueued();
                break;
            case UrlState.Downloading:
                urlObject.MarkAsDownloading();
                break;
            case UrlState.Analyzed:
                urlObject.MarkAsAnalyzed();
                break;
            case UrlState.Completed:
                urlObject.MarkAsCompleted();
                break;
            case UrlState.Failed:
                urlObject.MarkAsFailed(errorMessage ?? "Unknown error");
                break;
            case UrlState.SkippedRobotsTxt:
            case UrlState.SkippedDuplicate:
            case UrlState.SkippedContentDupe:
                urlObject.MarkAsSkipped(state);
                break;
            case UrlState.CancelledByUser:
                urlObject.MarkAsCancelled(byUser: true);
                break;
            case UrlState.CancelledBySystem:
                urlObject.MarkAsCancelled(byUser: false);
                break;
        }

        logger.LogDebug("Updated URL {Url} to state {State}", url, state);

        return Task.CompletedTask;
    }

    public Task<List<UrlObject>> GetUrlsForRetryAsync(int maxAttempts = 3, CancellationToken cancellationToken = default)
    {
        var urlsForRetry = _urlCache.Values
            .Where(u => u.State == UrlState.Failed && u.AttemptCount < maxAttempts)
            .OrderBy(u => u.LastAttemptAt)
            .ToList();

        logger.LogInformation("Found {Count} URLs for retry (max attempts: {MaxAttempts})",
            urlsForRetry.Count, maxAttempts);

        return Task.FromResult(urlsForRetry);
    }

    public Task<UrlStatistics> GetStatisticsAsync(CancellationToken cancellationToken = default)
    {
        var urls = _urlCache.Values.ToList();

        var statistics = new UrlStatistics
        {
            TotalUrls = urls.Count,
            Discovered = urls.Count(u => u.State == UrlState.Discovered),
            Queued = urls.Count(u => u.State == UrlState.Queued),
            Downloading = urls.Count(u => u.State == UrlState.Downloading),
            Completed = urls.Count(u => u.State == UrlState.Completed),
            Failed = urls.Count(u => u.State == UrlState.Failed),
            Skipped = urls.Count(u => u.IsSkipped),
            UniqueContentHashes = _contentHashCache.Count,
            UrlsByDomain = urls
                .GroupBy(u => u.Domain)
                .ToDictionary(g => g.Key, g => g.Count()),
            UrlsByDepth = urls
                .GroupBy(u => u.Depth)
                .ToDictionary(g => g.Key, g => g.Count())
        };

        logger.LogDebug("Statistics: Total={Total}, Completed={Completed}, Failed={Failed}, Queued={Queued}",
            statistics.TotalUrls, statistics.Completed, statistics.Failed, statistics.Queued);

        return Task.FromResult(statistics);
    }

    // Content Hash Deduplication
    public Task<bool> HasSeenContentAsync(string contentHash, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(contentHash))
        {
            return Task.FromResult(false);
        }

        var hasSeen = _contentHashCache.ContainsKey(contentHash);

        logger.LogDebug("HasSeenContent check for hash {Hash}: {Result}",
            contentHash[..8], hasSeen);

        return Task.FromResult(hasSeen);
    }

    public Task<string?> GetFirstUrlByContentHashAsync(string contentHash, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(contentHash))
        {
            return Task.FromResult<string?>(null);
        }

        _contentHashCache.TryGetValue(contentHash, out var firstUrl);

        logger.LogDebug("GetFirstUrlByContentHash for hash {Hash}: {Url}",
            contentHash[..8], firstUrl ?? "not found");

        return Task.FromResult(firstUrl);
    }

    public Task MarkContentAsSeenAsync(string contentHash, string sourceUrl, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(contentHash))
        {
            logger.LogWarning("Attempted to mark empty content hash as seen");
            return Task.CompletedTask;
        }

        // Сохраняем только первый URL, где встретили этот контент
        var added = _contentHashCache.TryAdd(contentHash, sourceUrl);

        if (added)
        {
            logger.LogDebug("Marked content hash {Hash} as seen (first URL: {Url})",
                contentHash[..8], sourceUrl);
        }
        else
        {
            logger.LogDebug("Content hash {Hash} already seen (first URL: {FirstUrl}, duplicate: {DuplicateUrl})",
                contentHash[..8], _contentHashCache[contentHash], sourceUrl);
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Нормализует URL для корректной дедупликации.
    /// </summary>
    private static string NormalizeUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return url.ToLowerInvariant();
        }

        // Убираем fragment (#section) и query params (?utm_source=...)
        var normalized = $"{uri.Scheme}://{uri.Host.ToLowerInvariant()}{uri.AbsolutePath}";

        // Убираем trailing slash (кроме корневого пути)
        if (normalized.EndsWith('/') && normalized.Length > uri.Scheme.Length + 4)
        {
            normalized = normalized.TrimEnd('/');
        }

        return normalized;
    }

    // Для отладки и мониторинга

    public int GetCacheSize() => _urlCache.Count;

    public void ClearCache()
    {
        _urlCache.Clear();
        _contentHashCache.Clear();
        logger.LogWarning("URL and content hash caches cleared!");
    }
}
