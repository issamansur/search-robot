using System.Runtime.CompilerServices;
using SearchRobot.Application.RobotExtensions.Common;
using SearchRobot.Domain.Entities;

namespace SearchRobot.Application.RobotExtensions.Selectors;

public abstract class BaseSelector : IQueueSelector
{
    private static readonly TimeSpan IdleDelay = TimeSpan.FromMilliseconds(150);
    protected static readonly TimeSpan PerQueuePollTimeout = TimeSpan.FromMilliseconds(50);
    private readonly Lock _sync = new();

    public List<IQueue> Queues { get; init; } = [];
    public required IQueue OutputQueue { get; init; }

    // FIX #3: Добавляем lock для защиты от race condition
    // Проблема: RegisterQueue вызывается из разных потоков (из обработчика SubscribeAsync)
    public void RegisterQueue(IQueue queue)
    {
        lock (_sync)
        {
            if (!Queues.Contains(queue))
            {
                Queues.Add(queue);
            }
        }
    }

    protected IQueue[] SnapshotQueues()
    {
        lock (_sync)
            return Queues.ToArray();
    }

    public abstract Task<UrlObject?> TryDequeueOnceAsync(CancellationToken cancellationToken);

    public async Task<UrlObject> SelectOneAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var url = await TryDequeueOnceAsync(cancellationToken);
            if (url is not null)
            {
                //await OutputQueue.EnqueueAsync(url, cancellationToken);
                return url;
            }

            await Task.Delay(IdleDelay, cancellationToken);
        }
    }

    public async IAsyncEnumerable<UrlObject> SelectAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var url = await SelectOneAsync(cancellationToken);
            yield return url;
        }
    }
}