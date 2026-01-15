namespace SearchRobot.Core.UrlFrontier.Abstractions.Queues;

public interface IQueue<T> : IAsyncDisposable
{
    public string QueueName { get; }

    public Task EnqueueAsync(T element, CancellationToken cancellationToken);
    public Task<T?> DequeueAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Подписка на получение сообщений (push-модель).
    /// </summary>
    /// <param name="onMessage">Обработчик нового элемента.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Токен для отмены подписки (если очередь поддерживает push).</returns>
    Task SubscribeAsync(Func<T, Task> onMessage, CancellationToken cancellationToken = default);
}