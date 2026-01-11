namespace SearchRobot.Application.Services.ContentAnalyzer;

/// <summary>
/// Метаданные HTML страницы.
/// </summary>
public class PageMetadata
{
    /// <summary>
    /// Заголовок страницы (title tag).
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// Описание страницы (meta description).
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Ключевые слова (meta keywords).
    /// </summary>
    public string? Keywords { get; init; }

    /// <summary>
    /// Язык страницы (lang attribute или meta).
    /// </summary>
    public string? Language { get; init; }

    /// <summary>
    /// Canonical URL (если указан).
    /// </summary>
    public string? CanonicalUrl { get; init; }

    /// <summary>
    /// Автор страницы (meta author).
    /// </summary>
    public string? Author { get; init; }

    /// <summary>
    /// Дата публикации (meta article:published_time или другие).
    /// </summary>
    public DateTime? PublishedDate { get; init; }

    /// <summary>
    /// Open Graph заголовок.
    /// </summary>
    public string? OgTitle { get; init; }

    /// <summary>
    /// Open Graph описание.
    /// </summary>
    public string? OgDescription { get; init; }

    /// <summary>
    /// Open Graph изображение.
    /// </summary>
    public string? OgImage { get; init; }
}
