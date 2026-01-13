using SearchRobot.Core.UrlFrontier.Infrastructure.Constants;
using SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq.MessageBroker.Abstractions;

namespace SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq;

public sealed class PolitenessMqQueue<T>(string domain, IQueueProducer producer, IQueueConsumer consumer)
    : SortMqQueue<T, string>(QueuesConstants.PolitenessQueueName, domain, producer, consumer);