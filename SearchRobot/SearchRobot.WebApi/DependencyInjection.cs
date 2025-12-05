using SearchRobot.Application.Services.MessageBroker;
using SearchRobot.Infrastructure.Options;
using SearchRobot.Infrastructure.Services.RabbitMq;

namespace SearchRobot.WebApi;

public static class DependencyInjection
{
    // DI Integration: Регистрация инфраструктурных компонентов (RabbitMQ)
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Настройки RabbitMQ из appsettings.json (секция "RabbitMQ")
        services.Configure<RabbitMqOptions>(configuration.GetSection("RabbitMQ"));

        // RabbitMQ сервисы (Singleton для переиспользования подключений)
        services.AddSingleton<RabbitMqConnectionManager>();
        services.AddSingleton<IQueueProducer, RabbitMqProducer>();
        services.AddSingleton<IQueueConsumer, RabbitMqConsumer>();

        return services;
    }
}