namespace SearchRobot.Infrastructure.Persistence.Options;

public class PersistenceOptions
{
    public const string SectionName = "ConnectionStrings";
    public const string ConnectionStringKey = "CrawlerDb";

    /// <summary>
    /// Connection string к PostgreSQL.
    /// Пример: "Host=localhost;Port=5432;Database=search_robot;Username=postgres;Password=postgres"
    /// </summary>
    public string CrawlerDb { get; set; } =
        "Host=localhost;Port=5432;Database=search_robot;Username=postgres;Password=postgres";
}
