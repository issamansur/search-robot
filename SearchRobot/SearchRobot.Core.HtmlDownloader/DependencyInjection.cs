using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Polly;
using Polly.Retry;
using Polly.Timeout;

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
            })
            .AddResilienceHandler("HtmlDownloader", pipeline =>
            {
                // Timeout на одну попытку
                pipeline.AddTimeout(TimeSpan.FromSeconds(30));

                // Retry: 2 попытки, только на transient ошибки
                pipeline.AddRetry(new Polly.Retry.RetryStrategyOptions<HttpResponseMessage>
                {
                    MaxRetryAttempts = 2,
                    Delay = TimeSpan.FromSeconds(1),
                    BackoffType = Polly.DelayBackoffType.Exponential,
                    UseJitter = true,
                    ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
                        .Handle<HttpRequestException>()
                        .HandleResult(r => (int)r.StatusCode >= 500),
                });

                // Total timeout на все попытки
                pipeline.AddTimeout(TimeSpan.FromMinutes(2));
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
            .AddResilienceHandler("RobotsTxt", pipeline =>
            {
                pipeline.AddTimeout(TimeSpan.FromSeconds(10));
            });
    }
}