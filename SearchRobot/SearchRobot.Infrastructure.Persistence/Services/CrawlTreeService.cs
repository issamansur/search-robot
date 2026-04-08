using Microsoft.EntityFrameworkCore;
using SearchRobot.Infrastructure.Persistence.Entities;

namespace SearchRobot.Infrastructure.Persistence.Services;

/// <summary>
/// Строит дерево обхода ссылок из базы данных.
/// Связь родитель→дочерние восстанавливается через InternalLinks каждой страницы.
/// </summary>
public class CrawlTreeService(IDbContextFactory<CrawlerDbContext> dbContextFactory)
{
    /// <summary>
    /// Возвращает дерево с корнем в <paramref name="rootUrl"/>.
    /// Если страница не найдена в БД — возвращает null.
    /// </summary>
    public async Task<CrawlTreeNode?> GetTreeAsync(
        string rootUrl,
        int maxDepth = 10,
        CancellationToken cancellationToken = default)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        // Загружаем все страницы один раз — строим дерево в памяти
        var allPages = await db.CrawledPages
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var index = allPages.ToDictionary(p => p.SourceUrl, StringComparer.OrdinalIgnoreCase);

        if (!index.TryGetValue(rootUrl, out var rootEntity))
            return null;

        return BuildNode(rootEntity, index, visited: [], depth: 0, maxDepth);
    }

    /// <summary>
    /// Возвращает список URL-страниц, которые не являются дочерними ни для кого —
    /// т.е. были добавлены как seed-URL.
    /// </summary>
    public async Task<List<string>> GetRootsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var allPages = await db.CrawledPages
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        // Все URL, которые встречаются как дочерние хоть у кого-нибудь
        var linkedUrls = allPages
            .SelectMany(p => p.InternalLinks)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Корни — те, кто не упоминается ни в одном InternalLinks
        return allPages
            .Where(p => !linkedUrls.Contains(p.SourceUrl))
            .OrderBy(p => p.CrawledAt)
            .Select(p => p.SourceUrl)
            .ToList();
    }

    private static CrawlTreeNode BuildNode(
        CrawledPageEntity entity,
        Dictionary<string, CrawledPageEntity> index,
        HashSet<string> visited,
        int depth,
        int maxDepth)
    {
        visited.Add(entity.SourceUrl);

        var children = new List<CrawlTreeNode>();

        if (depth < maxDepth)
        {
            foreach (var childUrl in entity.InternalLinks)
            {
                if (!visited.Contains(childUrl) && index.TryGetValue(childUrl, out var childEntity))
                {
                    children.Add(BuildNode(childEntity, index, visited, depth + 1, maxDepth));
                }
            }
        }

        return new CrawlTreeNode
        {
            Url = entity.SourceUrl,
            Title = entity.Title,
            CrawledAt = entity.CrawledAt,
            HasError = entity.HasError,
            ErrorMessage = entity.ErrorMessage,
            Depth = depth,
            Children = children,
        };
    }
}
