namespace SearchRobot.Application;

/// <summary>
/// Настройки веб-краулера.
/// </summary>
public class WebCrawlerOptions
{
    /// <summary>
    /// Начальные URL для старта краулинга (Seed URLs).
    /// </summary>
    public string[] SeedUrls { get; set; } = Array.Empty<string>();

    /// <summary>
    /// Максимальное количество параллельных воркеров (потоков краулинга).
    /// По умолчанию 5.
    /// </summary>
    public int MaxConcurrentWorkers { get; set; } = 5;

    /// <summary>
    /// Максимальное количество параллельных парсеров.
    /// По умолчанию 3.
    /// </summary>
    public int MaxConcurrentParsers { get; set; } = 3;

    /// <summary>
    /// Домены, которые нужно исключить из краулинга.
    /// </summary>
    public HashSet<string> ExcludedDomains { get; set; } = new();

    /// <summary>
    /// Разрешенные схемы URL (http, https).
    /// </summary>
    public HashSet<string> AllowedSchemes { get; set; } = new() { "http", "https" };

    /// <summary>
    /// Максимальная глубина краулинга от seed URLs.
    /// 0 = без ограничений.
    /// </summary>
    public int MaxDepth { get; set; } = 0;
}
