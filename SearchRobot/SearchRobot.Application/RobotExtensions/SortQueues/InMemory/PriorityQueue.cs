using System.Threading.Channels;
using SearchRobot.Application.RobotExtensions.Common;
using SearchRobot.Domain.Entities;

namespace SearchRobot.Application.RobotExtensions.SortQueues.InMemory;

public sealed class PriorityQueue : IQueue
{
    public int Priority { get; init; }

    private readonly Channel<UrlObject> _queue;

    public PriorityQueue(int priority)
    {
        Priority = priority;

        _queue = Channel.CreateUnbounded<UrlObject>();
    }

    public async Task EnqueueAsync(UrlObject urlObect, CancellationToken cancellationToken)
    {
        await _queue.Writer.WriteAsync(urlObect, cancellationToken);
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

    // FIX #6: Добавляем Equals/GetHashCode для корректной работы с Contains() в RegisterQueue
    // Проблема: без этого RegisterQueue будет добавлять дубликаты очередей для одного приоритета
    public override bool Equals(object? obj)
        => obj is PriorityQueue other && Priority == other.Priority;

    public override int GetHashCode() => Priority.GetHashCode();

    public static bool operator ==(PriorityQueue? left, PriorityQueue? right)
        => left?.Equals(right) ?? right is null;

    public static bool operator !=(PriorityQueue? left, PriorityQueue? right)
        => !(left == right);
}