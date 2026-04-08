using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SearchRobot.Infrastructure.Persistence;
using SearchRobot.Infrastructure.Persistence.Options;

var configuration = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json", optional: false)
    .AddEnvironmentVariables()
    .Build();

using var loggerFactory = LoggerFactory.Create(b => b.AddConsole());
var logger = loggerFactory.CreateLogger("Migrator");

var connectionString = configuration.GetConnectionString(PersistenceOptions.ConnectionStringKey)
    ?? throw new InvalidOperationException($"Connection string '{PersistenceOptions.ConnectionStringKey}' is not configured.");

var optionsBuilder = new DbContextOptionsBuilder<CrawlerDbContext>();
optionsBuilder.UseNpgsql(connectionString);

await using var db = new CrawlerDbContext(optionsBuilder.Options);

var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();

if (pending.Count == 0)
{
    logger.LogInformation("Database is up to date, no migrations to apply");
    return 0;
}

logger.LogInformation("Applying {Count} migration(s): {Migrations}",
    pending.Count, string.Join(", ", pending));

await db.Database.MigrateAsync();

logger.LogInformation("Migrations applied successfully");
return 0;
