using SearchRobot.Core.Common.Enums;

namespace SearchRobot.Core.Common.Entities;

/// <summary>
/// Представляет URL в процессе crawling с метаданными и состоянием.
/// </summary>
public sealed class UrlObject
{
    // Основная информация
    public string Url { get; init; } = string.Empty;
    public string NormalizedUrl { get; init; } = string.Empty;
    public string Domain { get; init; } = string.Empty;

    // Состояние и приоритет
    public UrlState State { get; private set; }
    public int Priority { get; init; }
    public int Depth { get; init; }

    // Метаданные отслеживания
    public DateTime DiscoveredAt { get; init; }
    public string? ParentUrl { get; init; }

    // Retry логика
    public int AttemptCount { get; private set; }
    public DateTime? LastAttemptAt { get; private set; }
    public string? ErrorMessage { get; private set; }

    // Результаты загрузки (после HTML Downloader)
    public string? ContentHash { get; private set; }
    public int? HttpStatusCode { get; private set; }
    public DateTime? DownloadedAt { get; private set; }
    public long? ContentSize { get; private set; }

    // For EF Core
    private UrlObject()
    {
    }

    /// <summary>
    /// Создает новый UrlObject с минимальными параметрами.
    /// </summary>
    public UrlObject(string url, int depth = 0, int priority = 1, string? parentUrl = null)
    {
        Url = url;
        NormalizedUrl = NormalizeUrl(url);
        Domain = ExtractDomain(url);
        Depth = depth;
        Priority = priority;
        ParentUrl = parentUrl;
        State = UrlState.Discovered;
        DiscoveredAt = DateTime.UtcNow;
        AttemptCount = 0;
    }

    // Методы для обновления состояния

    public void MarkAsQueued()
    {
        State = UrlState.Queued;
    }

    public void MarkAsDownloading()
    {
        State = UrlState.Downloading;
        IncrementAttempt();
    }

    public void MarkAsDownloaded(int httpStatusCode, long contentSize, string? contentHash = null)
    {
        State = UrlState.Downloaded;
        HttpStatusCode = httpStatusCode;
        ContentSize = contentSize;
        ContentHash = contentHash;
        DownloadedAt = DateTime.UtcNow;
        ErrorMessage = null;
    }

    public void MarkAsAnalyzed()
    {
        State = UrlState.Analyzed;
    }

    public void MarkAsCompleted()
    {
        State = UrlState.Completed;
    }

    public void MarkAsFailed(string errorMessage)
    {
        State = UrlState.Failed;
        ErrorMessage = errorMessage;
    }

    public void MarkAsSkipped(UrlState skipReason)
    {
        if (skipReason is not (UrlState.SkippedRobotsTxt or UrlState.SkippedDuplicate or UrlState.SkippedContentDupe))
        {
            throw new ArgumentException($"Invalid skip reason: {skipReason}. Must be one of Skip* states.", nameof(skipReason));
        }

        State = skipReason;
    }

    public void MarkAsCancelled(bool byUser = false)
    {
        State = byUser ? UrlState.CancelledByUser : UrlState.CancelledBySystem;
    }

    public void IncrementAttempt()
    {
        AttemptCount++;
        LastAttemptAt = DateTime.UtcNow;
    }

    public void UpdateContentHash(string contentHash)
    {
        ContentHash = contentHash;
    }

    // Вспомогательные методы для нормализации

    /// <summary>
    /// Нормализует URL (lowercase, удаляет query params, trailing slash).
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

    /// <summary>
    /// Извлекает домен из URL.
    /// </summary>
    private static string ExtractDomain(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return string.Empty;
        }

        return uri.Host.ToLowerInvariant();
    }

    // Свойства для проверки состояния

    public bool IsProcessing => State is UrlState.Queued or UrlState.Downloading or UrlState.Downloaded or UrlState.Analyzed;
    public bool IsCompleted => State == UrlState.Completed;
    public bool IsFailed => State == UrlState.Failed;
    public bool IsSkipped => State is UrlState.SkippedRobotsTxt or UrlState.SkippedDuplicate or UrlState.SkippedContentDupe;
    public bool IsCancelled => State is UrlState.CancelledByUser or UrlState.CancelledBySystem;
    public bool CanRetry => IsFailed && AttemptCount < 3; // Максимум 3 попытки
}