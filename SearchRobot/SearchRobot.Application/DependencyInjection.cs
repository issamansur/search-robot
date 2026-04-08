using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SearchRobot.Application.Workers;
using SearchRobot.Core.Common.Entities;
using SearchRobot.Core.ContentParser;
using SearchRobot.Core.ContentSeen;
using SearchRobot.Core.HtmlDownloader;
using SearchRobot.Core.UrlFrontier.Abstractions.Queues;
using SearchRobot.Core.UrlFrontier.Infrastructure;
using SearchRobot.Core.UrlFrontier.Infrastructure.Options;
using SearchRobot.Core.UrlFrontier.Infrastructure.Queues.InMemory;
using SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq;
using SearchRobot.Infrastructure.Persistence;
using SearchRobot.Infrastructure.Storage;

namespace SearchRobot.Application;

/// <summary>
/// Регистрация сервисов Application слоя и всех его зависимостей.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Добавляет Application слой со всеми Core зависимостями.
    /// </summary>
    public static void AddApplication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Регистрируем Core зависимости
        services.AddUrlFrontier<UrlObject>(configuration);

        // Отдельная фабрика очередей для DownloadedContent (ParseQueue) — без дублирования health checks
        var useRabbitMq = configuration.GetSection(UrlFrontierOptions.SectionName).Get<UrlFrontierOptions>()?.UseRabbitMq ?? false;
        if (useRabbitMq)
            services.AddSingleton<IQueueFactory<DownloadedContent>, MqQueueFactory<DownloadedContent>>();
        else
            services.AddSingleton<IQueueFactory<DownloadedContent>, InMemoryQueueFactory<DownloadedContent>>();
        services.AddHtmlDownloader(configuration);
        services.AddContentParser();
        services.AddContentSeenService(configuration);
        services.AddPersistence(configuration);
        services.AddHtmlStorage(configuration);

        // Регистрируем воркеры
        services.AddSingleton<DownloaderWorker>();
        services.AddSingleton<ParserWorker>();

        // Регистрируем опции из конфигурации
        services.Configure<WebCrawlerOptions>(
            configuration.GetSection(nameof(WebCrawlerOptions)));

        // Регистрируем главный сервис краулера как BackgroundService
        services.AddHostedService<WebCrawlerService>();
    }
}
