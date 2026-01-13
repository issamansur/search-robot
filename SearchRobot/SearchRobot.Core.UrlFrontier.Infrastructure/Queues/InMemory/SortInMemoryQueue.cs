namespace SearchRobot.Core.UrlFrontier.Infrastructure.Queues.InMemory;

public class SortInMemoryQueue<T, TKey>(string sortName, TKey key) : SimpleInMemoryQueue<T>($"{sortName}_{key}");