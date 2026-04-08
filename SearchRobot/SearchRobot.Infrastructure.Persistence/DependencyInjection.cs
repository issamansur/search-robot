using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nager.PublicSuffix;
using Nager.PublicSuffix.RuleProviders;
using Nager.PublicSuffix.RuleProviders.CacheProviders;
using SearchRobot.Core.ContentParser;
using SearchRobot.Infrastructure.Persistence.Options;
using SearchRobot.Infrastructure.Persistence.Repositories;
using SearchRobot.Infrastructure.Persistence.Services;

namespace SearchRobot.Infrastructure.Persistence;

public static class DependencyInjection
{
    public static void AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var persistenceSection = configuration.GetSection(PersistenceOptions.SectionName);
        var persistenceOptions = persistenceSection.Get<PersistenceOptions>() ?? new PersistenceOptions();

        services.AddOptions<PersistenceOptions>()
            .Bind(persistenceSection)
            .ValidateOnStart();

        var connectionString = persistenceOptions.CrawlerDb;

        // DbContextFactory — потокобезопасно для BackgroundService
        services.AddDbContextFactory<CrawlerDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IContentStorage, PostgresContentStorage>();
        services.AddScoped<CrawlTreeService>();
        services.AddScoped<DomainTreeService>();

        // DomainParser — Singleton, потокобезопасен, PSL грузится один раз
        // CachedHttpRuleProvider(cacheProvider, httpClient) — кэшируем список на диск
        services.AddSingleton(sp =>
        {
            var cacheProvider = new LocalFileSystemCacheProvider();
            var httpClient = new HttpClient();
            var provider = new CachedHttpRuleProvider(cacheProvider, httpClient);
            // Загружаем PSL сразу при старте (один раз, Singleton)
            provider.BuildAsync().GetAwaiter().GetResult();
            return new DomainParser(provider);
        });

        // PostgreSQL Health Check
        services
            .AddHealthChecks()
            .AddNpgSql(connectionString, healthQuery: "SELECT 1;", configure: null, name: "postgres");
    }
}
