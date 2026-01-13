using Microsoft.Extensions.Logging;
using SearchRobot.Core.Common.Entities;
using SearchRobot.Core.UrlFrontier.Abstractions.Blocks;
using SearchRobot.Core.UrlFrontier.Abstractions.Queues;
using SearchRobot.Core.UrlFrontier.Abstractions.Routers;
using SearchRobot.Core.UrlFrontier.Abstractions.Selectors;
using SearchRobot.Core.UrlFrontier.Infrastructure.Constants;
using SearchRobot.Core.UrlFrontier.Infrastructure.Routers;
using SearchRobot.Core.UrlFrontier.Infrastructure.Selectors;

namespace SearchRobot.Core.UrlFrontier.Infrastructure.Blocks;

public class PriorityBlock(
    PriorityRouter router,
    PrioritySelector selector,
    IQueueFactory<UrlObject> queueFactory,
    ILogger<PriorityBlock> logger)
    : BaseBlock
{
    private readonly IQueueRouter<UrlObject, int> _router = router;
    private readonly IQueueSelector<UrlObject> _selector = selector;

    protected override async Task ProcessCurrentAsync(CancellationToken cancellationToken)
    {
        var inputQueue = queueFactory.CreateOrGetSimpleQueue(QueuesConstants.BeforePriorityQueueName);

        logger.LogInformation("PriorityBlock starting...");

        // Subscribe on event from input queue (for routing)
        _ = TasksExtensions.StartLongRunning(
            async ct => await inputQueue.SubscribeAsync(async (urlObject) =>
                {
                    try
                    {
                        var queueKey = await _router.RouteAsync(urlObject, ct);
                        var queue = queueFactory.CreateOrGetPriorityQueue(queueKey);
                        _selector.RegisterQueue(queue);
                        await queue.EnqueueAsync(urlObject, ct);
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Failed to route URL in PriorityBlock: {Url}", urlObject.Url);
                    }
                },
                ct
            ),
            cancellationToken,
            onFault: ex => logger.LogCritical(ex, "PriorityBlock routing task faulted"),
            onCanceled: () => logger.LogInformation("PriorityBlock routing task cancelled")
        );

        var outputQueue = queueFactory.CreateOrGetSimpleQueue(QueuesConstants.BetweenPriorityAndPolitenessQueueName);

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
                        logger.LogError(ex, "Failed to enqueue URL to output in PriorityBlock: {Url}", urlObject.Url);
                    }
                }
            },
            cancellationToken,
            onFault: ex => logger.LogCritical(ex, "PriorityBlock selection task faulted"),
            onCanceled: () => logger.LogInformation("PriorityBlock selection task cancelled")
        );

        logger.LogInformation("PriorityBlock started successfully");
    }
}