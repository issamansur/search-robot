using Microsoft.Extensions.Logging;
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
    private readonly ILogger<PriorityBlock> _logger;

    public PriorityBlock(
        PriorityRouter router,
        IQueueFactory queueFactory,
        PrioritySelector selector,
        ILogger<PriorityBlock> logger
    )
    {
        _router = router;
        _queueFactory = queueFactory;
        _selector = selector;
        _logger = logger;
    }

    protected override async Task ProcessCurrentAsync(CancellationToken cancellationToken)
    {
        var inputQueue = _queueFactory.CreateSimpleQueue(QueuesConstants.BeforePriorityQueueName);

        _logger.LogInformation("PriorityBlock starting...");

        // Subscribe on event from input queue (for routing)
        _ = TasksExtensions.StartLongRunning(
            async ct => await inputQueue.SubscribeAsync(async (urlObject) =>
                {
                    try
                    {
                        var queueKey = await _router.RouteAsync(urlObject, ct);
                        var queue = _queueFactory.CreatePriorityQueue(queueKey);
                        _selector.RegisterQueue(queue);
                        await queue.EnqueueAsync(urlObject, ct);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to route URL in PriorityBlock: {Url}", urlObject.Url);
                    }
                },
                ct
            ),
            cancellationToken,
            onFault: ex => _logger.LogCritical(ex, "PriorityBlock routing task faulted"),
            onCanceled: () => _logger.LogInformation("PriorityBlock routing task cancelled")
        );

        var outputQueue = _queueFactory.CreateSimpleQueue(QueuesConstants.BetweenPriorityAndPolitenessQueueName);

        // Handle messages from middle queues (for selection)
        _ = TasksExtensions.StartLongRunning(async ct =>
            {
                await foreach (var urlObject in _selector.SelectAsync(ct))
                {
                    try
                    {
                        await outputQueue.EnqueueAsync(urlObject, ct);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to enqueue URL to output in PriorityBlock: {Url}", urlObject.Url);
                    }
                }
            },
            cancellationToken,
            onFault: ex => _logger.LogCritical(ex, "PriorityBlock selection task faulted"),
            onCanceled: () => _logger.LogInformation("PriorityBlock selection task cancelled")
        );

        _logger.LogInformation("PriorityBlock started successfully");
    }
}