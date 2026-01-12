namespace SearchRobot.Core.UrlFrontier.SortQueues.RabbitMq;

public interface IQueueFactory
{
    SimpleMqQueue CreateSimpleQueue(string name);
    PolitenessMqQueue CreatePolitenessQueue(string domain);
    PriorityMqQueue CreatePriorityQueue(int priority);
}