using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Nager.PublicSuffix;
using SearchRobot.Core.ContentParser;
using SearchRobot.Infrastructure.Persistence.Entities;

namespace SearchRobot.Infrastructure.Persistence.Repositories;

/// <summary>
/// PostgreSQL-реализация IContentStorage через EF Core.
/// Использует upsert по SourceUrl — если страница уже есть, обновляет её.
/// </summary>
public class PostgresContentStorage(
    IDbContextFactory<CrawlerDbContext> dbContextFactory,
    DomainParser domainParser,
    ILogger<PostgresContentStorage> logger) : IContentStorage
{
    public async Task SaveAsync(string sourceUrl, string? referrerUrl, AnalysisResult result, string? htmlStorageKey = null, CancellationToken cancellationToken = default)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var existing = await db.CrawledPages
            .FirstOrDefaultAsync(p => p.SourceUrl == sourceUrl, cancellationToken);

        if (existing is null)
        {
            var entity = MapToEntity(sourceUrl, referrerUrl, result, htmlStorageKey);
            await db.CrawledPages.AddAsync(entity, cancellationToken);
            logger.LogDebug("Inserting crawled page: {Url}", sourceUrl);
        }
        else
        {
            UpdateEntity(existing, result, htmlStorageKey);
            logger.LogDebug("Updating crawled page: {Url}", sourceUrl);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    // Mapping

    private CrawledPageEntity MapToEntity(string sourceUrl, string? referrerUrl, AnalysisResult result, string? htmlStorageKey = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            SourceUrl = sourceUrl,
            ReferrerUrl = referrerUrl,
            Domain = ExtractDomain(sourceUrl),
            RootDomain = ExtractRootDomain(sourceUrl),
            ContentHash = result.ContentHash,
            HtmlStorageKey = htmlStorageKey,

            Title = result.Metadata.Title,
            Description = result.Metadata.Description,
            Keywords = result.Metadata.Keywords,
            Language = result.Metadata.Language,
            CanonicalUrl = result.Metadata.CanonicalUrl,
            Author = result.Metadata.Author,
            PublishedDate = ToUtc(result.Metadata.PublishedDate),
            OgTitle = result.Metadata.OgTitle,
            OgDescription = result.Metadata.OgDescription,
            OgImage = result.Metadata.OgImage,

            TextContent = result.TextContent,
            WordCount = result.WordCount,
            ContentSize = result.ContentSize,

            Links = [..result.Links],
            ExternalLinks = [..result.ExternalLinks],
            InternalLinks = [..result.InternalLinks],
            Images = [..result.Images],

            CrawledAt = DateTime.UtcNow,
            HasError = result.HasError,
            ErrorMessage = result.ErrorMessage,
        };

    private static string ExtractDomain(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.Host.ToLowerInvariant() : string.Empty;

    private string ExtractRootDomain(string url)
    {
        var host = ExtractDomain(url);
        if (string.IsNullOrEmpty(host)) return string.Empty;
        try
        {
            return domainParser.Parse(host)?.RegistrableDomain ?? FallbackRootDomain(host);
        }
        catch
        {
            return FallbackRootDomain(host);
        }
    }

    private static string FallbackRootDomain(string host)
    {
        var parts = host.Split('.');
        return parts.Length > 2 ? string.Join(".", parts[^2..]) : host;
    }

    // PostgreSQL timestamptz принимает только UTC.
    // Если Kind=Local — конвертируем, Unspecified — помечаем как UTC (дата из HTML без TZ-инфо).
    private static DateTime? ToUtc(DateTime? dt) => dt switch
    {
        null => null,
        { Kind: DateTimeKind.Utc } => dt,
        { Kind: DateTimeKind.Local } => dt.Value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(dt.Value, DateTimeKind.Utc) // Unspecified
    };

    private static void UpdateEntity(CrawledPageEntity entity, AnalysisResult result, string? htmlStorageKey = null)
    {
        entity.ContentHash = result.ContentHash;
        if (htmlStorageKey is not null) entity.HtmlStorageKey = htmlStorageKey;

        entity.Title = result.Metadata.Title;
        entity.Description = result.Metadata.Description;
        entity.Keywords = result.Metadata.Keywords;
        entity.Language = result.Metadata.Language;
        entity.CanonicalUrl = result.Metadata.CanonicalUrl;
        entity.Author = result.Metadata.Author;
        entity.PublishedDate = result.Metadata.PublishedDate;
        entity.OgTitle = result.Metadata.OgTitle;
        entity.OgDescription = result.Metadata.OgDescription;
        entity.OgImage = result.Metadata.OgImage;

        entity.TextContent = result.TextContent;
        entity.WordCount = result.WordCount;
        entity.ContentSize = result.ContentSize;

        entity.Links = [..result.Links];
        entity.ExternalLinks = [..result.ExternalLinks];
        entity.InternalLinks = [..result.InternalLinks];
        entity.Images = [..result.Images];

        entity.CrawledAt = DateTime.UtcNow;
        entity.HasError = result.HasError;
        entity.ErrorMessage = result.ErrorMessage;
    }
}
