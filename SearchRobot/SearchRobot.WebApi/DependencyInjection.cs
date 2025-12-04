using RabbitMQ.Client;
using SearchRobot.Application.Services;
using SearchRobot.Application.Services.MessageBroker;
using SearchRobot.Infrastructure.Services;
using SearchRobot.Infrastructure.Services.RabbitMq;

namespace SearchRobot.WebApi;

public static class DependencyInjection
{
    public static void AddMessageBroker(IServiceCollection services, IConfiguration configuration)
    {
        // Add RabbitMQ
        services.AddSingleton<RabbitMqConnectionManager>();
        services.AddSingleton<IQueueProducer, RabbitMqProducer>();

        // Add blocks
    }
}