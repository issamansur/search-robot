using SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq.MessageBroker.Abstractions;

namespace SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq;

public abstract class SortMqQueue<T, TKey>(string sortName, TKey key, IQueueProducer producer, IQueueConsumer consumer)
    : SimpleMqQueue<T>($"{sortName}_{key}", producer, consumer);