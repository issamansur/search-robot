namespace SearchRobot.Core.ContentSeen.Options;

public class RedisOptions
{
    public const string SectionName = "Redis";

    /// <summary>
    /// Строка подключения к Redis.
    /// Примеры: "localhost:6379", "redis:6379,password=secret,ssl=false"
    /// </summary>
    public string ConnectionString { get; set; } = "localhost:6379";
}
