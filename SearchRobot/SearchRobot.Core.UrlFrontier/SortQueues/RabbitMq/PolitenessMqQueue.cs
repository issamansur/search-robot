using SearchRobot.Core.UrlFrontier.Common.Constants;

namespace SearchRobot.Core.UrlFrontier.SortQueues.RabbitMq;

public sealed class PolitenessMqQueue : SortMqQueue<string>
{
    protected override string SortTypeName => QueuesConstants.PolitenessQueueName;

    public PolitenessMqQueue(IQueueProducer producer, IQueueConsumer consumer, string key) 
        : base(producer, consumer, key)
    {
    }
}