using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SearchRobot.Core.Common.Entities;
using SearchRobot.Core.ContentParser;
using SearchRobot.Core.ContentSeen;
using SearchRobot.Core.HtmlDownloader;
using SearchRobot.Core.UrlFrontier.Infrastructure;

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
        services.AddHtmlDownloader(configuration);
        services.AddContentParser();
        services.AddContentSeenService();

        // Регистрируем опции из конфигурации
        services.Configure<WebCrawlerOptions>(
            configuration.GetSection(nameof(WebCrawlerOptions)));

        // Регистрируем главный сервис краулера как BackgroundService
        services.AddHostedService<WebCrawlerService>();
    }
}
