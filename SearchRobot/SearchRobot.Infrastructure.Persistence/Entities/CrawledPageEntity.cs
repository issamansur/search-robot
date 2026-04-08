namespace SearchRobot.Infrastructure.Persistence.Entities;

/// <summary>
/// EF Core-сущность для хранения проиндексированной страницы.
/// Соответствует таблице crawled_pages в PostgreSQL.
/// </summary>
public class CrawledPageEntity
{
    public Guid Id { get; set; }

    // Основной URL
    public string SourceUrl { get; set; } = string.Empty;
    public string? ReferrerUrl { get; set; }
    public string Domain { get; set; } = string.Empty;
    public string RootDomain { get; set; } = string.Empty;
    public string ContentHash { get; set; } = string.Empty;

    // Метаданные страницы
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? Keywords { get; set; }
    public string? Language { get; set; }
    public string? CanonicalUrl { get; set; }
    public string? Author { get; set; }
    public DateTime? PublishedDate { get; set; }

    // Open Graph
    public string? OgTitle { get; set; }
    public string? OgDescription { get; set; }
    public string? OgImage { get; set; }

    // Контент
    public string TextContent { get; set; } = string.Empty;
    public int WordCount { get; set; }
    public long ContentSize { get; set; }

    // Ссылки и изображения (jsonb)
    public List<string> Links { get; set; } = [];
    public List<string> ExternalLinks { get; set; } = [];
    public List<string> InternalLinks { get; set; } = [];
    public List<string> Images { get; set; } = [];

    // Хранилище
    public string? HtmlStorageKey { get; set; }

    // Служебное
    public DateTime CrawledAt { get; set; }
    public bool HasError { get; set; }
    public string? ErrorMessage { get; set; }
}
