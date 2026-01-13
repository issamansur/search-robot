using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq.MessageBroker.Abstractions;

namespace SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq.MessageBroker.Realizations;

public class RabbitMqProducer(
    RabbitMqConnectionManager connectionManager,
    ILogger<RabbitMqProducer> logger)
    : IQueueProducer
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);
    private const int MaxRetryAttempts = 3;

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
                var connection = await connectionManager.GetConnectionAsync(cancellationToken);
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
                    logger.LogInformation("RabbitMqProducer: Successfully published to queue '{Queue}' after {Attempt} attempts", queue, attempt);
                }

                return; // Успех!
            }
            catch (Exception ex)
            {
                lastException = ex;

                if (attempt < MaxRetryAttempts)
                {
                    logger.LogWarning("RabbitMqProducer: Failed to publish to queue '{Queue}' (attempt {Attempt}/{MaxAttempts}): {Message}. Retrying in {Delay} seconds...",
                        queue, attempt, MaxRetryAttempts, ex.Message, RetryDelay.TotalSeconds);

                    try
                    {
                        await Task.Delay(RetryDelay, cancellationToken);
                    }
                    catch (OperationCanceledException)
                    {
                        logger.LogInformation("RabbitMqProducer: Retry cancelled for queue '{Queue}'", queue);
                        throw;
                    }
                }
            }
        }

        // Все попытки исчерпаны
        logger.LogError(lastException, "RabbitMqProducer: Failed to publish to queue '{Queue}' after {MaxAttempts} attempts", queue, MaxRetryAttempts);
        throw lastException!;
    }
}