namespace SearchRobot.Application.Services.HtmlDownloader;

/// <summary>
/// Опции для загрузки HTML страниц.
/// </summary>
public class DownloadOptions
{
    /// <summary>
    /// User-Agent для HTTP запросов.
    /// По умолчанию: SearchRobot/1.0
    /// </summary>
    public string UserAgent { get; set; } = "SearchRobot/1.0 (test)?";

    /// <summary>
    /// Максимальное время ожидания запроса.
    /// По умолчанию: 30 секунд.
    /// </summary>
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Максимальный размер контента для загрузки (в байтах).
    /// По умолчанию: 10 МБ.
    /// </summary>
    public long MaxContentSize { get; set; } = 10 * 1024 * 1024; // 10 MB

    /// <summary>
    /// Следовать ли автоматически за редиректами.
    /// По умолчанию: true.
    /// </summary>
    public bool FollowRedirects { get; set; } = true;

    /// <summary>
    /// Максимальное количество редиректов.
    /// По умолчанию: 5.
    /// </summary>
    public int MaxRedirects { get; set; } = 5;

    /// <summary>
    /// Проверять ли robots.txt перед загрузкой.
    /// По умолчанию: true.
    /// </summary>
    public bool RespectRobotsTxt { get; set; } = true;

    /// <summary>
    /// Accept заголовок.
    /// По умолчанию: text/html,application/xhtml+xml.
    /// </summary>
    public string AcceptHeader { get; set; } = "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8";

    /// <summary>
    /// Accept-Language заголовок.
    /// По умолчанию: en-US,en;q=0.9.
    /// </summary>
    public string AcceptLanguage { get; set; } = "en-US,en;q=0.9";

    /// <summary>
    /// Дополнительные HTTP заголовки.
    /// </summary>
    public Dictionary<string, string> CustomHeaders { get; set; } = new();

    /// <summary>
    /// Настройки по умолчанию.
    /// </summary>
    public static DownloadOptions Default => new();
}
