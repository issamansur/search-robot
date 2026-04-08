using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace SearchRobot.Core.HtmlDownloader;

/// <summary>
/// Сервис для работы с robots.txt.
/// Кэширует robots.txt для доменов и проверяет, разрешен ли URL для crawling.
/// </summary>
public class RobotsTxtService(
    IHttpClientFactory httpClientFactory,
    ILogger<RobotsTxtService> logger)
{
    // Кэш robots.txt: domain -> RobotsTxtRules
    private readonly ConcurrentDictionary<string, RobotsTxtRules> _cache = new();

    // Время жизни кэша для robots.txt (24 часа)
    private static readonly TimeSpan CacheExpiration = TimeSpan.FromHours(24);

    /// <summary>
    /// Проверяет, разрешен ли URL для указанного User-Agent согласно robots.txt.
    /// </summary>
    public async Task<bool> IsAllowedAsync(string url, string userAgent, CancellationToken cancellationToken = default)
    {
        try
        {
            var uri = new Uri(url);
            var domain = $"{uri.Scheme}://{uri.Host}";

            // Получаем правила robots.txt для домена (из кэша или загружаем)
            var rules = await GetRobotsTxtRulesAsync(domain, userAgent, cancellationToken);

            // Проверяем, разрешен ли путь
            return rules.IsAllowed(uri.PathAndQuery);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to check robots.txt for URL: {Url}. Allowing by default.", url);
            return true; // По умолчанию разрешаем, если не смогли проверить
        }
    }

    /// <summary>
    /// Получает правила robots.txt для домена (из кэша или загружает).
    /// </summary>
    private async Task<RobotsTxtRules> GetRobotsTxtRulesAsync(string domain, string userAgent, CancellationToken cancellationToken)
    {
        var cacheKey = $"{domain}:{userAgent}";

        // Проверяем кэш
        if (_cache.TryGetValue(cacheKey, out var cachedRules) && !cachedRules.IsExpired())
        {
            return cachedRules;
        }

        // Загружаем robots.txt
        var robotsTxtUrl = $"{domain}/robots.txt";
        logger.LogDebug("Fetching robots.txt from: {Url}", robotsTxtUrl);

        try
        {
            var client = httpClientFactory.CreateClient("RobotsTxt");
            var response = await client.GetAsync(robotsTxtUrl, cancellationToken);

            // Получаем финальный URL после редиректов (wikipedia.org → en.wikipedia.org)
            var finalUri = response.RequestMessage?.RequestUri;
            var finalDomain = finalUri != null ? $"{finalUri.Scheme}://{finalUri.Host}" : domain;

            // Логируем редирект, если домен изменился
            if (finalDomain != domain)
            {
                logger.LogDebug("Robots.txt redirected: {OriginalDomain} → {FinalDomain}", domain, finalDomain);
            }

            string content;
            if (response.IsSuccessStatusCode)
            {
                content = await response.Content.ReadAsStringAsync(cancellationToken);
                logger.LogDebug("Successfully fetched robots.txt from {FinalDomain}", finalDomain);
            }
            else
            {
                logger.LogDebug("No robots.txt found for {FinalDomain} (status: {StatusCode}). Allowing all.", finalDomain, response.StatusCode);
                content = string.Empty; // Нет robots.txt - разрешаем все
            }

            var rules = RobotsTxtRules.Parse(content, userAgent);

            // ВАЖНО: Кэшируем по финальному домену (после редиректов)!
            var finalCacheKey = $"{finalDomain}:{userAgent}";
            _cache[finalCacheKey] = rules;

            return rules;
        }
        catch (Exception ex)
        {
            logger.LogWarning("Failed to fetch robots.txt from {Domain}: {Error}. Allowing all by default.", domain, ex.Message);
            var rules = RobotsTxtRules.AllowAll();
            _cache[cacheKey] = rules;
            return rules;
        }
    }
}

