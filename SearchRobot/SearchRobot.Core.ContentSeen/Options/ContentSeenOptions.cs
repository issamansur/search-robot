namespace SearchRobot.Core.ContentSeen.Options;

public class ContentSeenOptions
{
    public const string SectionName = "ContentSeen";

    /// <summary>
    /// Использовать Redis для хранения увиденных URL и хэшей контента.
    /// false = InMemory (по умолчанию, данные теряются при перезапуске),
    /// true  = Redis (данные сохраняются между перезапусками).
    /// </summary>
    public bool UseRedis { get; set; } = false;
}
