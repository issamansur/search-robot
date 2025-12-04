namespace SearchRobot.Application.Services.MessageBroker;

public interface IQueueProducer
{
    public Task PublishAsync<T>(string topic, T message, CancellationToken cancellationToken);
}