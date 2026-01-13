namespace SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq.MessageBroker.Abstractions;

public interface IQueueProducer
{
    public Task PublishAsync<T>(string topic, T message, CancellationToken cancellationToken);
}