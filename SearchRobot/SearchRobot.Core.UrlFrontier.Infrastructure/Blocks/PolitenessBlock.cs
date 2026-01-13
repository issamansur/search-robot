using Microsoft.Extensions.Logging;
using SearchRobot.Core.Common.Entities;
using SearchRobot.Core.UrlFrontier.Abstractions.Blocks;
using SearchRobot.Core.UrlFrontier.Abstractions.Queues;
using SearchRobot.Core.UrlFrontier.Abstractions.Routers;
using SearchRobot.Core.UrlFrontier.Abstractions.Selectors;
using SearchRobot.Core.UrlFrontier.Infrastructure.Constants;
using SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq;
using SearchRobot.Core.UrlFrontier.Infrastructure.Routers;
using SearchRobot.Core.UrlFrontier.Infrastructure.Selectors;

namespace SearchRobot.Core.UrlFrontier.Infrastructure.Blocks;

public class PolitenessBlock(
    PolitenessRouter router,
    PolitenessSelector selector,
    IQueueFactory<UrlObject> queueFactory,
    ILogger<PolitenessBlock> logger)
    : BaseBlock
{
    private readonly IQueueRouter<UrlObject, string> _router = router;
    private readonly IQueueSelector<UrlObject> _selector = selector;

    protected override async Task ProcessCurrentAsync(CancellationToken cancellationToken)
    {
        var inputQueue = queueFactory.CreateOrGetSimpleQueue(QueuesConstants.BetweenPriorityAndPolitenessQueueName);

        logger.LogInformation("PolitenessBlock starting...");

        // Subscribe on event from input queue (for routing)
        _ = TasksExtensions.StartLongRunning(
            async ct => await inputQueue.SubscribeAsync(async (urlObject) =>
                {
                    try
                    {
                        var queueKey = await _router.RouteAsync(urlObject, ct);
                        var queue = queueFactory.CreateOrGetPolitenessQueue(queueKey);
                        _selector.RegisterQueue(queue);
                        await queue.EnqueueAsync(urlObject, ct);
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Failed to route URL in PolitenessBlock: {Url}", urlObject.Url);
                    }
                },
                ct
            ),
            cancellationToken,
            onFault: ex => logger.LogCritical(ex, "PolitenessBlock routing task faulted"),
            onCanceled: () => logger.LogInformation("PolitenessBlock routing task cancelled")
        );

        var outputQueue = queueFactory.CreateOrGetSimpleQueue(QueuesConstants.AfterPolitenessQueueName);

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
                        logger.LogError(ex, "Failed to enqueue URL to output in PolitenessBlock: {Url}", urlObject.Url);
                    }
                }
            },
            cancellationToken,
            onFault: ex => logger.LogCritical(ex, "PolitenessBlock selection task faulted"),
            onCanceled: () => logger.LogInformation("PolitenessBlock selection task cancelled")
        );

        logger.LogInformation("PolitenessBlock started successfully");
    }
}