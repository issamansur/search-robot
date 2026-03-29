using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SearchRobot.Core.ContentSeen.Options;
using StackExchange.Redis;

namespace SearchRobot.Core.ContentSeen;

public static class DependencyInjection
{
    public static void AddContentSeenService(this IServiceCollection services, IConfiguration configuration)
    {
        var contentSeenSection = configuration.GetSection(ContentSeenOptions.SectionName);
        var options = contentSeenSection.Get<ContentSeenOptions>() ?? new ContentSeenOptions();

        services.AddOptions<ContentSeenOptions>()
            .Bind(contentSeenSection)
            .ValidateOnStart();

        if (!options.UseRedis)
        {
            services.AddSingleton<IUrlSeenService, InMemoryUrlSeenService>();
        }
        else
        {
            var redisSection = configuration.GetSection(RedisOptions.SectionName);
            var redisOptions = redisSection.Get<RedisOptions>() ?? new RedisOptions();

            services.AddOptions<RedisOptions>()
                .Bind(redisSection)
                .ValidateOnStart();

            services.AddSingleton<IConnectionMultiplexer>(_ =>
                ConnectionMultiplexer.Connect(redisOptions.ConnectionString));

            services.AddSingleton<IUrlSeenService, RedisUrlSeenService>();

            services.AddHealthChecks()
                .AddRedis(redisOptions.ConnectionString, name: "redis");
        }
    }
}
