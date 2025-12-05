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

        // FIX #1: Используем TasksExtensions.StartLongRunning для единообразия с PolitenessBlock
        // и чтобы работало с обеими реализациями очередей (InMemory блокирует, RabbitMQ - нет)
        // Subscribe on event from input queue (for routing)
        _ = TasksExtensions.StartLongRunning(
            async ct => await inputQueue.SubscribeAsync(async (urlObject) =>
                {
                    var queueKey = await _router.RouteAsync(urlObject, ct);
                    var queue = _queueFactory.CreatePriorityQueue(queueKey);
                    _selector.RegisterQueue(queue);
                    await queue.EnqueueAsync(urlObject, ct);
                },
                ct
            ), cancellationToken
        );

        var outputQueue = _queueFactory.CreateSimpleQueue(QueuesConstants.BetweenPriorityAndPolitenessQueueName);

        // FIX #1: Запускаем селектор в фоновой задаче для единообразия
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