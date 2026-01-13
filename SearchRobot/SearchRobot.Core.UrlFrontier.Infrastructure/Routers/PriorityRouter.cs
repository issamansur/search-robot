using Microsoft.Extensions.Logging;
using SearchRobot.Core.Common.Entities;
using SearchRobot.Core.UrlFrontier.Abstractions.Routers;

namespace SearchRobot.Core.UrlFrontier.Infrastructure.Routers;

public class PriorityRouter(ILogger<PriorityRouter> logger) : BaseRouter<UrlObject, int>
{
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
            logger.LogError(ex, "Failed to determine priority for URL: {Url}", urlObject.Url);

            // Default
            return 1;
        }
    }
}