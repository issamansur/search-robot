using System.Runtime.CompilerServices;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SearchRobot.Application.RobotExtensions.Blocks;
using SearchRobot.Application.RobotExtensions.Common.Constants;
using SearchRobot.Application.RobotExtensions.SortQueues.RabbitMq;
using SearchRobot.Domain.Entities;

namespace SearchRobot.Application.RobotExtensions.ScanFrontiers;

/// <summary>
/// Фасад для работы со Scan Frontier.
/// Предоставляет простой API для добавления URL в конвейер и получения обработанных URL.
/// Скрывает внутреннюю сложность блоков, роутеров, селекторов и очередей.
/// Запускается автоматически как BackgroundService при старте приложения.
/// </summary>
public class ScanFrontier : BackgroundService
{
    private readonly IQueueFactory _queueFactory;
    private readonly PriorityBlock _priorityBlock;
    private readonly PolitenessBlock _politenessBlock;
    private readonly ILogger<ScanFrontier> _logger;

    public ScanFrontier(
        IQueueFactory queueFactory,
        PriorityBlock priorityBlock,
        PolitenessBlock politenessBlock,
        ILogger<ScanFrontier> logger)
    {
        _queueFactory = queueFactory;
        _priorityBlock = priorityBlock;
        _politenessBlock = politenessBlock;
        _logger = logger;
    }

    /// <summary>
    /// Запуск конвейера обработки URL (PriorityBlock -> PolitenessBlock).
    /// Вызывается автоматически при старте приложения.
    /// </summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("🚀 ScanFrontier запускается...");

        // Выстраиваем цепочку блоков: PriorityBlock -> PolitenessBlock
        _priorityBlock.AddNext(_politenessBlock);

        _logger.LogInformation("✅ Цепочка блоков выстроена: PriorityBlock -> PolitenessBlock");

        // Запускаем конвейер (StartAsync запустит все блоки последовательно)
        await _priorityBlock.StartAsync(stoppingToken);

        _logger.LogInformation("✅ ScanFrontier успешно запущен!");

        // Ждем отмены (когда приложение завершается)
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("🛑 ScanFrontier останавливается...");
        return base.StopAsync(cancellationToken);
    }

    /// <summary>
    /// Добавить URL в начало конвейера обработки.
    /// URL пройдет через PriorityBlock и PolitenessBlock.
    /// </summary>
    /// <param name="url">URL для обработки.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    public async Task AddUrlAsync(string url, CancellationToken cancellationToken = default)
    {
        var urlObject = new UrlObject(url);
        var inputQueue = _queueFactory.CreateSimpleQueue(QueuesConstants.BeforePriorityQueueName);
        await inputQueue.EnqueueAsync(urlObject, cancellationToken);
    }

    /// <summary>
    /// Добавить несколько URL за один раз.
    /// </summary>
    /// <param name="urls">Коллекция URL для обработки.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    public async Task AddUrlsAsync(IEnumerable<string> urls, CancellationToken cancellationToken = default)
    {
        var inputQueue = _queueFactory.CreateSimpleQueue(QueuesConstants.BeforePriorityQueueName);

        foreach (var url in urls)
        {
            var urlObject = new UrlObject(url);
            await inputQueue.EnqueueAsync(urlObject, cancellationToken);
        }
    }

    /// <summary>
    /// Получить обработанный URL из конца конвейера.
    /// Блокируется, если очередь пуста (ждет появления URL).
    /// </summary>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Обработанный URL объект.</returns>
    /// <exception cref="InvalidOperationException">Если очередь пуста.</exception>
    public async Task<UrlObject> GetUrlAsync(CancellationToken cancellationToken = default)
    {
        var outputQueue = _queueFactory.CreateSimpleQueue(QueuesConstants.AfterPolitenessQueueName);
        var urlObject = await outputQueue.DequeueAsync(cancellationToken);

        if (urlObject is null)
        {
            throw new InvalidOperationException("Очередь пуста");
        }

        return urlObject;
    }

    /// <summary>
    /// Попытаться получить URL без ожидания.
    /// Возвращает null, если очередь пуста.
    /// </summary>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>URL объект или null, если очередь пуста.</returns>
    public async Task<UrlObject?> TryGetUrlAsync(CancellationToken cancellationToken = default)
    {
        var outputQueue = _queueFactory.CreateSimpleQueue(QueuesConstants.AfterPolitenessQueueName);
        return await outputQueue.DequeueAsync(cancellationToken);
    }

    /// <summary>
    /// Получить поток обработанных URL (IAsyncEnumerable).
    /// Удобно для бесконечной обработки в цикле.
    /// </summary>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Асинхронный поток URL объектов.</returns>
    public async IAsyncEnumerable<UrlObject> GetUrlsAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var outputQueue = _queueFactory.CreateSimpleQueue(QueuesConstants.AfterPolitenessQueueName);

        while (!cancellationToken.IsCancellationRequested)
        {
            var urlObject = await outputQueue.DequeueAsync(cancellationToken);
            if (urlObject is not null)
            {
                yield return urlObject;
            }
        }
    }
}
