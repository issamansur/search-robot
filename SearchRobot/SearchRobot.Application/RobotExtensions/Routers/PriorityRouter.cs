using SearchRobot.Application.RobotExtensions.Common;
using SearchRobot.Application.RobotExtensions.Common.Constants;
using SearchRobot.Application.RobotExtensions.SortQueues.RabbitMq;
using SearchRobot.Domain.Entities;

namespace SearchRobot.Application.RobotExtensions.Routers;

public class PriorityRouter : BaseRouter<int>
{
    public PriorityRouter(IQueueFactory queueFactory)
        : base(queueFactory)
    {
    }

    public override async Task<int> RouteAsync(UrlObject urlObject, CancellationToken cancellationToken)
    {
        var priority = 1;
        //var queue = QueueFactory.CreatePriorityQueue(priority);
        //await queue.EnqueueAsync(urlObject, cancellationToken);
        return priority;
    }
}