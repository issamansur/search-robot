 using System.Collections.Concurrent;
 using SearchRobot.Core.UrlFrontier.Abstractions.Queues;
 using SearchRobot.Core.UrlFrontier.Infrastructure.Constants;
 using SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq.MessageBroker.Abstractions;

namespace SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq;

public class MqQueueFactory<T>(IQueueProducer producer, IQueueConsumer consumer) : IQueueFactory<T>
{
    public ConcurrentDictionary<string, BaseQueue<T>> Queues { get; } = [];

    public BaseQueue<T> CreateOrGetSimpleQueue(string name)
        => Queues.GetOrAdd(name, _ => new SimpleMqQueue<T>(name, producer, consumer));

    public BaseQueue<T> CreateOrGetPolitenessQueue(string domain)
        => Queues.GetOrAdd($"{QueuesConstants.PolitenessQueueName}_{domain}", _ => new PolitenessMqQueue<T>(domain, producer, consumer));

    public BaseQueue<T> CreateOrGetPriorityQueue(int priority)
        => Queues.GetOrAdd($"{QueuesConstants.PriorityQueueName}_{priority}", _ => new PriorityMqQueue<T>(priority, producer, consumer));
}