using Microsoft.EntityFrameworkCore;
using Nager.PublicSuffix;

namespace SearchRobot.Infrastructure.Persistence.Services;

public class DomainTreeService(
    IDbContextFactory<CrawlerDbContext> dbContextFactory,
    DomainParser domainParser)
{
    public async Task<List<DomainInfo>> GetSeedDomainTreesAsync(
        int maxDepth = 5,
        int? topN = null,
        CancellationToken cancellationToken = default)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        // 1. COUNT(*) GROUP BY root_domain — чистый SQL
        var domainStats = await db.CrawledPages
            .AsNoTracking()
            .GroupBy(p => p.RootDomain)
            .Select(g => new { RootDomain = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.RootDomain, x => x.Count, cancellationToken);

        // 2. Distinct (root_domain, domain) — для построения списка поддоменов
        var hostPairs = await db.CrawledPages
            .AsNoTracking()
            .Select(p => new { p.RootDomain, p.Domain })
            .Distinct()
            .ToListAsync(cancellationToken);

        var subdomainsByRoot = hostPairs
            .GroupBy(p => p.RootDomain)
            .ToDictionary(
                g => g.Key,
                g => g.Select(p => p.Domain)
                       .Where(d => d != g.Key)
                       .Order()
                       .ToList());

        // 3. Только лёгкие поля для ExternalLinks
        var linkData = await db.CrawledPages
            .AsNoTracking()
            .Select(p => new { p.RootDomain, p.ExternalLinks })
            .ToListAsync(cancellationToken);

        // 4. ExternalLinks сгруппированные по root_domain источника
        var externalByDomain = linkData
            .GroupBy(p => p.RootDomain)
            .ToDictionary(
                g => g.Key,
                g => g.SelectMany(p => p.ExternalLinks)
                       .Select(url => GetRootDomain(GetHost(url)))
                       .Where(h => !string.IsNullOrEmpty(h))
                       .ToHashSet(StringComparer.OrdinalIgnoreCase));

        // 5. Seed-домены: страницы без referrer_url — явно заданные стартовые URL
        var seedDomains = await db.CrawledPages
            .AsNoTracking()
            .Where(p => p.ReferrerUrl == null)
            .Select(p => p.RootDomain)
            .Distinct()
            .ToListAsync(cancellationToken);

        // 6. Строим деревья только для seed-доменов
        return seedDomains
            .Order()
            .Select(rootDomain => BuildDomainInfo(rootDomain, domainStats, subdomainsByRoot, externalByDomain, visited: [], maxDepth, topN))
            .ToList();
    }

    private static DomainInfo BuildDomainInfo(
        string rootDomain,
        Dictionary<string, int> domainStats,
        Dictionary<string, List<string>> subdomainsByRoot,
        Dictionary<string, HashSet<string>> externalByDomain,
        HashSet<string> visited,
        int maxDepth,
        int? topN = null)
    {
        visited.Add(rootDomain);

        var external = new List<DomainInfo>();

        if (maxDepth > 0)
        {
            var externalRoots = externalByDomain.GetValueOrDefault(rootDomain) ?? [];

            // Сортируем по убыванию count, берём topN если задан
            IEnumerable<string> candidates = externalRoots
                .Where(r => r != rootDomain && !visited.Contains(r))
                .OrderByDescending(r => domainStats.GetValueOrDefault(r))
                .ThenBy(r => r);

            if (topN.HasValue)
                candidates = candidates.Take(topN.Value);

            foreach (var extRoot in candidates)
            {
                external.Add(BuildDomainInfo(extRoot, domainStats, subdomainsByRoot, externalByDomain, visited, maxDepth - 1, topN));
            }
        }

        return new DomainInfo
        {
            Domain = rootDomain,
            Subdomains = subdomainsByRoot.GetValueOrDefault(rootDomain) ?? [],
            Count = domainStats.GetValueOrDefault(rootDomain),
            External = external,
        };
    }

    private static string GetHost(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.Host.ToLowerInvariant() : string.Empty;

    private string GetRootDomain(string host)
    {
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
}
