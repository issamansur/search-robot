using SearchRobot.Application.RobotExtensions.Common.Constants;
using SearchRobot.Application.Services.MessageBroker;

namespace SearchRobot.Application.RobotExtensions.SortQueues.RabbitMq;

public sealed class PriorityMqQueue : SortMqQueue<int>
{
    protected override string SortTypeName => QueuesConstants.PriorityQueueName;

    public PriorityMqQueue(IQueueProducer producer, IQueueConsumer consumer, int key) 
        : base(producer, consumer, key)
    {
    }
}