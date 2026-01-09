using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using SearchRobot.Application.Services.MessageBroker;

namespace SearchRobot.Infrastructure.Services.RabbitMq;

public class RabbitMqProducer : IQueueProducer
{
    private readonly RabbitMqConnectionManager _connectionManager;
    private readonly ILogger<RabbitMqProducer> _logger;

    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);
    private const int MaxRetryAttempts = 3;

    public RabbitMqProducer(
        RabbitMqConnectionManager connectionManager,
        ILogger<RabbitMqProducer> logger)
    {
        _connectionManager = connectionManager;
        _logger = logger;
    }

    public async Task PublishAsync<T>(
        string queue,
        T message,
        CancellationToken cancellationToken = default)
    {
        Exception? lastException = null;

        // Retry loop для надежной отправки сообщений
        for (var attempt = 1; attempt <= MaxRetryAttempts; attempt++)
        {
            try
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

                // Успешно отправили
                if (attempt > 1)
                {
                    _logger.LogInformation("RabbitMqProducer: Successfully published to queue '{Queue}' after {Attempt} attempts", queue, attempt);
                }

                return; // Успех!
            }
            catch (Exception ex)
            {
                lastException = ex;

                if (attempt < MaxRetryAttempts)
                {
                    _logger.LogWarning("RabbitMqProducer: Failed to publish to queue '{Queue}' (attempt {Attempt}/{MaxAttempts}): {Message}. Retrying in {Delay} seconds...",
                        queue, attempt, MaxRetryAttempts, ex.Message, RetryDelay.TotalSeconds);

                    try
                    {
                        await Task.Delay(RetryDelay, cancellationToken);
                    }
                    catch (OperationCanceledException)
                    {
                        _logger.LogInformation("RabbitMqProducer: Retry cancelled for queue '{Queue}'", queue);
                        throw;
                    }
                }
            }
        }

        // Все попытки исчерпаны
        _logger.LogError(lastException, "RabbitMqProducer: Failed to publish to queue '{Queue}' after {MaxAttempts} attempts", queue, MaxRetryAttempts);
        throw lastException!;
    }
}