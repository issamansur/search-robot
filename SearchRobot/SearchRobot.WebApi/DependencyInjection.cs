using SearchRobot.Core.Common.Entities;
using SearchRobot.Core.UrlFrontier.Infrastructure;

namespace SearchRobot.WebApi;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHealthChecks();
        services.AddUrlFrontier<UrlObject>(configuration);

        return services;
    }
}