using SearchRobot.Core.UrlFrontier.SortQueues.RabbitMq;

namespace SearchRobot.Core.UrlFrontier.Routers;

public class PriorityRouter : BaseRouter<int>
{
    private readonly ILogger<PriorityRouter> _logger;

    public PriorityRouter(IQueueFactory queueFactory, ILogger<PriorityRouter> logger)
        : base(queueFactory)
    {
        _logger = logger;
    }

    public override async Task<int> RouteAsync(UrlObject urlObject, CancellationToken cancellationToken)
    {
        try
        {
            // TODO: Реализовать логику определения приоритета (по домену, типу контента, и т.д.)
            var priority = 1;
            return priority;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to determine priority for URL: {Url}", urlObject.Url);

            // Default
            return 1;
        }
    }
}