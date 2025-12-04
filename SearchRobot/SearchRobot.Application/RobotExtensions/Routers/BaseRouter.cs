using System.Runtime.CompilerServices;
using SearchRobot.Application.RobotExtensions.Common;
using SearchRobot.Application.RobotExtensions.SortQueues.RabbitMq;
using SearchRobot.Domain.Entities;

namespace SearchRobot.Application.RobotExtensions.Routers;

public abstract class BaseRouter<TKey>
    : IQueueRouter<TKey>
{
    protected readonly IQueueFactory QueueFactory;

    protected BaseRouter(IQueueFactory queueFactory)
    {
        QueueFactory = queueFactory;
    }

    public abstract Task<TKey> RouteAsync(UrlObject urlObject, CancellationToken cancellationToken);
}