namespace SearchRobot.Core.UrlFrontier.Abstractions.Queues;

public abstract class BaseQueue<T> : IQueue<T>
{
    public string QueueName { get; }

    protected BaseQueue(string name)
    {
        QueueName = name;
        Console.WriteLine($"Queue {QueueName} ({GetHashCode()}) was created");
    }

    public abstract Task EnqueueAsync(T element, CancellationToken cancellationToken);

    public abstract Task<T?> DequeueAsync(CancellationToken cancellationToken);

    public abstract Task SubscribeAsync(Func<T, Task> onMessage, CancellationToken cancellationToken = default);
    
    public abstract ValueTask DisposeAsync();

    public override bool Equals(object? obj)
        => obj is BaseQueue<T> other && other.QueueName == QueueName;

    public sealed override int GetHashCode() 
        => QueueName.GetHashCode();

    public static bool operator ==(BaseQueue<T>? left, BaseQueue<T>? right)
        => left?.Equals(right) ?? right is null;

    public static bool operator !=(BaseQueue<T>? left, BaseQueue<T>? right)
        => !(left == right);
}