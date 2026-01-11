namespace SearchRobot.Domain.Enums;

/// <summary>
/// Состояние URL в процессе crawling.
/// </summary>
public enum UrlState
{
    Undefined = 0,

    // Crawling pipeline states
    Discovered = 1,         // Нашли URL, но еще не добавили в очередь
    Queued = 2,             // В очереди ScanFrontier (Priority/Politeness)
    Downloading = 3,        // Загружается HTML Downloader'ом
    Downloaded = 4,         // HTML загружен, но еще не проанализирован
    Analyzed = 5,           // Контент проанализирован ContentAnalyzer'ом
    Completed = 6,          // Полностью обработан и сохранен

    // Error states
    Failed = 10,            // Ошибка при загрузке/обработке
    SkippedRobotsTxt = 11,  // Robots.txt запретил crawling
    SkippedDuplicate = 12,  // URL дубликат (уже видели этот URL)
    SkippedContentDupe = 13,// Контент дубликат (hash совпадает)

    // Cancelled states
    CancelledByUser = 20,   // Отменено пользователем
    CancelledBySystem = 21, // Отменено системой (превышен depth, timeout и т.д.)
}