namespace SearchRobot.Application.Services.ContentAnalyzer;

/// <summary>
/// Результат анализа HTML страницы.
/// </summary>
public class AnalysisResult
{
    /// <summary>
    /// URL страницы, которая была проанализирована.
    /// </summary>
    public string SourceUrl { get; init; } = string.Empty;

    /// <summary>
    /// Метаданные страницы (title, description, keywords и т.д.).
    /// </summary>
    public PageMetadata Metadata { get; init; } = new();

    /// <summary>
    /// Извлеченные ссылки (абсолютные URL).
    /// </summary>
    public List<string> Links { get; init; } = new();

    /// <summary>
    /// Текстовый контент страницы (без HTML тегов).
    /// </summary>
    public string TextContent { get; init; } = string.Empty;

    /// <summary>
    /// SHA256 хэш текстового контента для дедупликации.
    /// Используется для обнаружения одинакового контента по разным URL.
    /// </summary>
    public string ContentHash { get; init; } = string.Empty;

    /// <summary>
    /// Количество слов в тексте.
    /// </summary>
    public int WordCount { get; init; }

    /// <summary>
    /// Размер HTML контента (в байтах).
    /// </summary>
    public long ContentSize { get; init; }

    /// <summary>
    /// Внешние ссылки (ссылки на другие домены).
    /// </summary>
    public List<string> ExternalLinks { get; init; } = new();

    /// <summary>
    /// Внутренние ссылки (ссылки на тот же домен).
    /// </summary>
    public List<string> InternalLinks { get; init; } = new();

    /// <summary>
    /// Изображения на странице.
    /// </summary>
    public List<string> Images { get; init; } = new();

    /// <summary>
    /// Время анализа.
    /// </summary>
    public TimeSpan AnalysisDuration { get; init; }

    /// <summary>
    /// Была ли ошибка при анализе.
    /// </summary>
    public bool HasError { get; init; }

    /// <summary>
    /// Сообщение об ошибке (если есть).
    /// </summary>
    public string? ErrorMessage { get; init; }
}
