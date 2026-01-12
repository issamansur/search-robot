using SearchRobot.Core.UrlFrontier.Common;
using SearchRobot.Core.UrlFrontier.Common.Constants;
using SearchRobot.Core.UrlFrontier.Routers;
using SearchRobot.Core.UrlFrontier.Selectors;
using SearchRobot.Core.UrlFrontier.SortQueues.RabbitMq;

namespace SearchRobot.Core.UrlFrontier.Blocks;

public class PolitenessBlock : BaseComplexBlock
{
    private readonly IQueueRouter<string> _router;
    private readonly IQueueFactory _queueFactory;
    private readonly IQueueSelector _selector;
    private readonly ILogger<PolitenessBlock> _logger;

    public PolitenessBlock(
        PolitenessRouter router,
        IQueueFactory queueFactory,
        PolitenessSelector selector,
        ILogger<PolitenessBlock> logger
        )
    {
        _router = router;
        _queueFactory = queueFactory;
        _selector = selector;
        _logger = logger;
    }

    protected override async Task ProcessCurrentAsync(CancellationToken cancellationToken)
    {
        var inputQueue = _queueFactory.CreateSimpleQueue(QueuesConstants.BetweenPriorityAndPolitenessQueueName);

        _logger.LogInformation("PolitenessBlock starting...");

        // Subscribe on event from input queue (for routing)
        _ = TasksExtensions.StartLongRunning(
            async ct => await inputQueue.SubscribeAsync(async (urlObject) =>
                {
                    try
                    {
                        var queueKey = await _router.RouteAsync(urlObject, ct);
                        var queue = _queueFactory.CreatePolitenessQueue(queueKey);
                        _selector.RegisterQueue(queue);
                        await queue.EnqueueAsync(urlObject, ct);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to route URL in PolitenessBlock: {Url}", urlObject.Url);
                    }
                },
                ct
            ),
            cancellationToken,
            onFault: ex => _logger.LogCritical(ex, "PolitenessBlock routing task faulted"),
            onCanceled: () => _logger.LogInformation("PolitenessBlock routing task cancelled")
        );

        var outputQueue = _queueFactory.CreateSimpleQueue(QueuesConstants.AfterPolitenessQueueName);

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
                        _logger.LogError(ex, "Failed to enqueue URL to output in PolitenessBlock: {Url}", urlObject.Url);
                    }
                }
            },
            cancellationToken,
            onFault: ex => _logger.LogCritical(ex, "PolitenessBlock selection task faulted"),
            onCanceled: () => _logger.LogInformation("PolitenessBlock selection task cancelled")
        );

        _logger.LogInformation("PolitenessBlock started successfully");
    }
}