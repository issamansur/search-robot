using System.Runtime.CompilerServices;
using SearchRobot.Domain.Entities;

namespace SearchRobot.Application.RobotExtensions.Common;

public interface IQueueSelector
{
    /// <summary>
    /// All queues, which we select from.
    /// </summary>
    protected List<IQueue> Queues { get; init; }

    /// <summary>
    /// Queue, which we put in.
    /// </summary>
    protected IQueue OutputQueue { get; init; }

    /// <summary>
    /// Register queue, if no exist yet.
    /// </summary>
    /// <param name="queue">Queue.</param>
    public void RegisterQueue(IQueue queue);

    /// <summary>
    /// Select url object from one of queues (SPECIALLY for every queue)
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Url Object or null.</returns>
    public Task<UrlObject?> TryDequeueOnceAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Select url object from one of queues or null if all queues empty.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Url object or null.</returns>
    public Task<UrlObject> SelectOneAsync(CancellationToken cancellationToken);

    /// <summary>
    /// IAsyncEnumerable extension for Selection.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Asynchronous enumerable of UrlObject.</returns>
    public IAsyncEnumerable<UrlObject> SelectAsync(CancellationToken cancellationToken = default);
}