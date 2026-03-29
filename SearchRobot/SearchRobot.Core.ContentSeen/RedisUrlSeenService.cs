using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace SearchRobot.Core.ContentSeen;

/// <summary>
/// Redis-реализация IUrlSeenService.
/// Хранит увиденные URL и хэши контента в Redis, данные сохраняются между перезапусками.
///
/// Структура ключей:
///   seen:urls           — Redis SET со всеми нормализованными URL
///   seen:content_hashes — Redis HASH { contentHash → первый URL }
/// </summary>
public class RedisUrlSeenService(
    IConnectionMultiplexer redis,
    ILogger<RedisUrlSeenService> logger) : IUrlSeenService
{
    private readonly IDatabase _db = redis.GetDatabase();

    private const string SeenUrlsKey = "seen:urls";
    private const string ContentHashesKey = "seen:content_hashes";

    // URL Deduplication

    public async Task<bool> HasSeenAsync(string url, CancellationToken cancellationToken = default)
    {
        var normalized = NormalizeUrl(url);
        var hasSeen = await _db.SetContainsAsync(SeenUrlsKey, normalized);

        logger.LogDebug("HasSeen check for {Url} (normalized: {NormalizedUrl}): {Result}",
            url, normalized, hasSeen);

        return hasSeen;
    }

    public async Task MarkAsSeenAsync(string url, CancellationToken cancellationToken = default)
    {
        var normalized = NormalizeUrl(url);
        var added = await _db.SetAddAsync(SeenUrlsKey, normalized);

        if (added)
            logger.LogDebug("Marked URL as seen: {Url} (normalized: {NormalizedUrl})", url, normalized);
        else
            logger.LogDebug("URL already seen: {Url}", url);
    }

    public async Task<bool> TryMarkAsSeenAsync(string url, CancellationToken cancellationToken = default)
    {
        var normalized = NormalizeUrl(url);

        // SADD атомарно: возвращает 1 если добавили (новый), 0 если уже был
        var added = await _db.SetAddAsync(SeenUrlsKey, normalized);

        if (added)
            logger.LogDebug("TryMarkAsSeen: new URL {Url} (normalized: {NormalizedUrl})", url, normalized);
        else
            logger.LogDebug("TryMarkAsSeen: already seen {Url}", url);

        return added;
    }

    // Content Hash Deduplication

    public async Task<bool> HasSeenContentAsync(string contentHash, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(contentHash))
            return false;

        var hasSeen = await _db.HashExistsAsync(ContentHashesKey, contentHash);

        logger.LogDebug("HasSeenContent check for hash {Hash}: {Result}",
            contentHash[..8], hasSeen);

        return hasSeen;
    }

    public async Task<string?> GetFirstUrlByContentHashAsync(string contentHash, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(contentHash))
            return null;

        var value = await _db.HashGetAsync(ContentHashesKey, contentHash);
        var url = value.HasValue ? value.ToString() : null;

        logger.LogDebug("GetFirstUrlByContentHash for hash {Hash}: {Url}",
            contentHash[..8], url ?? "not found");

        return url;
    }

    public async Task MarkContentAsSeenAsync(string sourceUrl, string contentHash, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(contentHash))
        {
            logger.LogWarning("Attempted to mark empty content hash as seen");
            return;
        }

        // When.NotExists — сохраняем только первый URL, где встретили этот контент
        var added = await _db.HashSetAsync(ContentHashesKey, contentHash, sourceUrl, When.NotExists);

        if (added)
        {
            logger.LogDebug("Marked content hash {Hash} as seen (first URL: {Url})", contentHash, sourceUrl);
        }
        else
        {
            var firstUrl = await _db.HashGetAsync(ContentHashesKey, contentHash);
            logger.LogDebug("Content hash {Hash} already seen (first URL: {FirstUrl}, duplicate: {DuplicateUrl})",
                contentHash[..8], firstUrl, sourceUrl);
        }
    }

    // Private helpers

    private static string NormalizeUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return url.ToLowerInvariant();

        var normalized = $"{uri.Scheme}://{uri.Host.ToLowerInvariant()}{uri.AbsolutePath}";

        if (normalized.EndsWith('/') && normalized.Length > uri.Scheme.Length + 4)
            normalized = normalized.TrimEnd('/');

        return normalized;
    }
}
