using Microsoft.EntityFrameworkCore;
using SearchRobot.Infrastructure.Persistence.Entities;

namespace SearchRobot.Infrastructure.Persistence;

public class CrawlerDbContext(DbContextOptions<CrawlerDbContext> options) : DbContext(options)
{
    public DbSet<CrawledPageEntity> CrawledPages => Set<CrawledPageEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CrawlerDbContext).Assembly);
    }
}
