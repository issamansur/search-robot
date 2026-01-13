using SearchRobot.Core.UrlFrontier.Infrastructure.Constants;

namespace SearchRobot.Core.UrlFrontier.Infrastructure.Queues.InMemory;

public sealed class PolitenessInMemoryQueue<T>(string domain)
    : SimpleInMemoryQueue<T>($"{QueuesConstants.PolitenessQueueName}_{domain}");