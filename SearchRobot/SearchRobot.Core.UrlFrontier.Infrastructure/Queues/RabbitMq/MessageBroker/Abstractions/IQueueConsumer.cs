namespace SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq.MessageBroker.Abstractions;

public interface IQueueConsumer
{
    public Task<T?> GetMessageAsync<T>(
        string queue,
        bool autoAck = true,
        CancellationToken cancellationToken = default
    );

    Task SubscribeAsync<T>(string queue, Func<T, Task> handler, CancellationToken cancellationToken = default);
}