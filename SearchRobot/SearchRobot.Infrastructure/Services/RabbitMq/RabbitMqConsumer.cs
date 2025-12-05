using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using SearchRobot.Application.Services.MessageBroker;

namespace SearchRobot.Infrastructure.Services.RabbitMq;

public class RabbitMqConsumer : IQueueConsumer, IAsyncDisposable
{
    private readonly RabbitMqConnectionManager _connectionManager;
    private IChannel? _channel;

    public RabbitMqConsumer(RabbitMqConnectionManager connectionManager)
    {
        _connectionManager = connectionManager;
    }

    public async Task<T?> GetMessageAsync<T>(
        string queue,
        bool autoAck = true,
        CancellationToken cancellationToken = default)
    {
        var connection = await _connectionManager.GetConnectionAsync(cancellationToken);
        _channel ??= await connection.CreateChannelAsync(
            new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: false
            ),
            cancellationToken
        );

        await _channel.QueueDeclareAsync(
            queue: queue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: cancellationToken
        );

        var result = await _channel.BasicGetAsync(
            queue: queue,
            autoAck: autoAck,
            cancellationToken: cancellationToken
        );

        if (result is null)
            return default; // Очередь пуста

        var json = Encoding.UTF8.GetString(result.Body.ToArray());
        var obj = JsonSerializer.Deserialize<T>(json);

        if (!autoAck)
        {
            // Если нужно вручную подтверждать
            await _channel.BasicAckAsync(result.DeliveryTag, false, cancellationToken);
        }

        return obj;
    }

    public async Task SubscribeAsync<T>(
        string queue, 
        Func<T, Task> handler,
        CancellationToken cancellationToken = default)
    {
        var connection = await _connectionManager.GetConnectionAsync(cancellationToken);
        _channel ??= await connection.CreateChannelAsync(
            new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: false
            ),
            cancellationToken
        );
        
        await _channel.QueueDeclareAsync(
            queue: queue, 
            durable: true, 
            exclusive: false, 
            autoDelete: false,
            cancellationToken: cancellationToken
        );

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var body = ea.Body.ToArray();
            var json = Encoding.UTF8.GetString(body);
            var obj = JsonSerializer.Deserialize<T>(json);
            if (obj != null)
                await handler(obj);

            await _channel.BasicAckAsync(
                ea.DeliveryTag,
                false,
                ea.CancellationToken
            );
        };

        // FIX #4: Устанавливаем autoAck: false, так как вручную вызываем BasicAckAsync
        // Проблема: был конфликт - autoAck: true + ручной BasicAckAsync
        await _channel.BasicConsumeAsync(
            queue: queue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: cancellationToken
        );
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null)
            await _channel.CloseAsync();
    }
}