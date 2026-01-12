using SearchRobot.Core.UrlFrontier.Common;
using SearchRobot.Core.UrlFrontier.SortQueues.RabbitMq;

namespace SearchRobot.Core.UrlFrontier.Routers;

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