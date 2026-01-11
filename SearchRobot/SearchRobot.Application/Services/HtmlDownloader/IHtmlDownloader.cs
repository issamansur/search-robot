namespace SearchRobot.Application.Services.HtmlDownloader;

/// <summary>
/// Интерфейс для загрузки HTML страниц.
/// </summary>
public interface IHtmlDownloader
{
    /// <summary>
    /// Загружает HTML контент по указанному URL.
    /// </summary>
    /// <param name="url">URL для загрузки.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Результат загрузки.</returns>
    Task<DownloadResult> DownloadAsync(string url, CancellationToken cancellationToken = default);

    /// <summary>
    /// Загружает HTML контент по указанному URL с кастомными опциями.
    /// </summary>
    /// <param name="url">URL для загрузки.</param>
    /// <param name="options">Опции загрузки.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Результат загрузки.</returns>
    Task<DownloadResult> DownloadAsync(string url, DownloadOptions options, CancellationToken cancellationToken = default);
}
