using System.Threading.Channels;
using SearchRobot.Core.UrlFrontier.Abstractions.Queues;

namespace SearchRobot.Core.UrlFrontier.Infrastructure.Queues.InMemory;

public class SimpleInMemoryQueue<T>(string name) : BaseQueue<T>(name)
{
    protected readonly Channel<T> Queue = Channel.CreateUnbounded<T>();

    public override async Task EnqueueAsync(T urlObect, CancellationToken cancellationToken)
    {
        await Queue.Writer.WriteAsync(urlObect, cancellationToken);
    }

    public override async Task<T?> DequeueAsync(CancellationToken cancellationToken)
    {
        if (Queue.Reader.TryRead(out var item))
        {
            return item;
        }

        return default;
    }

    public override async Task SubscribeAsync(Func<T, Task> onMessage, CancellationToken cancellationToken = default)
    {
        await foreach (var url in Queue.Reader.ReadAllAsync(cancellationToken))
            await onMessage(url);
    }

    public override ValueTask DisposeAsync()
    {
        Queue.Writer.TryComplete();
        return ValueTask.CompletedTask;
    }
}