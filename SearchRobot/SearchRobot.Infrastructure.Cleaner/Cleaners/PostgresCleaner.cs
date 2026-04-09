using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SearchRobot.Infrastructure.Persistence;

namespace SearchRobot.Infrastructure.Cleaner.Cleaners;

public class PostgresCleaner(IDbContextFactory<CrawlerDbContext> dbFactory, ILogger<PostgresCleaner> logger)
{
    public async Task CleanAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        var deleted = await db.CrawledPages.ExecuteDeleteAsync(cancellationToken);

        logger.LogInformation("PostgreSQL: {Count} rows deleted from crawled_pages", deleted);
    }
}
