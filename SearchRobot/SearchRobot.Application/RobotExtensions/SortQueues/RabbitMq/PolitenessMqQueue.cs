using SearchRobot.Application.RobotExtensions.Common.Constants;
using SearchRobot.Application.Services.MessageBroker;

namespace SearchRobot.Application.RobotExtensions.SortQueues.RabbitMq;

public sealed class PolitenessMqQueue : SortMqQueue<string>
{
    protected override string SortTypeName => QueuesConstants.PolitenessQueueName;

    public PolitenessMqQueue(IQueueProducer producer, IQueueConsumer consumer, string key) 
        : base(producer, consumer, key)
    {
    }
}