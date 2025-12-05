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

    // FIX #7: Обновляем LastRequestTime при извлечении элемента для реализации вежливости
    // Проблема: LastRequestTime не обновлялся, что делало его бесполезным для реализации задержек между запросами
    public async Task<UrlObject?> DequeueAsync(CancellationToken cancellationToken)
    {
        var result = await _queue.Reader.ReadAsync(cancellationToken);
        LastRequestTime = DateTime.UtcNow;
        return result;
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
    // Проблема: без этого RegisterQueue будет добавлять дубликаты очередей для одного домена
    public override bool Equals(object? obj)
        => obj is PolitenessQueue other && Domain == other.Domain;

    public override int GetHashCode() => Domain.GetHashCode();

    public static bool operator ==(PolitenessQueue? left, PolitenessQueue? right)
        => left?.Equals(right) ?? right is null;

    public static bool operator !=(PolitenessQueue? left, PolitenessQueue? right)
        => !(left == right);
}