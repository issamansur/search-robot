using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq.MessageBroker.Abstractions;

namespace SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq.MessageBroker.Realizations;

public class RabbitMqConsumer(
    RabbitMqConnectionManager connectionManager,
    ILogger<RabbitMqConsumer> logger)
    : IQueueConsumer, IAsyncDisposable
{
    private IChannel? _channel;

    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    public async Task<T?> GetMessageAsync<T>(
        string queue,
        bool autoAck = true,
        CancellationToken cancellationToken = default)
    {
        const int maxAttempts = 3;
        Exception? lastException = null;

        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                var connection = await connectionManager.GetConnectionAsync(cancellationToken);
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
                    await _channel.BasicAckAsync(result.DeliveryTag, false, cancellationToken);
                }

                return obj;
            }
            catch (Exception ex)
            {
                lastException = ex;
                _channel = null; // Сбрасываем канал

                if (attempt < maxAttempts)
                {
                    logger.LogWarning("RabbitMqConsumer: Failed to get message from queue '{Queue}' (attempt {Attempt}/{MaxAttempts}): {Message}. Retrying...",
                        queue, attempt, maxAttempts, ex.Message);

                    try
                    {
                        await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                }
            }
        }

        logger.LogError(lastException, "RabbitMqConsumer: Failed to get message from queue '{Queue}' after {MaxAttempts} attempts", queue, maxAttempts);
        throw lastException!;
    }

    public async Task SubscribeAsync<T>(
        string queue,
        Func<T, Task> handler,
        CancellationToken cancellationToken = default)
    {
        // Бесконечный retry loop для автоматического переподключения
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                logger.LogInformation("RabbitMqConsumer: Attempting to subscribe to queue '{Queue}'...", queue);

                var connection = await connectionManager.GetConnectionAsync(cancellationToken);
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
                var currentChannel = _channel; // Сохраняем локальную копию канала для обработчика

                // TaskCompletionSource для отслеживания закрытия канала
                var shutdownTcs = new TaskCompletionSource();

                consumer.ReceivedAsync += async (_, ea) =>
                {
                    try
                    {
                        var body = ea.Body.ToArray();
                        var json = Encoding.UTF8.GetString(body);
                        var obj = JsonSerializer.Deserialize<T>(json);
                        if (obj != null)
                            await handler(obj);

                        // Используем локальную копию канала с проверкой на null
                        if (currentChannel != null && !currentChannel.IsClosed)
                        {
                            await currentChannel.BasicAckAsync(
                                ea.DeliveryTag,
                                false,
                                ea.CancellationToken
                            );
                        }
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "RabbitMqConsumer: Error processing message from queue '{Queue}'", queue);
                    }
                };

                // Обработка закрытия канала (разрыв соединения)
                consumer.ShutdownAsync += (_, args) =>
                {
                    logger.LogWarning("RabbitMqConsumer: Channel for queue '{Queue}' shut down: {ReplyText}. Will attempt to reconnect...",
                        queue, args.ReplyText);
                    shutdownTcs.TrySetResult();
                    return Task.CompletedTask;
                };

                await _channel.BasicConsumeAsync(
                    queue: queue,
                    autoAck: false,
                    consumer: consumer,
                    cancellationToken: cancellationToken
                );

                logger.LogInformation("RabbitMqConsumer: Successfully subscribed to queue '{Queue}'", queue);

                // Ждем либо отмены, либо закрытия канала
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                var delayTask = Task.Delay(Timeout.Infinite, cts.Token);
                var completedTask = await Task.WhenAny(delayTask, shutdownTcs.Task);

                // Если канал закрылся - переподключаемся
                if (completedTask == shutdownTcs.Task)
                {
                    logger.LogInformation("RabbitMqConsumer: Channel closed for queue '{Queue}', reconnecting...", queue);
                    _channel = null;
                    await Task.Delay(RetryDelay, cts.Token);
                    continue;
                }
            }
            catch (OperationCanceledException)
            {
                logger.LogInformation("RabbitMqConsumer: Subscription to queue '{Queue}' cancelled", queue);
                throw;
            }
            catch (Exception ex)
            {
                logger.LogWarning("RabbitMqConsumer: Failed to subscribe to queue '{Queue}': {Message}. Retrying in {Delay} seconds...",
                    queue, ex.Message, RetryDelay.TotalSeconds);

                _channel = null;

                try
                {
                    await Task.Delay(RetryDelay, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    logger.LogInformation("RabbitMqConsumer: Retry cancelled for queue '{Queue}'", queue);
                    throw;
                }
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null)
            await _channel.CloseAsync();
    }
}