namespace SearchRobot.Application.Services.ContentAnalyzer;

/// <summary>
/// Интерфейс для анализа HTML контента.
/// Извлекает ссылки, метаданные и текстовый контент из HTML страниц.
/// </summary>
public interface IContentAnalyzer
{
    /// <summary>
    /// Анализирует HTML контент и извлекает ссылки, метаданные, текст.
    /// </summary>
    /// <param name="html">HTML контент для анализа.</param>
    /// <param name="sourceUrl">URL страницы (для нормализации относительных ссылок).</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Результат анализа с извлеченными данными.</returns>
    Task<AnalysisResult> AnalyzeAsync(string html, string sourceUrl, CancellationToken cancellationToken = default);
}
