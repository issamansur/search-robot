using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RabbitMQ.Client;
using SearchRobot.Core.UrlFrontier.Abstractions.Queues;
using SearchRobot.Core.UrlFrontier.Infrastructure.Blocks;
using SearchRobot.Core.UrlFrontier.Infrastructure.Options;
using SearchRobot.Core.UrlFrontier.Infrastructure.Queues.InMemory;
using SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq;
using SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq.MessageBroker.Abstractions;
using SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq.MessageBroker.Realizations;
using SearchRobot.Core.UrlFrontier.Infrastructure.Routers;
using SearchRobot.Core.UrlFrontier.Infrastructure.Selectors;

namespace SearchRobot.Core.UrlFrontier.Infrastructure;

public static class DependencyInjection
{
    public static void AddUrlFrontier<T>(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<PriorityRouter>();
        services.AddSingleton<PolitenessRouter>();

        services.AddSingleton<PrioritySelector>();
        services.AddSingleton<PolitenessSelector>();

        services.AddSingleton<PriorityBlock>();
        services.AddSingleton<PolitenessBlock>();

        services.AddSingleton<ScanFrontier>();
        services.AddHostedService(provider => provider.GetRequiredService<ScanFrontier>());

        var options = configuration
            .GetSection(UrlFrontierOptions.SectionName)
            .Get<UrlFrontierOptions>() ?? new UrlFrontierOptions();

        if (!options.UseRabbitMq)
        {
            // Queue factory for InMemory (Channel) queues
            services.AddSingleton<IQueueFactory<T>, InMemoryQueueFactory<T>>();
        }
        else
        {
            // Queue factory for MQ queues
            services.AddSingleton<IQueueFactory<T>, MqQueueFactory<T>>();

            // RabbitMQ settings
            services.Configure<RabbitMqOptions>(configuration.GetSection("RabbitMQ"));

            // RabbitMQ connection helpers
            services.AddSingleton<RabbitMqConnectionManager>();
            services.AddSingleton<IQueueProducer, RabbitMqProducer>();
            services.AddSingleton<IQueueConsumer, RabbitMqConsumer>();

            // RabbitMQ Health Check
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
        }
    }
}