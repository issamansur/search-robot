using System.Threading.Channels;
using SearchRobot.Application.RobotExtensions.Common;
using SearchRobot.Domain.Entities;

namespace SearchRobot.Application.RobotExtensions.SortQueues.InMemory;

public sealed class PolitenessQueue : IQueue
{
    public string Domain { get; }
    public DateTime LastRequestTime { get; private set; }

    private readonly Channel<UrlObject> _queue;

    public PolitenessQueue(string domain)
    {
        Domain = domain;
        LastRequestTime = DateTime.UtcNow;

        _queue = Channel.CreateUnbounded<UrlObject>();
    }

    public async Task EnqueueAsync(UrlObject url, CancellationToken cancellationToken)
    {
        await _queue.Writer.WriteAsync(url, cancellationToken);
    }

    public async Task<UrlObject?> DequeueAsync(CancellationToken cancellationToken)
    {
        return await _queue.Reader.ReadAsync(cancellationToken);
    }

    public async Task SubscribeAsync(Func<UrlObject, Task> onMessage, CancellationToken cancellationToken = default)
    {
        await foreach (var url in _queue.Reader.ReadAllAsync(cancellationToken))
            await onMessage(url);
    }

    public ValueTask DisposeAsync()
    {
        _queue.Writer.TryComplete();
        return ValueTask.CompletedTask;
    }
}