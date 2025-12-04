using SearchRobot.Application.Services.MessageBroker;

namespace SearchRobot.Application.RobotExtensions.SortQueues.RabbitMq;

public class QueueFactory : IQueueFactory
{
    private readonly IQueueProducer _producer;
    private readonly IQueueConsumer _consumer;

    public QueueFactory(IQueueProducer producer, IQueueConsumer consumer)
    {
        _producer = producer;
        _consumer = consumer;
    }

    public SimpleMqQueue CreateSimpleQueue(string name)
        => new(_producer, _consumer, name);

    public PolitenessMqQueue CreatePolitenessQueue(string domain)
        => new(_producer, _consumer, domain);

    public PriorityMqQueue CreatePriorityQueue(int priority)
        => new(_producer, _consumer, priority);
}