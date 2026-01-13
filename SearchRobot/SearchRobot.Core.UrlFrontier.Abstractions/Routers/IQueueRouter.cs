namespace SearchRobot.Core.UrlFrontier.Abstractions.Routers;

public interface IQueueRouter<in T, TKey>
{
    Task<TKey> RouteAsync(T urlObject, CancellationToken cancellationToken);
}