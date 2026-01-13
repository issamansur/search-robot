using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace SearchRobot.Core.HtmlDownloader;

public static class DependencyInjection
{
    public static void AddHtmlDownloader(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DownloadOptions>(configuration.GetSection("HtmlDownloader"));

        services.AddSingleton<IHtmlDownloader, HttpClientHtmlDownloader>();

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

        services.AddRobotsTxtService();
    }

    public static void AddRobotsTxtService(this IServiceCollection services)
    {
        services.AddSingleton<RobotsTxtService>();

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
    }
}