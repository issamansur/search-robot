using SearchRobot.Application;

namespace SearchRobot.WebApi;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHealthChecks();

        // Application слой регистрирует себя и все Core зависимости
        services.AddApplication(configuration);

        return services;
    }
}