using SearchRobot.Domain.Entities;
using SearchRobot.Domain.Enums;

namespace SearchRobot.Application.Services.UrlSeen;

/// <summary>
/// Сервис для отслеживания уже обработанных URL (дедупликация).
/// Предотвращает повторную загрузку одних и тех же страниц.
/// </summary>
public interface IUrlSeenService
{
    /// <summary>
    /// Проверяет, был ли URL уже обработан.
    /// Проверка по normalized URL для корректной дедупликации.
    /// </summary>
    /// <param name="url">URL для проверки.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>True, если URL уже был обработан.</returns>
    Task<bool> HasSeenAsync(string url, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получает информацию о URL (статус, количество попыток и т.д.).
    /// </summary>
    /// <param name="url">URL для получения информации.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>UrlObject или null, если URL не найден.</returns>
    Task<UrlObject?> GetUrlInfoAsync(string url, CancellationToken cancellationToken = default);

    /// <summary>
    /// Добавляет URL в список обработанных с указанным состоянием.
    /// </summary>
    /// <param name="urlObject">Объект URL с метаданными.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    Task AddOrUpdateAsync(UrlObject urlObject, CancellationToken cancellationToken = default);

    /// <summary>
    /// Обновляет состояние существующего URL.
    /// </summary>
    /// <param name="url">URL для обновления.</param>
    /// <param name="state">Новое состояние.</param>
    /// <param name="errorMessage">Сообщение об ошибке (опционально).</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    Task UpdateStateAsync(string url, UrlState state, string? errorMessage = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получает список URL, которые можно повторно обработать (retry).
    /// </summary>
    /// <param name="maxAttempts">Максимальное количество попыток.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Список URL для повторной обработки.</returns>
    Task<List<UrlObject>> GetUrlsForRetryAsync(int maxAttempts = 3, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получает статистику по URL.
    /// </summary>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Статистика (всего, обработано, ошибок, в очереди).</returns>
    Task<UrlStatistics> GetStatisticsAsync(CancellationToken cancellationToken = default);

    // Content Hash Deduplication (проверка дубликатов по контенту)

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
    /// <param name="contentHash">SHA256 hash контента.</param>
    /// <param name="sourceUrl">URL, где был найден этот контент.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    Task MarkContentAsSeenAsync(string contentHash, string sourceUrl, CancellationToken cancellationToken = default);
}

/// <summary>
/// Статистика по обработанным URL.
/// </summary>
public class UrlStatistics
{
    public int TotalUrls { get; init; }
    public int Discovered { get; init; }
    public int Queued { get; init; }
    public int Downloading { get; init; }
    public int Completed { get; init; }
    public int Failed { get; init; }
    public int Skipped { get; init; }
    public int UniqueContentHashes { get; init; }  // Количество уникальных hash контента
    public Dictionary<string, int> UrlsByDomain { get; init; } = new();
    public Dictionary<int, int> UrlsByDepth { get; init; } = new();
}
