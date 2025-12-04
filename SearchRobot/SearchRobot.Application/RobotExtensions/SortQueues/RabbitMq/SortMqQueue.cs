using SearchRobot.Application.Services.MessageBroker;

namespace SearchRobot.Application.RobotExtensions.SortQueues.RabbitMq;

public abstract class SortMqQueue<TKey> : SimpleMqQueue
{
    protected override string QueueName => $"{SortTypeName}_{_key}";

    // Filled by inheritors
    protected abstract string SortTypeName { get; }

    // Ctor
    private readonly TKey _key;

    protected SortMqQueue(IQueueProducer producer, IQueueConsumer consumer, TKey key)
        : base(producer, consumer)
    {
        _key = key;
    }
}