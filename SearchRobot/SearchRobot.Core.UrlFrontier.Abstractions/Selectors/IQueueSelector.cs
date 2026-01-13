using SearchRobot.Core.UrlFrontier.Abstractions.Queues;

namespace SearchRobot.Core.UrlFrontier.Abstractions.Selectors;

public interface IQueueSelector<T>
{
    /// <summary>
    /// All queues, which we select from.
    /// </summary>
    protected List<IQueue<T>> Queues { get; init; }

    /// <summary>
    /// Register queue, if no exist yet.
    /// </summary>
    /// <param name="queue">Queue.</param>
    public void RegisterQueue(IQueue<T> queue);

    /// <summary>
    /// Select url object from one of queues (SPECIALLY for every queue)
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Url Object or null.</returns>
    public Task<T?> TryDequeueOnceAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Select url object from one of queues or null if all queues empty.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Url object or null.</returns>
    public Task<T> SelectOneAsync(CancellationToken cancellationToken);

    /// <summary>
    /// IAsyncEnumerable extension for Selection.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Asynchronous enumerable of UrlObject.</returns>
    public IAsyncEnumerable<T> SelectAsync(CancellationToken cancellationToken = default);
}