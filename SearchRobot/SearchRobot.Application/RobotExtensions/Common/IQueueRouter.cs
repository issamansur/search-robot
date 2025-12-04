using SearchRobot.Domain.Entities;

namespace SearchRobot.Application.RobotExtensions.Common;

public interface IQueueRouter<TKey>: IBlock
{
    Task<TKey> RouteAsync(UrlObject urlObject, CancellationToken cancellationToken);
}