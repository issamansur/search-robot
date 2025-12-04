using SearchRobot.Application.RobotExtensions.Common;
using SearchRobot.Application.RobotExtensions.Common.Constants;
using SearchRobot.Application.RobotExtensions.Routers;
using SearchRobot.Application.RobotExtensions.Selectors;
using SearchRobot.Application.RobotExtensions.SortQueues.RabbitMq;

namespace SearchRobot.Application.RobotExtensions.Blocks;

public class PriorityBlock : BaseComplexBlock
{
    private readonly IQueueRouter<int> _router;
    private readonly IQueueFactory _queueFactory;
    private readonly IQueueSelector _selector;

    public PriorityBlock(
        PriorityRouter router,
        IQueueFactory queueFactory,
        PrioritySelector selector
    )
    {
        _router = router;
        _queueFactory = queueFactory;
        _selector = selector;
    }

    protected override async Task ProcessCurrentAsync(CancellationToken cancellationToken)
    {
        var inputQueue = _queueFactory.CreateSimpleQueue(QueuesConstants.BeforePriorityQueueName);

        // Subscribe on event from input queue (for routing)
        await inputQueue.SubscribeAsync(async (urlObject) =>
            {
                var queueKey = await _router.RouteAsync(urlObject, cancellationToken);
                var queue = _queueFactory.CreatePriorityQueue(queueKey);
                _selector.RegisterQueue(queue);
            },
            cancellationToken
        );

        var outputQueue = _queueFactory.CreateSimpleQueue(QueuesConstants.BetweenPriorityAndPolitenessQueueName);

        // Handle messages from middle queues (for selection)
        await foreach (var urlObject in _selector.SelectAsync(cancellationToken))
        {
            await outputQueue.EnqueueAsync(urlObject, cancellationToken);
        }
    }
}