namespace SearchRobot.Core.ContentSeen;

/// <summary>
/// Сервис для отслеживания уже обработанных URL (дедупликация).
/// Предотвращает повторную загрузку одних и тех же страниц.
/// Хранит только URL строки без дополнительных метаданных.
/// </summary>
public interface IUrlSeenService
{
    // URL Deduplication (дедупликация по URL)

    /// <summary>
    /// Проверяет, был ли URL уже обработан.
    /// Проверка по normalized URL для корректной дедупликации.
    /// </summary>
    /// <param name="url">URL для проверки.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>True, если URL уже был обработан.</returns>
    Task<bool> HasSeenAsync(string url, CancellationToken cancellationToken = default);

    /// <summary>
    /// Помечает URL как обработанный.
    /// </summary>
    /// <param name="url">URL для добавления.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    Task MarkAsSeenAsync(string url, CancellationToken cancellationToken = default);

    /// <summary>
    /// Атомарно проверяет и помечает URL как обработанный.
    /// Используй этот метод вместо HasSeenAsync + MarkAsSeenAsync, чтобы избежать race condition.
    /// </summary>
    /// <param name="url">URL для проверки и пометки.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>True, если URL новый (не был seen до этого вызова). False, если уже был.</returns>
    Task<bool> TryMarkAsSeenAsync(string url, CancellationToken cancellationToken = default);

    // Content Hash Deduplication (дедупликация по контенту)

    /// <summary>
    /// Проверяет, был ли уже обработан контент с таким hash.
    /// </summary>
    /// <param name="contentHash">SHA256 hash контента.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>True, если контент с таким hash уже был обработан.</returns>
    Task<bool> HasSeenContentAsync(string contentHash, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получает первый URL, где был встречен контент с указанным hash.
    /// </summary>
    /// <param name="contentHash">SHA256 hash контента.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>URL или null, если контент не найден.</returns>
    Task<string?> GetFirstUrlByContentHashAsync(string contentHash, CancellationToken cancellationToken = default);

    /// <summary>
    /// Добавляет content hash в список обработанных.
    /// Сохраняет связь hash → первый URL, где встретили контент.
    /// </summary>
    /// <param name="sourceUrl">URL, где был найден этот контент.</param>
    /// <param name="contentHash">SHA256 hash контента.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    Task MarkContentAsSeenAsync(string sourceUrl, string contentHash, CancellationToken cancellationToken = default);
}
