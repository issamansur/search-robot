using RabbitMQ.Client;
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

        // Health Check для RabbitMQ
        var rabbitMqOptions = configuration.GetSection("RabbitMQ").Get<RabbitMqOptions>();
        if (rabbitMqOptions != null)
        {
            var connectionString = $"amqp://{rabbitMqOptions.User}:{rabbitMqOptions.Password}@{rabbitMqOptions.Host}:{rabbitMqOptions.Port}";

            services
                .AddSingleton<IConnection>(_ =>
                {
                    var factory = new ConnectionFactory
                    {
                        Uri = new Uri(connectionString),
                    };
                    return factory.CreateConnectionAsync().GetAwaiter().GetResult();
                })
                .AddHealthChecks()
                .AddRabbitMQ();
        }

        return services;
    }
}