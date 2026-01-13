using SearchRobot.Core.UrlFrontier.Infrastructure.Constants;

namespace SearchRobot.Core.UrlFrontier.Infrastructure.Queues.InMemory;

public sealed class PriorityInMemoryQueue<T>(int priority) 
    : SortInMemoryQueue<T, int>(QueuesConstants.PriorityQueueName, priority);