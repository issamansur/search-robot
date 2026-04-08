using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SearchRobot.WebApi.CrawlTree.RabbitMq;

public class RabbitMqManagementService(IHttpClientFactory httpClientFactory, IConfiguration configuration)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<List<QueueInfo>> GetQueuesAsync(CancellationToken cancellationToken = default)
    {
        var client = CreateClient();
        var response = await client.GetAsync("/api/queues", cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        return JsonSerializer.Deserialize<List<QueueInfo>>(json, JsonOptions) ?? [];
    }

    private HttpClient CreateClient()
    {
        var url = configuration["RabbitMQ:ManagementUrl"] ?? "http://localhost:15672";
        var user = configuration["RabbitMQ:User"] ?? "guest";
        var password = configuration["RabbitMQ:Password"] ?? "guest";

        var client = httpClientFactory.CreateClient();
        client.BaseAddress = new Uri(url);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{user}:{password}")));
        return client;
    }
}

public record QueueInfo(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("messages")] int Messages,
    [property: JsonPropertyName("messages_ready")] int MessagesReady,
    [property: JsonPropertyName("messages_unacknowledged")] int MessagesUnacknowledged,
    [property: JsonPropertyName("consumers")] int Consumers,
    [property: JsonPropertyName("state")] string State
);
