using SearchRobot.Domain.Entities;

namespace SearchRobot.Application.RobotExtensions.Common;

public interface IQueue :
    IBlock,
    IAsyncDisposable
{
    public Task EnqueueAsync(UrlObject url, CancellationToken cancellationToken);
    public Task<UrlObject?> DequeueAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Подписка на получение сообщений (push-модель).
    /// </summary>
    /// <param name="onMessage">Обработчик нового элемента.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Токен для отмены подписки (если очередь поддерживает push).</returns>
    Task SubscribeAsync(Func<UrlObject, Task> onMessage, CancellationToken cancellationToken = default);
}