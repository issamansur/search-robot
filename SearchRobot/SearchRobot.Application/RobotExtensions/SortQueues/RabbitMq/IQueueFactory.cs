namespace SearchRobot.Application.RobotExtensions.SortQueues.RabbitMq;

public interface IQueueFactory
{
    SimpleMqQueue CreateSimpleQueue(string name);
    PolitenessMqQueue CreatePolitenessQueue(string domain);
    PriorityMqQueue CreatePriorityQueue(int priority);
}