using SearchRobot.Core.UrlFrontier.Abstractions.Queues;
using SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq.MessageBroker.Abstractions;

namespace SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq;

public class SimpleMqQueue<T>(string name, IQueueProducer producer, IQueueConsumer consumer) : BaseQueue<T>(name)
{
    public override async Task EnqueueAsync(T url, CancellationToken cancellationToken)
    {
        await producer.PublishAsync(QueueName, url, cancellationToken);
    }

    public override async Task<T?> DequeueAsync(CancellationToken cancellationToken)
    {
        try
        {
            var message = await consumer.GetMessageAsync<T>(
                QueueName,
                autoAck: false,
                cancellationToken
            );

            return message;
        }
        catch (OperationCanceledException)
        {
            return default;
        }
    }

    public override Task SubscribeAsync(Func<T, Task> onMessage, CancellationToken ct = default)
    {
        return consumer.SubscribeAsync(QueueName, onMessage, ct);
    }

    public override ValueTask DisposeAsync() => ValueTask.CompletedTask;
}