using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace SearchRobot.Infrastructure.Cleaner.Cleaners;

public class RabbitMqCleaner(IConfiguration configuration, ILogger<RabbitMqCleaner> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public async Task CleanAsync(CancellationToken cancellationToken = default)
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/api/queues", cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var queues = JsonSerializer.Deserialize<List<RabbitQueue>>(json, JsonOptions) ?? [];

        foreach (var queue in queues)
        {
            var purgeResponse = await client.DeleteAsync(
                $"/api/queues/%2F/{Uri.EscapeDataString(queue.Name)}/contents",
                cancellationToken);

            if (purgeResponse.IsSuccessStatusCode)
                logger.LogInformation("RabbitMQ: queue '{Queue}' purged ({Messages} messages)", queue.Name, queue.Messages);
            else
                logger.LogWarning("RabbitMQ: failed to purge queue '{Queue}'", queue.Name);
        }

        logger.LogInformation("RabbitMQ: {Count} queues processed", queues.Count);
    }

    private HttpClient CreateClient()
    {
        var url = configuration["RabbitMQ:ManagementUrl"] ?? "http://localhost:15672";
        var user = configuration["RabbitMQ:User"] ?? "guest";
        var password = configuration["RabbitMQ:Password"] ?? "guest";

        var client = new HttpClient { BaseAddress = new Uri(url) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{user}:{password}")));
        return client;
    }

    private record RabbitQueue(
        [property: System.Text.Json.Serialization.JsonPropertyName("name")] string Name,
        [property: System.Text.Json.Serialization.JsonPropertyName("messages")] int Messages);
}
