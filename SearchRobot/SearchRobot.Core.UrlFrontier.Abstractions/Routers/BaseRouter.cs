namespace SearchRobot.Core.UrlFrontier.Abstractions.Routers;

public abstract class BaseRouter<T, TKey> : IQueueRouter<T, TKey>
{
    public abstract Task<TKey> RouteAsync(T urlObject, CancellationToken cancellationToken);
}