namespace SearchRobot.Infrastructure.Storage;

/// <summary>
/// Хранилище сырого HTML контента страниц.
/// Сохраняет HTML в объектное хранилище (S3/MinIO).
/// </summary>
public interface IHtmlStorage
{
    /// <summary>
    /// Сохраняет HTML контент страницы.
    /// </summary>
    /// <param name="url">URL страницы (используется для формирования ключа).</param>
    /// <param name="html">Сырой HTML контент.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Ключ объекта в хранилище.</returns>
    Task<string> SaveAsync(string url, string html, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получает HTML контент по ключу.
    /// </summary>
    /// <param name="key">Ключ объекта.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>HTML контент или null если не найден.</returns>
    Task<string?> GetAsync(string key, CancellationToken cancellationToken = default);
}
