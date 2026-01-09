using Microsoft.Extensions.Logging;
using SearchRobot.Application.RobotExtensions.SortQueues.RabbitMq;
using SearchRobot.Domain.Entities;

namespace SearchRobot.Application.RobotExtensions.Routers;

public class PolitenessRouter: BaseRouter<string>
{
    private readonly ILogger<PolitenessRouter> _logger;

    public PolitenessRouter(IQueueFactory queueFactory, ILogger<PolitenessRouter> logger)
        : base(queueFactory)
    {
        _logger = logger;
    }

    public override async Task<string> RouteAsync(UrlObject urlObject, CancellationToken cancellationToken)
    {
        try
        {
            var domain = UrlUtils.GetDomain(urlObject);
            return domain;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to extract domain from URL: {Url}", urlObject.Url);
            // Возвращаем дефолтный домен для некорректных URL
            return "unknown";
        }
    }
}