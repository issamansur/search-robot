using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using SearchRobot.Application.Services.MessageBroker;

namespace SearchRobot.Infrastructure.Services.RabbitMq;

public class RabbitMqProducer : IQueueProducer
{
    private readonly RabbitMqConnectionManager _connectionManager;

    public RabbitMqProducer(RabbitMqConnectionManager connectionManager)
    {
        _connectionManager = connectionManager;
    }

    public async Task PublishAsync<T>(
        string queue,
        T message,
        CancellationToken cancellationToken = default)
    {
        var connection = await _connectionManager.GetConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: false
            ),
            cancellationToken
        );

        await channel.QueueDeclareAsync(
            queue: queue, 
            durable: true, 
            exclusive: false, 
            autoDelete: false,
            cancellationToken: cancellationToken
        );

        var json = JsonSerializer.Serialize(message);
        var body = Encoding.UTF8.GetBytes(json);

        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: queue,
            body: body,
            cancellationToken: cancellationToken
        );
    }
}