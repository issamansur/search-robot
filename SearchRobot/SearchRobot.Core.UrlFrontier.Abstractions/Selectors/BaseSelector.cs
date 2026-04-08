using System.Runtime.CompilerServices;
using SearchRobot.Core.UrlFrontier.Abstractions.Queues;

namespace SearchRobot.Core.UrlFrontier.Abstractions.Selectors;

public abstract class BaseSelector<T> : IQueueSelector<T>
{
    protected static readonly TimeSpan IdleDelay = TimeSpan.FromMilliseconds(150);
    protected static readonly TimeSpan PerQueuePollTimeout = TimeSpan.FromMilliseconds(50);
    private readonly Lock _sync = new();

    protected BaseSelector()
    {
        Console.WriteLine($"{GetType().Name} ({GetHashCode()}) was created.");
    }

    public List<IQueue<T>> Queues { get; init; } = [];

    public void RegisterQueue(IQueue<T> queue)
    {
        lock (_sync)
        {
            if (!Queues.Contains(queue))
            {
                Queues.Add(queue);
                Console.WriteLine($"{GetType().Name} ({GetHashCode()}) register new queue: {queue.QueueName} ({queue.GetHashCode()}). New count: ({Queues.Count})");
            }
        }
    }

    protected IQueue<T>[] SnapshotQueues()
    {
        lock (_sync)
            return Queues.ToArray();
    }

    public abstract Task<T?> TryDequeueOnceAsync(CancellationToken cancellationToken);

    public async Task<T> SelectOneAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var url = await TryDequeueOnceAsync(cancellationToken);
            if (url is not null)
            {
                return url;
            }

            await Task.Delay(IdleDelay, cancellationToken);
        }
    }

    public async IAsyncEnumerable<T> SelectAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var url = await SelectOneAsync(cancellationToken);
            yield return url;
        }
    }
}