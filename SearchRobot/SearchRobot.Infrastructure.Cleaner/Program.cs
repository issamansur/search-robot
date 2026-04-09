using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SearchRobot.Infrastructure.Cleaner.Cleaners;
using SearchRobot.Infrastructure.Persistence;

var configuration = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json", optional: false)
    .AddEnvironmentVariables()
    .Build();

var services = new ServiceCollection();
services.AddSingleton<IConfiguration>(configuration);
services.AddLogging(b => b.AddConsole().SetMinimumLevel(LogLevel.Information));
services.AddPersistence(configuration);
services.AddSingleton<PostgresCleaner>();
services.AddSingleton<RedisCleaner>();
services.AddSingleton<RabbitMqCleaner>();
services.AddSingleton<S3Cleaner>();

var provider = services.BuildServiceProvider();
var logger = provider.GetRequiredService<ILogger<Program>>();

// Разбираем аргументы: если нет — чистим всё
var cleanAll = args.Length == 0;

logger.LogInformation("=== SearchRobot Cleaner ===");

await RunCleaner("PostgreSQL", provider.GetRequiredService<PostgresCleaner>().CleanAsync,
    cleanAll || args.Contains("--db"));

await RunCleaner("Redis", provider.GetRequiredService<RedisCleaner>().CleanAsync,
    cleanAll || args.Contains("--redis"));

await RunCleaner("RabbitMQ", provider.GetRequiredService<RabbitMqCleaner>().CleanAsync,
    cleanAll || args.Contains("--queues"));

await RunCleaner("S3", provider.GetRequiredService<S3Cleaner>().CleanAsync,
    cleanAll || args.Contains("--s3"));

logger.LogInformation("=== Done ===");

async Task RunCleaner(string name, Func<CancellationToken, Task> cleaner, bool enabled)
{
    if (!enabled) return;
    try
    {
        logger.LogInformation("Cleaning {Name}...", name);
        await cleaner(CancellationToken.None);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Failed to clean {Name}", name);
    }
}

static class Args
{
    public static HashSet<string> Parse(string[] args) =>
        new(args, StringComparer.OrdinalIgnoreCase);
}
