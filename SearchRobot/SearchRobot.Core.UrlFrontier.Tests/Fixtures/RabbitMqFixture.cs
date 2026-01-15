using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using SearchRobot.Core.Common.Entities;
using SearchRobot.Core.UrlFrontier.Abstractions.Queues;
using SearchRobot.Core.UrlFrontier.Infrastructure;
using SearchRobot.Core.UrlFrontier.Infrastructure.Blocks;
using SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq;
using SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq.MessageBroker.Realizations;
using SearchRobot.Core.UrlFrontier.Infrastructure.Routers;
using SearchRobot.Core.UrlFrontier.Infrastructure.Selectors;
using Testcontainers.RabbitMq;

namespace SearchRobot.Core.UrlFrontier.Tests.Fixtures;

public class RabbitMqFixture : IAsyncLifetime
{
    private readonly RabbitMqContainer _container;
    private CancellationTokenSource _cts = null!;

    public string Host => _container.Hostname;
    public int Port => _container.GetMappedPublicPort(5672);
    public int ManagementPort => _container.GetMappedPublicPort(15672);
    public string Username => "tests";
    public string Password => "tests";

    // Shared components across all tests
    public IQueueFactory<UrlObject> QueueFactory { get; private set; } = null!;
    public ScanFrontier ScanFrontier { get; private set; } = null!;
    public PolitenessSelector PolitenessSelector { get; private set; } = null!;

    public RabbitMqFixture()
    {
        _container = new RabbitMqBuilder()
            .WithImage("rabbitmq:3.13-management")
            .WithUsername(Username)
            .WithPassword(Password)
            .WithPortBinding(15672, true) // Expose Management UI port
            .Build();
    }

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        _cts = new CancellationTokenSource();

        // Create shared components once
        var rabbitMqOptions = new RabbitMqOptions
        {
            Host = Host,
            Port = Port,
            User = Username,
            Password = Password
        };

        var options = Options.Create(rabbitMqOptions);
        var connectionManager = new RabbitMqConnectionManager(options);

        var queueProducerLogger = new Mock<ILogger<RabbitMqProducer>>();
        var queueProducer = new RabbitMqProducer(connectionManager, queueProducerLogger.Object);
        var queueConsumerLogger = new Mock<ILogger<RabbitMqConsumer>>();
        var queueConsumer = new RabbitMqConsumer(connectionManager, queueConsumerLogger.Object);

        QueueFactory = new MqQueueFactory<UrlObject>(queueProducer, queueConsumer);

        var priorityRouterLogger = new Mock<ILogger<PriorityRouter>>();
        var priorityRouter = new PriorityRouter(priorityRouterLogger.Object);

        var politenessRouterLogger = new Mock<ILogger<PolitenessRouter>>();
        var politenessRouter = new PolitenessRouter(politenessRouterLogger.Object);

        var prioritySelector = new PrioritySelector();
        PolitenessSelector = new PolitenessSelector();

        var priorityBlockLogger = new Mock<ILogger<PriorityBlock>>();
        var priorityBlock = new PriorityBlock(
            priorityRouter,
            prioritySelector,
            QueueFactory,
            priorityBlockLogger.Object
        );

        var politenessBlockLogger = new Mock<ILogger<PolitenessBlock>>();
        var politenessBlock = new PolitenessBlock(
            politenessRouter,
            PolitenessSelector,
            QueueFactory,
            politenessBlockLogger.Object
        );

        var scanFrontierLogger = new Mock<ILogger<ScanFrontier>>();
        ScanFrontier = new ScanFrontier(
            QueueFactory,
            priorityBlock,
            politenessBlock,
            scanFrontierLogger.Object
        );

        Console.WriteLine($"RabbitMQ Connection: {Host}:{Port}");
        Console.WriteLine($"RabbitMQ Management UI: https://{Host}:{ManagementPort}");
        Console.WriteLine($"Login: {Username} / {Password}");

        // Start the pipeline once
        _ = ScanFrontier.StartAsync(_cts.Token);
        await Task.Delay(500); // Give time to start
    }

    public async Task DisposeAsync()
    {
        // Stop the pipeline
        await _cts.CancelAsync();
        await ScanFrontier.StopAsync(CancellationToken.None);
        await Task.Delay(500); // Give time to stop
        _cts.Dispose();

        await _container.DisposeAsync();
    }

    /// <summary>
    /// Очищает все очереди и сбрасывает состояние между тестами
    /// </summary>
    public async Task ResetQueuesAsync()
    {
        // Очищаем все очереди в RabbitMQ через consumer
        foreach (var queue in ((MqQueueFactory<UrlObject>)QueueFactory).Queues.Values)
        {
            try
            {
                // Вычитываем все сообщения из очереди до пустоты
                while (await queue.DequeueAsync(CancellationToken.None) != null)
                {
                }
            }
            catch
            {
                // Игнорируем ошибки при очистке
            }
        }

        // Даем время на обработку
        await Task.Delay(100);
    }
}
