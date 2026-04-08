using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SearchRobot.Infrastructure.Persistence;

/// <summary>
/// Фабрика для CLI-команд EF Core (dotnet ef migrations add / database update).
/// Используется только при разработке, не попадает в продакшн.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<CrawlerDbContext>
{
    public CrawlerDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<CrawlerDbContext>();

        // Connection string для локальной разработки.
        // В CI/CD передаётся через переменную среды или аргумент командной строки.
        var connectionString = Environment.GetEnvironmentVariable("CRAWLER_DB")
            ?? "Host=localhost;Port=5432;Database=search_robot;Username=postgres;Password=postgres";

        optionsBuilder.UseNpgsql(connectionString);

        return new CrawlerDbContext(optionsBuilder.Options);
    }
}
