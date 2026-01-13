using System.Collections.Concurrent;
using SearchRobot.Core.UrlFrontier.Abstractions.Queues;
using SearchRobot.Core.UrlFrontier.Infrastructure.Constants;

namespace SearchRobot.Core.UrlFrontier.Infrastructure.Queues.InMemory;

public class InMemoryQueueFactory<T> : IQueueFactory<T>
{
    public ConcurrentDictionary<string, BaseQueue<T>> Queues { get; } = [];

    public BaseQueue<T> CreateOrGetSimpleQueue(string name)
        => Queues.GetOrAdd(name, _ => new SimpleInMemoryQueue<T>(name));

    public BaseQueue<T> CreateOrGetPolitenessQueue(string domain)
        => Queues.GetOrAdd($"{QueuesConstants.PolitenessQueueName}_{domain}", _ => new PolitenessInMemoryQueue<T>(domain));

    public BaseQueue<T> CreateOrGetPriorityQueue(int priority)
        => Queues.GetOrAdd($"{QueuesConstants.PriorityQueueName}_{priority}", _ => new PriorityInMemoryQueue<T>(priority));
}