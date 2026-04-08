namespace SearchRobot.WebApi.CrawlTree.RabbitMq;

public enum QueueType
{
    All,
    BeforePriority,               // BeforePriorityQueue
    Priority,                     // PriorityQueue_1..N
    BetweenPriorityAndPoliteness, // BetweenPriorityAndPolitenessQueue
    Politeness,                   // PolitenessQueue_[domain]
    AfterPoliteness,              // AfterPolitenessQueue
    Parse                         // ParseQueue
}

public static class QueueTypeFilter
{
    public static IEnumerable<QueueInfo> Filter(IEnumerable<QueueInfo> queues, QueueType type) =>
        type switch
        {
            QueueType.BeforePriority               => queues.Where(q => q.Name == "BeforePriorityQueue"),
            QueueType.Priority                     => queues.Where(q => q.Name.StartsWith("PriorityQueue_")),
            QueueType.BetweenPriorityAndPoliteness => queues.Where(q => q.Name == "BetweenPriorityAndPolitenessQueue"),
            QueueType.Politeness                   => queues.Where(q => q.Name.StartsWith("PolitenessQueue_")),
            QueueType.AfterPoliteness              => queues.Where(q => q.Name == "AfterPolitenessQueue"),
            QueueType.Parse                        => queues.Where(q => q.Name == "ParseQueue"),
            _                                      => queues
        };
}
