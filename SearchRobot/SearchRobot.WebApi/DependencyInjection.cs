using RabbitMQ.Client;
using SearchRobot.Application.Services.ContentAnalyzer;
using SearchRobot.Application.Services.HtmlDownloader;
using SearchRobot.Application.Services.MessageBroker;
using SearchRobot.Application.Services.UrlSeen;
using SearchRobot.Infrastructure.Options;
using SearchRobot.Infrastructure.Services.ContentAnalyzer;
using SearchRobot.Infrastructure.Services.HtmlDownloader;
using SearchRobot.Infrastructure.Services.RabbitMq;
using SearchRobot.Infrastructure.Services.UrlSeen;

namespace SearchRobot.WebApi;

public static class DependencyInjection
{
    // DI Integration: Регистрация инфраструктурных компонентов (RabbitMQ)
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Настройки RabbitMQ из appsettings.json (секция "RabbitMQ")
        services.Configure<RabbitMqOptions>(configuration.GetSection("RabbitMQ"));

        // RabbitMQ сервисы (Singleton для переиспользования подключений)
        services.AddSingleton<RabbitMqConnectionManager>();
        services.AddSingleton<IQueueProducer, RabbitMqProducer>();
        services.AddSingleton<IQueueConsumer, RabbitMqConsumer>();

        // Health Check для RabbitMQ
        var rabbitMqOptions = configuration.GetSection("RabbitMQ").Get<RabbitMqOptions>();
        if (rabbitMqOptions != null)
        {
            var connectionString = $"amqp://{rabbitMqOptions.User}:{rabbitMqOptions.Password}@{rabbitMqOptions.Host}:{rabbitMqOptions.Port}";

            services
                .AddSingleton<IConnection>(_ =>
                {
                    var factory = new ConnectionFactory
                    {
                        Uri = new Uri(connectionString),
                    };
                    return factory.CreateConnectionAsync().GetAwaiter().GetResult();
                })
                .AddHealthChecks()
                .AddRabbitMQ();
        }

        // HTML Downloader
        services.AddHtmlDownloader(configuration);

        return services;
    }

    // DI Integration: Регистрация HTML Downloader с HttpClient и Polly policies
    private static IServiceCollection AddHtmlDownloader(this IServiceCollection services, IConfiguration configuration)
    {
        // Настройки HTML Downloader из appsettings.json (секция "HtmlDownloader")
        services.Configure<DownloadOptions>(configuration.GetSection("HtmlDownloader"));

        // Robots.txt сервис (Singleton для кэширования)
        services.AddSingleton<RobotsTxtService>();

        // HTML Downloader сервис
        services.AddSingleton<IHtmlDownloader, HttpClientHtmlDownloader>();

        // Content Analyzer сервис для парсинга HTML
        services.AddSingleton<IContentAnalyzer, HtmlContentAnalyzer>();

        // URL Seen Service для дедупликации URL
        services.AddSingleton<IUrlSeenService, InMemoryUrlSeenService>();

        // HttpClient для HTML Downloader с Polly policies
        services.AddHttpClient("HtmlDownloader")
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate
            })
            .ConfigureHttpClient(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(30);
                // Accept-Encoding добавляется автоматически благодаря AutomaticDecompression
            })
            .AddStandardResilienceHandler(options =>
            {
                // Retry: 3 попытки с exponential backoff
                options.Retry.MaxRetryAttempts = 3;
                options.Retry.Delay = TimeSpan.FromSeconds(1);
                options.Retry.BackoffType = Polly.DelayBackoffType.Exponential;
                options.Retry.UseJitter = true;

                // Circuit Breaker: открывается после 5 ошибок подряд
                options.CircuitBreaker.FailureRatio = 0.5;
                options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(60); // Минимум 2x AttemptTimeout
                options.CircuitBreaker.MinimumThroughput = 5;
                options.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(30);

                // Timeout: 30 секунд на запрос
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(30);

                // Total Timeout: 2 минуты на все попытки
                options.TotalRequestTimeout.Timeout = TimeSpan.FromMinutes(2);
            });

        // HttpClient для Robots.txt (более короткий timeout, без retry)
        services.AddHttpClient("RobotsTxt")
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = true, // Автоматически следовать редиректам (wikipedia.org → en.wikipedia.org)
                MaxAutomaticRedirections = 5
            })
            .ConfigureHttpClient(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(10);

                // Браузерные заголовки для предотвращения 403 Forbidden
                client.DefaultRequestHeaders.Add("User-Agent", "SearchRobot/1.0 (+https://github.com/yourusername/search-robot)");
                client.DefaultRequestHeaders.Add("Accept", "text/plain,*/*");
                client.DefaultRequestHeaders.Add("Accept-Language", "en-US,en;q=0.9");
                client.DefaultRequestHeaders.Add("Accept-Encoding", "gzip, deflate");
            })
            .AddStandardResilienceHandler(options =>
            {
                // Для robots.txt достаточно одной попытки
                options.Retry.MaxRetryAttempts = 1;
                options.Retry.Delay = TimeSpan.FromSeconds(1);

                // Circuit Breaker для robots.txt
                options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(20); // Минимум 2x AttemptTimeout

                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(10);
                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(15);
            });

        return services;
    }
}