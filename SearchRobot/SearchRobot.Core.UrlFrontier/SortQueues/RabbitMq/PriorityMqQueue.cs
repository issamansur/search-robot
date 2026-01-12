using SearchRobot.Core.UrlFrontier.Common.Constants;

namespace SearchRobot.Core.UrlFrontier.SortQueues.RabbitMq;

public sealed class PriorityMqQueue : SortMqQueue<int>
{
    protected override string SortTypeName => QueuesConstants.PriorityQueueName;

    public PriorityMqQueue(IQueueProducer producer, IQueueConsumer consumer, int key) 
        : base(producer, consumer, key)
    {
    }
}