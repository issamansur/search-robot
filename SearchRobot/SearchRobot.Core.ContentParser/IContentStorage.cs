namespace SearchRobot.Core.ContentParser;

/// <summary>
/// Хранилище проиндексированного контента.
/// Сохраняет результаты анализа страниц в постоянное хранилище (БД).
/// </summary>
public interface IContentStorage
{
    /// <summary>
    /// Сохраняет результат анализа страницы.
    /// Если запись с таким URL уже существует — обновляет её (upsert).
    /// </summary>
    Task SaveAsync(string sourceUrl, string? referrerUrl, AnalysisResult result, string? htmlStorageKey = null, CancellationToken cancellationToken = default);
}
