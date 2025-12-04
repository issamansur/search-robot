using SearchRobot.Application.RobotExtensions.Common;
using SearchRobot.Application.RobotExtensions.Common.Constants;
using SearchRobot.Application.RobotExtensions.SortQueues.RabbitMq;
using SearchRobot.Domain.Entities;

namespace SearchRobot.Application.RobotExtensions.Routers;

public class PolitenessRouter: BaseRouter<string>
{
    public PolitenessRouter(IQueueFactory queueFactory)
        : base(queueFactory)
    {
    }

    public override async Task<string> RouteAsync(UrlObject urlObject, CancellationToken cancellationToken)
    {
        var domain = UrlUtils.GetDomain(urlObject);
        //var queue = QueueFactory.CreatePolitenessQueue(domain);
        //await queue.EnqueueAsync(urlObject, cancellationToken);
        return domain;
    }
}