/// <summary>
/// Правила robots.txt для конкретного User-Agent.
/// </summary>
public class RobotsTxtRules
{
    private readonly List<string> _disallowedPatterns = new();
    private readonly List<string> _allowedPatterns = new();
    private readonly DateTime _cachedAt = DateTime.UtcNow;

    public bool IsExpired() => DateTime.UtcNow - _cachedAt > TimeSpan.FromHours(24);

    /// <summary>
    /// Проверяет, разрешен ли путь.
    /// </summary>
    public bool IsAllowed(string path)
    {
        // Сначала проверяем явные Allow правила
        foreach (var pattern in _allowedPatterns)
        {
            if (PathMatches(path, pattern))
                return true;
        }

        // Затем проверяем Disallow правила
        foreach (var pattern in _disallowedPatterns)
        {
            if (PathMatches(path, pattern))
                return false;
        }

        // По умолчанию разрешаем
        return true;
    }

    /// <summary>
    /// Проверяет, соответствует ли путь паттерну robots.txt.
    /// </summary>
    private bool PathMatches(string path, string pattern)
    {
        if (string.IsNullOrEmpty(pattern))
            return false;

        // Простая проверка префикса (можно усложнить для поддержки wildcards)
        if (pattern.EndsWith("*"))
        {
            var prefix = pattern.TrimEnd('*');
            return path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
        }

        return path.StartsWith(pattern, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Парсит robots.txt контент для указанного User-Agent.
    /// Сначала ищет конкретную секцию для User-Agent, если не находит - использует User-agent: *.
    /// </summary>
    public static RobotsTxtRules Parse(string content, string userAgent)
    {
        var rules = new RobotsTxtRules();

        if (string.IsNullOrWhiteSpace(content))
            return rules; // Пустой robots.txt - разрешаем все

        var lines = content.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        // Шаг 1: Пытаемся найти конкретную секцию для нашего User-Agent
        var specificRules = ParseForSpecificUserAgent(lines, userAgent);
        if (specificRules._disallowedPatterns.Count > 0 || specificRules._allowedPatterns.Count > 0)
        {
            return specificRules; // Нашли конкретную секцию - используем только её
        }

        // Шаг 2: Если конкретной секции нет, используем User-agent: *
        return ParseForSpecificUserAgent(lines, "*");
    }

    private static RobotsTxtRules ParseForSpecificUserAgent(string[] lines, string targetUserAgent)
    {
        var rules = new RobotsTxtRules();
        bool inRelevantSection = false;

        foreach (var line in lines)
        {
            var trimmedLine = line.Trim();

            // Пропускаем комментарии и пустые строки
            if (trimmedLine.StartsWith("#") || string.IsNullOrWhiteSpace(trimmedLine))
                continue;

            // User-agent directive начинает новую секцию
            if (trimmedLine.StartsWith("User-agent:", StringComparison.OrdinalIgnoreCase))
            {
                var agent = trimmedLine.Substring("User-agent:".Length).Trim();
                inRelevantSection = agent.Equals(targetUserAgent, StringComparison.OrdinalIgnoreCase);
            }
            else if (inRelevantSection)
            {
                // Disallow directive
                if (trimmedLine.StartsWith("Disallow:", StringComparison.OrdinalIgnoreCase))
                {
                    var path = trimmedLine.Substring("Disallow:".Length).Trim();
                    if (!string.IsNullOrEmpty(path))
                        rules._disallowedPatterns.Add(path);
                }
                // Allow directive
                else if (trimmedLine.StartsWith("Allow:", StringComparison.OrdinalIgnoreCase))
                {
                    var path = trimmedLine.Substring("Allow:".Length).Trim();
                    if (!string.IsNullOrEmpty(path))
                        rules._allowedPatterns.Add(path);
                }
            }
        }

        return rules;
    }

    /// <summary>
    /// Создает правила, разрешающие все URL.
    /// </summary>
    public static RobotsTxtRules AllowAll() => new();
}
