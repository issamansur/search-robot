using SearchRobot.Application.RobotExtensions.Common;
using SearchRobot.Application.RobotExtensions.Common.Constants;
using SearchRobot.Application.RobotExtensions.Routers;
using SearchRobot.Application.RobotExtensions.Selectors;
using SearchRobot.Application.RobotExtensions.SortQueues.RabbitMq;

namespace SearchRobot.Application.RobotExtensions.Blocks;

public class PolitenessBlock : BaseComplexBlock
{
    private readonly IQueueRouter<string> _router;
    private readonly IQueueFactory _queueFactory;
    private readonly IQueueSelector _selector;

    public PolitenessBlock(
        PolitenessRouter router,
        IQueueFactory queueFactory,
        PolitenessSelector selector
        )
    {
        _router = router;
        _queueFactory = queueFactory;
        _selector = selector;
    }

    protected override async Task ProcessCurrentAsync(CancellationToken cancellationToken)
    {
        var inputQueue = _queueFactory.CreateSimpleQueue(QueuesConstants.BetweenPriorityAndPolitenessQueueName);

        // Subscribe on event from input queue (for routing)
        _ = TasksExtensions.StartLongRunning(
            async ct => await inputQueue.SubscribeAsync(async (urlObject) =>
                {
                    var queueKey = await _router.RouteAsync(urlObject, ct);
                    var queue = _queueFactory.CreatePolitenessQueue(queueKey);
                    _selector.RegisterQueue(queue);
                    await queue.EnqueueAsync(urlObject, ct);
                },
                ct
            ), cancellationToken
        );

        var outputQueue = _queueFactory.CreateSimpleQueue(QueuesConstants.AfterPolitenessQueueName);

        // Handle messages from middle queues (for selection)
        _ = TasksExtensions.StartLongRunning(async ct =>
            {
                await foreach (var urlObject in _selector.SelectAsync(ct))
                {
                    await outputQueue.EnqueueAsync(urlObject, ct);
                }
            }, cancellationToken
        );
    }
}