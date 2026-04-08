using SearchRobot.Application;

namespace SearchRobot.WebApi;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Application слой регистрирует себя и все Core зависимости (включая Persistence)
        services.AddApplication(configuration);

        return services;
    }
}