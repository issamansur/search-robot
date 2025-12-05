using SearchRobot.Application.RobotExtensions.Common;
using SearchRobot.Application.Services.MessageBroker;
using SearchRobot.Domain.Entities;

namespace SearchRobot.Application.RobotExtensions.SortQueues.RabbitMq;

public class SimpleMqQueue : IQueue
{
    // Auto
    protected virtual string QueueName => $"{_queueName}";
    
    // Ctor
    private readonly IQueueProducer _producer;
    private readonly IQueueConsumer _consumer;
    private readonly string? _queueName;

    public SimpleMqQueue(IQueueProducer producer, IQueueConsumer consumer, string queueName)
    {
        _producer = producer;
        _consumer = consumer;
        _queueName = queueName;
    }

    protected SimpleMqQueue(IQueueProducer producer, IQueueConsumer consumer)
    {
        _producer = producer;
        _consumer = consumer;
    }

    public async Task EnqueueAsync(UrlObject url, CancellationToken cancellationToken = default)
    {
        await _producer.PublishAsync(QueueName, url, cancellationToken);
    }

    // FIX #10: Используем autoAck: false для надежности
    // Проблема: autoAck: true означает, что если обработка упадет, сообщение будет потеряно
    // Решение: GetMessageAsync уже делает ручной ack внутри при autoAck: false
    public async Task<UrlObject?> DequeueAsync(CancellationToken cancellationToken = default)
    {
        var message = await _consumer.GetMessageAsync<UrlObject>(
            QueueName,
            autoAck: false,
            cancellationToken
        );
        return message;
    }

    public async Task SubscribeAsync(Func<UrlObject, Task> onMessage, CancellationToken ct = default)
    {
        await _consumer.SubscribeAsync(QueueName, onMessage, ct);
    }

    public virtual ValueTask DisposeAsync() => ValueTask.CompletedTask;

    // FIX #5: Переопределяем Equals(object) для корректной работы с Contains()
    // Проблема: только Equals(SimpleMqQueue) не работает с List.Contains()
    public bool Equals(SimpleMqQueue? obj)
        => this.QueueName == obj?.QueueName;

    public override bool Equals(object? obj)
        => obj is SimpleMqQueue other && Equals(other);

    public override int GetHashCode() => QueueName.GetHashCode();

    public static bool operator ==(SimpleMqQueue? left, SimpleMqQueue? right)
        => left?.Equals(right) ?? right is null;

    public static bool operator !=(SimpleMqQueue? left, SimpleMqQueue? right)
        => !(left == right);
}