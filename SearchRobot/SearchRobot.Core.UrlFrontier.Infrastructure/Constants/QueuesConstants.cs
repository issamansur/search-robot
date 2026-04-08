namespace SearchRobot.Core.UrlFrontier.Infrastructure.Constants;

public class QueuesConstants
{
    // Queues between complex blocks
    public const string BeforePriorityQueueName = "BeforePriorityQueue";
    public const string BetweenPriorityAndPolitenessQueueName = "BetweenPriorityAndPolitenessQueue";
    public const string AfterPolitenessQueueName = "AfterPolitenessQueue";

    // Queues in complex blocks
    public const string PriorityQueueName = "PriorityQueue";
    public const string PolitenessQueueName = "PolitenessQueue";

    // Queues between services
    public const string ParseQueueName = "ParseQueue";
}