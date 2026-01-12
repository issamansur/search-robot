namespace SearchRobot.Core.UrlFrontier.Common;

public interface IQueueRouter<TKey>: IBlock
{
    Task<TKey> RouteAsync(UrlObject urlObject, CancellationToken cancellationToken);
}