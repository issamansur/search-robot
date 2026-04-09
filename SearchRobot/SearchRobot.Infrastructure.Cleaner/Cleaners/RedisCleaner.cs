using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace SearchRobot.Infrastructure.Cleaner.Cleaners;

public class RedisCleaner(IConfiguration configuration, ILogger<RedisCleaner> logger)
{
    public async Task CleanAsync(CancellationToken cancellationToken = default)
    {
        var connectionString = configuration["Redis:ConnectionString"]
            ?? throw new InvalidOperationException("Redis:ConnectionString is not configured");

        using var redis = await ConnectionMultiplexer.ConnectAsync(connectionString);
        var db = redis.GetDatabase();

        var server = redis.GetServer(redis.GetEndPoints().First());
        var keys = server.Keys(pattern: "*").ToArray();

        if (keys.Length > 0)
            await db.KeyDeleteAsync(keys);

        logger.LogInformation("Redis: {Count} keys deleted", keys.Length);
    }
}
