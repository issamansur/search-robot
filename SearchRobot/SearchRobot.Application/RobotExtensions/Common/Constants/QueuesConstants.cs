namespace SearchRobot.Application.RobotExtensions.Common.Constants;

public class QueuesConstants
{
    // Queues between blocks
    public const string BeforePriorityQueueName = "BeforePriorityQueue";
    public const string BetweenPriorityAndPolitenessQueueName = "BetweenPriorityAndPolitenessQueue";
    public const string AfterPolitenessQueueName = "AfterPolitenessQueue";
    
    
    // Queues in complex blocks
    public const string PriorityQueueName = "PriorityQueue";
    public const string PolitenessQueueName = "PolitenessQueue";
}