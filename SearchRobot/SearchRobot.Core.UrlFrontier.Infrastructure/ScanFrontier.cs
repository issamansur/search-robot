using System.Runtime.CompilerServices;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SearchRobot.Core.Common.Entities;
using SearchRobot.Core.UrlFrontier.Abstractions.Queues;
using SearchRobot.Core.UrlFrontier.Infrastructure.Blocks;
using SearchRobot.Core.UrlFrontier.Infrastructure.Constants;

namespace SearchRobot.Core.UrlFrontier.Infrastructure;

/// <summary>
/// Фасад для работы со Scan Frontier.
/// Предоставляет простой API для добавления URL в конвейер и получения обработанных URL.
/// Скрывает внутреннюю сложность блоков, роутеров, селекторов и очередей.
/// Запускается автоматически как BackgroundService при старте приложения.
/// </summary>
public class ScanFrontier(
    IQueueFactory<UrlObject> queueFactory,
    PriorityBlock priorityBlock,
    PolitenessBlock politenessBlock,
    ILogger<ScanFrontier> logger)
    : BackgroundService
{
    private readonly TaskCompletionSource _initializationTcs = new();

    /// <summary>
    /// Task для ожидания полной инициализации ScanFrontier.
    /// </summary>
    public Task Initialized => _initializationTcs.Task;

    /// <summary>
    /// Запуск конвейера обработки URL (PriorityBlock -> PolitenessBlock).
    /// Вызывается автоматически при старте приложения.
    /// </summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("ScanFrontier запускается...");

        // Выстраиваем цепочку блоков: PriorityBlock -> PolitenessBlock
        priorityBlock.AddNext(politenessBlock);

        logger.LogInformation("Цепочка блоков выстроена: PriorityBlock -> PolitenessBlock");

        // Запускаем конвейер (StartAsync запустит все блоки последовательно, но мы не дожидаемся подключений!)
        await priorityBlock.StartAsync(stoppingToken);

        // Даем время на инициализацию фоновых задач
        await Task.Delay(100, stoppingToken);

        _initializationTcs.SetResult();
        logger.LogInformation("ScanFrontier успешно запущен!");

        // Ждем отмены (когда приложение завершается)
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("ScanFrontier останавливается...");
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
        var inputQueue = queueFactory.CreateOrGetSimpleQueue(QueuesConstants.BeforePriorityQueueName);
        await inputQueue.EnqueueAsync(urlObject, cancellationToken);
    }

    /// <summary>
    /// Добавить несколько URL за один раз.
    /// </summary>
    /// <param name="urls">Коллекция URL для обработки.</param>
    /// <param name="parentUrl">URL-реферер.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    public async Task AddUrlsAsync(IEnumerable<string> urls, string? parentUrl = null, CancellationToken cancellationToken = default)
    {
        var inputQueue = queueFactory.CreateOrGetSimpleQueue(QueuesConstants.BeforePriorityQueueName);

        foreach (var url in urls)
        {
            var urlObject = new UrlObject(url, parentUrl: parentUrl);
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
        var outputQueue = queueFactory.CreateOrGetSimpleQueue(QueuesConstants.AfterPolitenessQueueName);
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
        var outputQueue = queueFactory.CreateOrGetSimpleQueue(QueuesConstants.AfterPolitenessQueueName);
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
        var outputQueue = queueFactory.CreateOrGetSimpleQueue(QueuesConstants.AfterPolitenessQueueName);

        while (!cancellationToken.IsCancellationRequested)
        {
            var urlObject = await outputQueue.DequeueAsync(cancellationToken);
            if (urlObject is not null)
            {
                yield return urlObject;
            }
            else
            {
                // Задержка если очередь пуста, чтобы не жечь CPU (busy-wait)
                await Task.Delay(TimeSpan.FromMilliseconds(150), cancellationToken);
            }
        }
    }
}
