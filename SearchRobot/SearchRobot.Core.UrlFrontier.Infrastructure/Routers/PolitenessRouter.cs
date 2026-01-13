using Microsoft.Extensions.Logging;
using SearchRobot.Core.Common.Entities;
using SearchRobot.Core.Common.Utils;
using SearchRobot.Core.UrlFrontier.Abstractions.Routers;

namespace SearchRobot.Core.UrlFrontier.Infrastructure.Routers;

public class PolitenessRouter(ILogger<PolitenessRouter> logger) : BaseRouter<UrlObject, string>
{
    public override async Task<string> RouteAsync(UrlObject urlObject, CancellationToken cancellationToken)
    {
        try
        {
            var domain = UrlUtils.GetDomain(urlObject);
            return domain;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to extract domain from URL: {Url}", urlObject.Url);
            // Возвращаем дефолтный домен для некорректных URL
            return "unknown";
        }
    }
}