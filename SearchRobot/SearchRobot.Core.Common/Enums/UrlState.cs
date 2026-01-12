namespace SearchRobot.Core.Common.Enums;

/// <summary>
/// Состояние URL в процессе crawling.
/// Представляет жизненный цикл URL от момента обнаружения до завершения обработки или отклонения.
/// </summary>
public enum UrlState
{
    /// <summary>
    /// For EF.
    /// </summary>
    Undefined = 0,

    // Crawling pipeline states

    /// <summary>
    /// URL обнаружен, но еще не добавлен в очередь обработки.
    /// Начальное состояние после извлечения URL из HTML или добавления пользователем.
    /// </summary>
    Discovered = 1,

    /// <summary>
    /// URL находится в очереди ScanFrontier (Priority/Politeness).
    /// Ожидает обработки в зависимости от приоритета и politeness правил.
    /// </summary>
    Queued = 2,

    /// <summary>
    /// HTML загружается через HTML Downloader.
    /// Активное состояние во время HTTP запроса к целевому серверу.
    /// </summary>
    Downloading = 3,

    /// <summary>
    /// HTML успешно загружен, но еще не проанализирован.
    /// Контент получен и готов к парсингу и извлечению ссылок.
    /// </summary>
    Downloaded = 4,

    /// <summary>
    /// Контент проанализирован через ContentAnalyzer.
    /// Ссылки извлечены, метаданные сохранены, контент готов к индексации.
    /// </summary>
    Analyzed = 5,

    /// <summary>
    /// URL полностью обработан и сохранен.
    /// Конечное успешное состояние после завершения всего пайплайна.
    /// </summary>
    Completed = 6,

    // Error states

    /// <summary>
    /// Произошла ошибка при загрузке или обработке URL.
    /// Может быть повторно обработан (retry) в зависимости от количества попыток.
    /// </summary>
    Failed = 10,

    /// <summary>
    /// Robots.txt запретил crawling данного URL.
    /// URL пропущен в соответствии с правилами robots.txt целевого сайта.
    /// </summary>
    SkippedRobotsTxt = 11,

    /// <summary>
    /// URL является дубликатом (уже видели этот URL ранее).
    /// Нормализованный URL уже существует в базе обработанных URL.
    /// </summary>
    SkippedDuplicate = 12,

    /// <summary>
    /// Контент является дубликатом (content hash совпадает с ранее обработанным).
    /// Страница имеет идентичное содержимое с другим URL (например, зеркало).
    /// </summary>
    SkippedContentDupe = 13,

    // Cancelled states

    /// <summary>
    /// Обработка отменена пользователем.
    /// Явная отмена через API или интерфейс управления.
    /// </summary>
    CancelledByUser = 20,

    /// <summary>
    /// Обработка отменена системой автоматически.
    /// Причины: превышена глубина crawling, таймаут, лимиты ресурсов и т.д.
    /// </summary>
    CancelledBySystem = 21,
}