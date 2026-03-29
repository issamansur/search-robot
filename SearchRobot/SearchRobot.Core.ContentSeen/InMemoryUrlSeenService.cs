using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace SearchRobot.Core.ContentSeen;

/// <summary>
/// In-memory реализация UrlSeenService для прототипирования и тестирования.
/// Хранит только URL строки без дополнительных метаданных.
/// ВНИМАНИЕ: При перезапуске приложения все данные теряются!
/// Для продакшна использовать Redis или базу данных.
/// </summary>
public class InMemoryUrlSeenService(ILogger<InMemoryUrlSeenService> logger) : IUrlSeenService
{
    private readonly Lock _urlsLock = new();
    private readonly HashSet<string> _seenUrls = new(StringComparer.OrdinalIgnoreCase);

    private readonly ConcurrentDictionary<string, string> _contentHashCache = new(StringComparer.OrdinalIgnoreCase);

    // URL Deduplication

    public Task<bool> HasSeenAsync(string url, CancellationToken cancellationToken = default)
    {
        var normalizedUrl = NormalizeUrl(url);

        bool hasSeen;
        lock (_urlsLock)
        {
            hasSeen = _seenUrls.Contains(normalizedUrl);
        }

        logger.LogDebug("HasSeen check for {Url} (normalized: {NormalizedUrl}): {Result}",
            url, normalizedUrl, hasSeen);

        return Task.FromResult(hasSeen);
    }

    public Task MarkAsSeenAsync(string url, CancellationToken cancellationToken = default)
    {
        var normalizedUrl = NormalizeUrl(url);

        bool added;
        lock (_urlsLock)
        {
            added = _seenUrls.Add(normalizedUrl);
        }

        if (added)
        {
            logger.LogDebug("Marked URL as seen: {Url} (normalized: {NormalizedUrl})", url, normalizedUrl);
        }
        else
        {
            logger.LogDebug("URL already seen: {Url}", url);
        }

        return Task.CompletedTask;
    }

    public Task<bool> TryMarkAsSeenAsync(string url, CancellationToken cancellationToken = default)
    {
        var normalizedUrl = NormalizeUrl(url);

        bool added;
        lock (_urlsLock)
        {
            added = _seenUrls.Add(normalizedUrl);
        }

        if (added)
            logger.LogDebug("TryMarkAsSeen: new URL {Url} (normalized: {NormalizedUrl})", url, normalizedUrl);
        else
            logger.LogDebug("TryMarkAsSeen: already seen {Url}", url);

        return Task.FromResult(added);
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

    public Task MarkContentAsSeenAsync(string sourceUrl, string contentHash, CancellationToken cancellationToken = default)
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
            logger.LogDebug("Marked content hash {Hash} as seen (first URL: {Url})", contentHash, sourceUrl);
        }
        else
        {
            logger.LogDebug("Content hash {Hash} already seen (first URL: {FirstUrl}, duplicate: {DuplicateUrl})",
                contentHash[..8], _contentHashCache[contentHash], sourceUrl);
        }

        return Task.CompletedTask;
    }

    // Private helpers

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

    public int GetSeenUrlsCount()
    {
        lock (_urlsLock)
        {
            return _seenUrls.Count;
        }
    }

    public int GetContentHashesCount() => _contentHashCache.Count;

    public void ClearCache()
    {
        lock (_urlsLock)
        {
            _seenUrls.Clear();
        }
        _contentHashCache.Clear();
        logger.LogWarning("URL and content hash caches cleared!");
    }
}
