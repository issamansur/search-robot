using System.Collections.Concurrent;

namespace SearchRobot.Core.UrlFrontier.Abstractions.Queues;

public interface IQueueFactory<T>
{
    public ConcurrentDictionary<string, BaseQueue<T>> Queues { get; }

    BaseQueue<T> CreateOrGetSimpleQueue(string name);
    BaseQueue<T> CreateOrGetPolitenessQueue(string domain);
    BaseQueue<T> CreateOrGetPriorityQueue(int priority);
}