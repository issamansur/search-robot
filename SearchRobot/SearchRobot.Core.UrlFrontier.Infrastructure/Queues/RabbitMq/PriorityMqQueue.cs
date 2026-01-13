using SearchRobot.Core.UrlFrontier.Infrastructure.Constants;
using SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq.MessageBroker.Abstractions;

namespace SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq;

public sealed class PriorityMqQueue<T>(int priority, IQueueProducer producer, IQueueConsumer consumer)
    : SortMqQueue<T, int>(QueuesConstants.PriorityQueueName, priority, producer, consumer);